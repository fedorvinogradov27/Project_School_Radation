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
        public int SpawnRate = 2000;
        public EmitterMode Mode = EmitterMode.Omnidirectional;
        public float InitialSpeed = 8f;
        public float BaseIntensity = 1f;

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
            // Создаем ядро
            Core = new SimulationCore(seed: 42);

            _primaryEmitter = new EmitterConfig
            {
                Position = Vector3.zero,
                Mode = Mode,
                SpawnRate = SpawnRate,
                InitialSpeed = InitialSpeed,
                MinLifetime = 2f,
                MaxLifetime = 4f,
                BaseIntensity = BaseIntensity
            };

            Core.SetPrimaryEmitter(_primaryEmitter);
        }

        private void Update()
        {
            if (Core == null) return;

            // Синхронизируем параметры
            Core.SimulationSpeed = SimulationSpeed;
            Core.IsPaused = IsPaused;

            if (_primaryEmitter != null)
            {
                _primaryEmitter.SpawnRate = SpawnRate;
                _primaryEmitter.Mode = Mode;
                _primaryEmitter.InitialSpeed = InitialSpeed;
                _primaryEmitter.BaseIntensity = BaseIntensity;
            }

            // Замеряем время выполнения шага симуляции (CPU ms)
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();

            Core.Step(Time.deltaTime);

            stopwatch.Stop();
            StepTimeMs = (float)stopwatch.Elapsed.TotalMilliseconds;

            // --- Вывод статистики в консоль ---
            if (LogStatsToConsole)
            {
                // Накапливаем данные (используем unscaledDeltaTime, чтобы лог работал даже на паузе)
                _logTimer += Time.unscaledDeltaTime;
                _accumulatedStepMs += StepTimeMs;
                _stepCount++;

                if (_logTimer >= LogIntervalSeconds)
                {
                    // Считаем среднее время шага ядра за интервал
                    float avgStepMs = _stepCount > 0 ? _accumulatedStepMs / _stepCount : 0f;

                    Debug.Log($"<color=cyan>[RadiationSim]</color> " +
                              $"Частиц: <b>{ActiveParticles}</b> | " +
                              $"Ср. CPU (Ядро): <b>{avgStepMs:F2} ms</b> | " +
                              $"Текущий кадр: {StepTimeMs:F2} ms");

                    // Сбрасываем таймеры
                    _logTimer = 0f;
                    _accumulatedStepMs = 0f;
                    _stepCount = 0;
                }
            }
        }

        /// <summary>
        /// Регистрирует преграду в ядре.
        /// </summary>
        public void RegisterInteractable(IRadiationInteractable obj)
        {
            Core?.RegisterInteractable(obj);
        }

        /// <summary>
        /// Удаляет преграду из ядра.
        /// </summary>
        public void UnregisterInteractable(IRadiationInteractable obj)
        {
            Core?.UnregisterInteractable(obj);
        }
    }
}