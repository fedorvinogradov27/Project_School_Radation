using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace RadiationSim.Core
{
    public class SimulationCore
    {
        public const int MaxParticles = 15000;
        private const int ChunkSize = 512;

        // ----- Пул частиц -----
        private readonly RadiationParticle[] _particles;
        private readonly int[] _freeIndices;
        private int _freeCount;
        private int _activeCount;

        // ----- Внешние сущности -----
        private readonly List<IRadiationInteractable> _interactables;
        private readonly List<EmitterConfig> _secondaryEmitters;
        private readonly object _emitterLock = new object();
        private EmitterConfig _primaryEmitter;
        private bool _pendingStateChanged;

        // Кэш активных преград на один кадр (без аллокаций)
        private struct InteractableCache
        {
            public IRadiationInteractable Obj;
            public Vector3 Position;
            public float ApproxRadius;
        }
        private InteractableCache[] _cachedInteractables = new InteractableCache[64];

        // ----- Детерминированный рандом -----
        private readonly System.Random _random;

        // ----- Состояние -----
        private float _simulatedTime;
        private float _simulationSpeed = 1f;
        private bool _isPaused;

        // ----- События -----
        public event Action<SimulationStats> StatsUpdated;
        public event Action SimulationStateChanged;

        // ----- Публичный read-only доступ для рендера -----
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
            if (emitter == null) return;
            lock (_emitterLock)
            {
                if (_secondaryEmitters.Contains(emitter)) return;
                _secondaryEmitters.Add(emitter);
                _pendingStateChanged = true;
            }
        }

        public bool RemoveSecondaryEmitter(EmitterConfig emitter)
        {
            bool removed;
            lock (_emitterLock)
            {
                removed = _secondaryEmitters.Remove(emitter);
            }
            if (removed) SimulationStateChanged?.Invoke();
            return removed;
        }

        public void ClearEmitters()
        {
            _primaryEmitter = null;
            lock (_emitterLock)
            {
                _secondaryEmitters.Clear();
            }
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

            lock (_emitterLock)
            {
                for (int i = 0; i < _secondaryEmitters.Count; i++)
                    _secondaryEmitters[i].SpawnAccumulator = 0f;
            }

            SimulationStateChanged?.Invoke();
        }

        // =====================================================================
        // Основной шаг симуляции (многопоточный)
        // =====================================================================

        public void Step(float deltaTime)
        {
            if (_isPaused || deltaTime <= 0f || _simulationSpeed <= 0f) return;

            float dt = deltaTime * _simulationSpeed;
            _simulatedTime += dt;

            // --- 1. Спавн (в главном потоке) ---
            if (_primaryEmitter != null)
                SpawnFromEmitter(_primaryEmitter, dt);

            int secondaryCount = _secondaryEmitters.Count;
            for (int i = 0; i < secondaryCount; i++)
                SpawnFromEmitter(_secondaryEmitters[i], dt);

            // --- 2. Кэшируем активные преграды один раз за кадр ---
            int totalInteractables = _interactables.Count;
            if (_cachedInteractables.Length < totalInteractables)
                _cachedInteractables = new InteractableCache[totalInteractables * 2];

            int enabledCount = 0;
            for (int j = 0; j < totalInteractables; j++)
            {
                IRadiationInteractable obj = _interactables[j];
                if (!obj.IsEnabled) continue;

                _cachedInteractables[enabledCount++] = new InteractableCache
                {
                    Obj = obj,
                    Position = obj.Position,
                    // Половина диагонали OBB гарантированно покрывает весь куб/сферу
                    ApproxRadius = obj.Scale.magnitude * 0.5f
                };
            }

            // --- 3. Параллельное обновление частиц по чанкам ---
            int chunkCount = (MaxParticles + ChunkSize - 1) / ChunkSize;
            Parallel.For(0, chunkCount, chunkIndex =>
            {
                int start = chunkIndex * ChunkSize;
                int end = start + ChunkSize;
                if (end > MaxParticles) end = MaxParticles;

                for (int i = start; i < end; i++)
                {
                    ref RadiationParticle p = ref _particles[i];
                    if (!p.IsActive) continue;

                    // Время жизни
                    p.Lifetime -= dt;
                    if (p.Lifetime <= 0f)
                    {
                        p.IsActive = false;
                        continue;
                    }

                    Vector3 startPos = p.Position;
                    Vector3 stepVec = p.Velocity * dt;
                    Vector3 endPos = startPos + stepVec;
                    p.Position = endPos;

                    // Закон обратных квадратов
                    float distSq = (endPos - p.SourcePosition).sqrMagnitude;
                    p.Intensity = p.InitialIntensity / (1f + distSq);

                    if (enabledCount == 0) continue;

                    // Длина шага считается 1 раз на частицу
                    float stepDist = stepVec.magnitude;

                    for (int j = 0; j < enabledCount; j++)
                    {
                        ref InteractableCache cache = ref _cachedInteractables[j];
                        float r = cache.ApproxRadius + stepDist;

                        // Быстрая отсечка по квадрату расстояния
                        Vector3 diff = endPos - cache.Position;
                        if (diff.x * diff.x + diff.y * diff.y + diff.z * diff.z > r * r)
                            continue;

                        if (cache.Obj.CheckCollision(startPos, endPos, out Vector3 hitPoint, out Vector3 normal, out float depth))
                        {
                            if (cache.Obj.ApplyEffect(ref p, hitPoint, normal, depth, dt))
                            {
                                p.IsActive = false;
                                break;
                            }
                        }
                    }
                }
            });

            // --- 4. Быстрый сбор свободных слотов и подсчёт активных частиц (< 0.05 ms) ---
            int activeCount = 0;
            int freeCount = 0;
            for (int i = 0; i < MaxParticles; i++)
            {
                if (_particles[i].IsActive)
                    activeCount++;
                else
                    _freeIndices[freeCount++] = i;
            }
            _activeCount = activeCount;
            _freeCount = freeCount;

            if (_pendingStateChanged)
            {
                _pendingStateChanged = false;
                SimulationStateChanged?.Invoke();
            }

            // --- 5. Статистика наружу ---
            Action<SimulationStats> handler = StatsUpdated;
            if (handler != null)
            {
                handler.Invoke(new SimulationStats(
                    activeCount,
                    totalInteractables,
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
            float z = 2f * (float)_random.NextDouble() - 1f;
            float phi = 2f * Mathf.PI * (float)_random.NextDouble();
            float r = Mathf.Sqrt(Mathf.Max(0f, 1f - z * z));
            return new Vector3(r * Mathf.Cos(phi), r * Mathf.Sin(phi), z);
        }

        private Vector3 RandomConeDirection(Vector3 axis, float coneAngleDeg)
        {
            float halfAngleRad = coneAngleDeg * 0.5f * Mathf.Deg2Rad;
            float cosMax = Mathf.Cos(halfAngleRad);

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

        private int GetEmitterCount()
        {
            return (_primaryEmitter != null ? 1 : 0) + _secondaryEmitters.Count;
        }
    }
}