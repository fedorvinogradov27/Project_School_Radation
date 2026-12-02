using System;
using System.Collections.Generic;
using UnityEngine;

namespace RadiationSim.Core
{
    /// <summary>
    /// Чистое C#-ядро симуляции. НЕ MonoBehaviour.
    /// Не содержит вызовов Physics / GameObject / ParticleSystem.
    /// Не потокобезопасно — предполагается вызов Step из главного потока.
    /// </summary>
    public class SimulationCore
    {
        public const int MaxParticles = 15000;

        // ----- Пул частиц -----
        private readonly RadiationParticle[] _particles;
        private readonly int[] _freeIndices;   // стек свободных индексов
        private int _freeCount;
        private int _activeCount;

        // ----- Внешние сущности -----
        private readonly List<IRadiationInteractable> _interactables;
        private readonly List<EmitterConfig> _secondaryEmitters;
        private EmitterConfig _primaryEmitter;

        // ----- Детерминированный рандом (seed != 0 ? воспроизводимо) -----
        private readonly System.Random _random;

        // ----- Состояние -----
        private float _simulatedTime;
        private float _simulationSpeed = 1f;
        private bool _isPaused;

        // ----- События (безопасны при отсутствии подписчиков — ?.Invoke) -----
        public event Action<SimulationStats> StatsUpdated;
        public event Action SimulationStateChanged;

        // ----- Публичный read-only доступ для рендера -----
        /// <summary>Прямой буфер частиц для визуализации. Внешне — только для чтения.</summary>
        public RadiationParticle[] ParticleBuffer => _particles;
        public int ActiveParticleCount => _activeCount;
        public float SimulatedTime => _simulatedTime;

        public float SimulationSpeed
        {
            get => _simulationSpeed;
            set
            {
                float clamped = Mathf.Max(0f, value);
                if (Mathf.Approximately(_simulationSpeed, clamped)) return;
                _simulationSpeed = clamped;
                SimulationStateChanged?.Invoke();
            }
        }

        public bool IsPaused
        {
            get => _isPaused;
            set
            {
                if (_isPaused == value) return;
                _isPaused = value;
                SimulationStateChanged?.Invoke();
            }
        }

        public SimulationCore(int seed = 0)
        {
            _particles = new RadiationParticle[MaxParticles];
            _freeIndices = new int[MaxParticles];
            _interactables = new List<IRadiationInteractable>(64);
            _secondaryEmitters = new List<EmitterConfig>(16);
            _random = seed == 0 ? new System.Random() : new System.Random(seed);

            // Инициализация стека свободных слотов: [0..14999], забираем с конца.
            _freeCount = MaxParticles;
            for (int i = 0; i < MaxParticles; i++)
                _freeIndices[i] = i;
        }

        // =====================================================================
        // Управление излучателями
        // =====================================================================

        public void SetPrimaryEmitter(EmitterConfig emitter)
        {
            _primaryEmitter = emitter;
            SimulationStateChanged?.Invoke();
        }

        public void AddSecondaryEmitter(EmitterConfig emitter)
        {
            if (emitter == null || _secondaryEmitters.Contains(emitter)) return;
            _secondaryEmitters.Add(emitter);
            SimulationStateChanged?.Invoke();
        }

        public bool RemoveSecondaryEmitter(EmitterConfig emitter)
        {
            bool removed = _secondaryEmitters.Remove(emitter);
            if (removed) SimulationStateChanged?.Invoke();
            return removed;
        }

        public void ClearEmitters()
        {
            _primaryEmitter = null;
            _secondaryEmitters.Clear();
            SimulationStateChanged?.Invoke();
        }

        // =====================================================================
        // Управление преградами
        // =====================================================================

        public void RegisterInteractable(IRadiationInteractable obj)
        {
            if (obj == null || _interactables.Contains(obj)) return;
            _interactables.Add(obj);
            SimulationStateChanged?.Invoke();
        }

        public bool UnregisterInteractable(IRadiationInteractable obj)
        {
            bool removed = _interactables.Remove(obj);
            if (removed) SimulationStateChanged?.Invoke();
            return removed;
        }

        public void ClearInteractables()
        {
            _interactables.Clear();
            SimulationStateChanged?.Invoke();
        }

        // =====================================================================
        // Полный сброс состояния
        // =====================================================================

        public void Clear()
        {
            for (int i = 0; i < MaxParticles; i++)
                _particles[i].IsActive = false;

            _freeCount = MaxParticles;
            for (int i = 0; i < MaxParticles; i++)
                _freeIndices[i] = i;

            _activeCount = 0;
            _simulatedTime = 0f;

            if (_primaryEmitter != null)
                _primaryEmitter.SpawnAccumulator = 0f;
            for (int i = 0; i < _secondaryEmitters.Count; i++)
                _secondaryEmitters[i].SpawnAccumulator = 0f;

            SimulationStateChanged?.Invoke();
        }

        // =====================================================================
        // Основной шаг симуляции
        // =====================================================================

        /// <summary>
        /// Шаг симуляции. Без аллокаций в горячем пути.
        /// </summary>
        public void Step(float deltaTime)
        {
            if (_isPaused || deltaTime <= 0f || _simulationSpeed <= 0f) return;

            float dt = deltaTime * _simulationSpeed;
            _simulatedTime += dt;

            // --- 1. Спавн ---
            if (_primaryEmitter != null)
                SpawnFromEmitter(_primaryEmitter, dt);
            for (int i = 0; i < _secondaryEmitters.Count; i++)
                SpawnFromEmitter(_secondaryEmitters[i], dt);

            // --- 2. Обновление частиц ---
            int activeCount = 0;
            int interactableCount = _interactables.Count;

            for (int i = 0; i < MaxParticles; i++)
            {
                ref RadiationParticle p = ref _particles[i];
                if (!p.IsActive) continue;

                // Запоминаем старую позицию (начало отрезка)
                Vector3 startPos = p.Position;

                // Интегрирование (конец отрезка)
                p.Position += p.Velocity * dt;
                Vector3 endPos = p.Position;

                // Время жизни
                p.Lifetime -= dt;
                if (p.Lifetime <= 0f)
                {
                    DeactivateParticle(i);
                    continue;
                }

                // Закон обратных квадратов от позиции источника
                float distSq = (p.Position - p.SourcePosition).sqrMagnitude;
                p.Intensity = p.InitialIntensity / (1f + distSq);

                // Прогон через все преграды (проверка пересечения отрезка)
                bool absorbed = false;
                for (int j = 0; j < interactableCount; j++)
                {
                    IRadiationInteractable obj = _interactables[j];
                    if (!obj.IsEnabled) continue;
                    float maxScale = Mathf.Max(obj.Scale.x, Mathf.Max(obj.Scale.y, obj.Scale.z));
                    float approxRadius = maxScale * 0.5f;

                    // Если расстояние от частицы до центра преграды больше радиуса + шаг пути, пропускаем
                    if ((p.Position - obj.Position).sqrMagnitude > (approxRadius + p.Velocity.magnitude * dt) * (approxRadius + p.Velocity.magnitude * dt))
                        continue;

                    if (obj.CheckCollision(startPos, endPos, out Vector3 hitPoint, out Vector3 normal, out float depth))
                    {
                        if (obj.ApplyEffect(ref p, hitPoint, normal, depth, dt))
                        {
                            absorbed = true;
                            break;
                        }
                    }
                }

                if (absorbed)
                {
                    DeactivateParticle(i);
                    continue;
                }

                activeCount++;
            }
            _activeCount = activeCount;

            // --- 3. Статистика наружу (безопасно без подписчиков) ---
            Action<SimulationStats> handler = StatsUpdated;
            if (handler != null)
            {
                handler.Invoke(new SimulationStats(
                    activeCount,
                    interactableCount,
                    GetEmitterCount(),
                    _simulatedTime,
                    _simulationSpeed));
            }
        }

        // =====================================================================
        // Внутренние методы
        // =====================================================================

        private void SpawnFromEmitter(EmitterConfig emitter, float dt)
        {
            if (emitter.SpawnRate <= 0f) return;

            emitter.SpawnAccumulator += emitter.SpawnRate * dt;

            int spawnCount = (int)emitter.SpawnAccumulator;
            if (spawnCount <= 0) return;

            // Списываем весь запрос; если пул полон — избыток отбрасывается
            // (предотвращает «взрывной» спавн при освобождении пула).
            emitter.SpawnAccumulator -= spawnCount;

            if (spawnCount > _freeCount)
                spawnCount = _freeCount;

            for (int k = 0; k < spawnCount; k++)
                SpawnParticle(emitter);
        }

        private void SpawnParticle(EmitterConfig emitter)
        {
            int index = _freeIndices[--_freeCount];

            Vector3 direction = GetEmissionDirection(emitter);
            float lifetime = RandomRange(emitter.MinLifetime, emitter.MaxLifetime);

            ref RadiationParticle p = ref _particles[index];
            p.Position = emitter.Position;
            p.SourcePosition = emitter.Position;
            p.Velocity = direction * emitter.InitialSpeed;
            p.Lifetime = lifetime;
            p.MaxLifetime = lifetime;
            p.InitialIntensity = emitter.BaseIntensity;
            p.Intensity = emitter.BaseIntensity;
            p.Charge = 1f;
            p.IsActive = true;
        }

        private Vector3 GetEmissionDirection(EmitterConfig emitter)
        {
            switch (emitter.Mode)
            {
                case EmitterMode.Omnidirectional:
                    return RandomUnitVector();

                case EmitterMode.Cone:
                    return RandomConeDirection(emitter.Direction, emitter.ConeAngleDegrees);

                case EmitterMode.Beam:
                default:
                    return emitter.Direction.sqrMagnitude > 1e-6f
                        ? emitter.Direction.normalized
                        : Vector3.forward;
            }
        }

        private Vector3 RandomUnitVector()
        {
            // Равномерно на единичной сфере
            float z = 2f * (float)_random.NextDouble() - 1f;
            float phi = 2f * Mathf.PI * (float)_random.NextDouble();
            float r = Mathf.Sqrt(Mathf.Max(0f, 1f - z * z));
            return new Vector3(r * Mathf.Cos(phi), r * Mathf.Sin(phi), z);
        }

        private Vector3 RandomConeDirection(Vector3 axis, float coneAngleDeg)
        {
            float halfAngleRad = coneAngleDeg * 0.5f * Mathf.Deg2Rad;
            float cosMax = Mathf.Cos(halfAngleRad);

            // Равномерно на сферическом сегменте
            float cosTheta = Mathf.Lerp(cosMax, 1f, (float)_random.NextDouble());
            float sinTheta = Mathf.Sqrt(Mathf.Max(0f, 1f - cosTheta * cosTheta));
            float phi = 2f * Mathf.PI * (float)_random.NextDouble();

            Vector3 localDir = new Vector3(
                sinTheta * Mathf.Cos(phi),
                sinTheta * Mathf.Sin(phi),
                cosTheta);

            Vector3 axisNorm = axis.sqrMagnitude > 1e-6f ? axis.normalized : Vector3.forward;
            Quaternion rot = Quaternion.FromToRotation(Vector3.forward, axisNorm);
            return rot * localDir;
        }

        private float RandomRange(float min, float max)
        {
            return min + (float)_random.NextDouble() * (max - min);
        }

        private void DeactivateParticle(int index)
        {
            ref RadiationParticle p = ref _particles[index];
            if (!p.IsActive) return; // защита от двойной деактивации
            p.IsActive = false;
            _freeIndices[_freeCount++] = index;
        }

        private int GetEmitterCount()
        {
            return (_primaryEmitter != null ? 1 : 0) + _secondaryEmitters.Count;
        }
    }
}