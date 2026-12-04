using UnityEngine;
using RadiationSim.Core;

namespace RadiationSim.Visuals
{
    public class SimulationRunner : MonoBehaviour
    {
        [Header("Настройки симуляции")]
        [Range(0f, 5f)] public float SimulationSpeed = 1f;
        public bool IsPaused = false;

        [Header("Излучатель (Главный)")]
        [Tooltip("Пустой объект на кончике дула пушки. Если не задан — берется трансформ этого объекта.")]
        public Transform MuzzlePoint;
        public int SpawnRate = 2000;
        public EmitterMode Mode = EmitterMode.Omnidirectional;
        public float InitialSpeed = 8f;
        public float BaseIntensity = 1f;
        public float MinLifetime = 1f;
        public float MaxLifetime = 3f;

        [Tooltip("Угол конуса в градусах (используется только в режиме Cone)")]
        public float ConeAngle = 45f; // <--- ДОБАВЛЕНО ПОЛЕ

        [Header("Отладка (Статистика)")]
        public bool LogStatsToConsole = true;
        public float LogIntervalSeconds = 5f;

        public SimulationCore Core { get; private set; }

        // Для дебаг-панели (UI)
        public float StepTimeMs { get; private set; }
        public int ActiveParticles => Core?.ActiveParticleCount ?? 0;

        private EmitterConfig _primaryEmitter;

        // Переменные для сбора статистики
        private float _logTimer = 0f;
        private float _accumulatedStepMs = 0f;
        private int _stepCount = 0;

        private void Awake()
        {
            Core = new SimulationCore(seed: 42);

            Transform origin = MuzzlePoint != null ? MuzzlePoint : transform;

            _primaryEmitter = new EmitterConfig
            {
                Position = origin.position,
                Direction = origin.forward,
                Mode = Mode,
                SpawnRate = SpawnRate,
                InitialSpeed = InitialSpeed,
                MinLifetime = MinLifetime,
                MaxLifetime = Mathf.Max(MinLifetime, MaxLifetime),  
                BaseIntensity = BaseIntensity,
                ConeAngleDegrees = ConeAngle // <--- ДОБАВЛЕНО
            };

            Core.SetPrimaryEmitter(_primaryEmitter);
        }

        private void Update()
        {
            if (Core == null) return;

            Core.SimulationSpeed = SimulationSpeed;
            Core.IsPaused = IsPaused;

            if (_primaryEmitter != null)
            {
                Transform origin = MuzzlePoint != null ? MuzzlePoint : transform;
                _primaryEmitter.Position = origin.position;
                _primaryEmitter.Direction = origin.forward;

                _primaryEmitter.SpawnRate = SpawnRate;
                _primaryEmitter.Mode = Mode;
                _primaryEmitter.MinLifetime = MinLifetime;
                _primaryEmitter.MaxLifetime = Mathf.Max(MinLifetime, MaxLifetime);
                _primaryEmitter.InitialSpeed = InitialSpeed;
                _primaryEmitter.BaseIntensity = BaseIntensity;
                _primaryEmitter.ConeAngleDegrees = ConeAngle; // <--- СИНХРОНИЗАЦИЯ
            }

            // Замеряем время выполнения шага симуляции (CPU ms)
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();

            Core.Step(Time.deltaTime);

            stopwatch.Stop();
            StepTimeMs = (float)stopwatch.Elapsed.TotalMilliseconds;

            // --- Вывод статистики в консоль ---
            if (LogStatsToConsole)
            {
                _logTimer += Time.unscaledDeltaTime;
                _accumulatedStepMs += StepTimeMs;
                _stepCount++;

                if (_logTimer >= LogIntervalSeconds)
                {
                    float avgStepMs = _stepCount > 0 ? _accumulatedStepMs / _stepCount : 0f;

                    Debug.Log($"<color=cyan>[RadiationSim]</color> " +
                              $"Частиц: <b>{ActiveParticles}</b> | " +
                              $"Ср. CPU (Ядро): <b>{avgStepMs:F2} ms</b> | " +
                              $"Текущий кадр: {StepTimeMs:F2} ms");

                    _logTimer = 0f;
                    _accumulatedStepMs = 0f;
                    _stepCount = 0;
                }
            }
        }

        public void RegisterInteractable(IRadiationInteractable obj)
        {
            Core?.RegisterInteractable(obj);
        }

        public void UnregisterInteractable(IRadiationInteractable obj)
        {
            Core?.UnregisterInteractable(obj);
        }

        // Визуальная подсказка в редакторе: точка спавна и направление луча
        private void OnDrawGizmos()
        {
            Transform origin = MuzzlePoint != null ? MuzzlePoint : transform;
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(origin.position, 0.1f);
            Gizmos.DrawRay(origin.position, origin.forward * 1.5f);
        }
    }
}