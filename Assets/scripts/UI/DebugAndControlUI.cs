using UnityEngine;
using UnityEngine.UI;
using TMPro;
using RadiationSim.Visuals;
using RadiationSim.Interaction;
using RadiationSim.Presets;

namespace RadiationSim.UI
{
    public class DebugAndControlUI : MonoBehaviour
    {
        [Header("Глобальные ссылки")]
        public SimulationRunner Runner;
        public ScenePresetManager PresetManager;
        public DosimeterGridManager GridManager;

        [Header("Инфо-панель (Текст)")]
        public TextMeshProUGUI TextFps;
        public TextMeshProUGUI TextCpuGpu;
        public TextMeshProUGUI TextParticles;

        [Header("Глобальное управление")]
        public TMP_Dropdown DropdownScenes;
        public Button BtnPausePlay;
        public TextMeshProUGUI TxtPausePlay;
        public Slider SliderSpeed;
        public Button BtnRestart;

        [Header("Настройки излучателя")]
        public TMP_Dropdown DropdownMode;
        public Slider SliderIntensity;
        public Slider SliderSpawnRate;
        public Slider SliderConeAngle;

        [Header("Сетка дозиметров")]
        public Slider SliderGridSize;
        public Slider SliderGridSpacing;

        [Header("Контекстная панель объекта")]
        public GameObject ContextPanelRoot;
        public TextMeshProUGUI ContextTitle;
        public Slider SliderObjSize;
        public GameObject PanelDensity;
        public Slider SliderDensity;
        public GameObject PanelMagnet;
        public Slider SliderMagnetStrength;
        public GameObject PanelGas;
        public Slider SliderGasSlowdown;

        private float _fps;
        private RadiationBarrierView _selectedBarrier;
        private float _gpuTimeMs;

        private void Start()
        {
            // Подписываемся на события (безопасно, даже если UI выключат)
            ObjectSelectorAndDragger.OnObjectSelected += HandleObjectSelected;

            // Настраиваем UI
            BtnPausePlay.onClick.AddListener(TogglePause);
            BtnRestart.onClick.AddListener(() => UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex));

            SliderSpeed.onValueChanged.AddListener(v => Runner.SimulationSpeed = v);
            DropdownMode.onValueChanged.AddListener(v => Runner.Mode = (Core.EmitterMode)v);
            SliderSpawnRate.onValueChanged.AddListener(v => Runner.SpawnRate = (int)v);
            SliderIntensity.onValueChanged.AddListener(v => Runner.BaseIntensity = v);

            DropdownScenes.onValueChanged.AddListener(v => PresetManager.LoadPreset(v));

            // Скрываем контекстную панель при старте
            if (ContextPanelRoot != null) ContextPanelRoot.SetActive(false);
        }

        private void OnDestroy()
        {
            // Отписываемся, чтобы не было утечек памяти
            ObjectSelectorAndDragger.OnObjectSelected -= HandleObjectSelected;
        }

        private void Update()
        {
            if (Runner == null) return;

            // 1. FPS (сглаженный)
            _fps = Mathf.Lerp(_fps, 1f / Time.unscaledDeltaTime, Time.unscaledDeltaTime * 5f);
            if (TextFps != null) TextFps.text = $"FPS: {Mathf.RoundToInt(_fps)}";

            // 2. CPU/GPU Время
            FrameTimingManager.CaptureFrameTimings();
            var frameTimings = new FrameTiming[1];
            if (FrameTimingManager.GetLatestTimings(1, frameTimings) > 0)
            {
                _gpuTimeMs = (float)frameTimings[0].gpuFrameTime;
            }

            if (TextCpuGpu != null)
                TextCpuGpu.text = $"CPU (Ядро): {Runner.StepTimeMs:F2} ms\nGPU: {_gpuTimeMs:F2} ms";

            // 3. Частицы
            if (TextParticles != null)
                TextParticles.text = $"Частиц: {Runner.ActiveParticles}";

            // 4. Обновление состояния контекстной панели (если объект выделен)
            if (_selectedBarrier != null)
            {
                // Синхронизируем слайдеры с текущим объектом
                SliderObjSize.SetValueWithoutNotify(_selectedBarrier.transform.localScale.x);
            }
        }

        private void TogglePause()
        {
            Runner.IsPaused = !Runner.IsPaused;
            TxtPausePlay.text = Runner.IsPaused ? "Play" : "Pause";
        }

        private void HandleObjectSelected(InteractableView view)
        {
            _selectedBarrier = view as RadiationBarrierView;

            if (_selectedBarrier == null)
            {
                if (ContextPanelRoot != null) ContextPanelRoot.SetActive(false);
                return;
            }

            if (ContextPanelRoot != null) ContextPanelRoot.SetActive(true);

            // Настраиваем заголовок и скрываем все специфичные панели
            ContextTitle.text = _selectedBarrier.gameObject.name;
            PanelDensity.SetActive(false);
            PanelMagnet.SetActive(false);
            PanelGas.SetActive(false);

            // Показываем нужную панель в зависимости от типа преграды
            var type = _selectedBarrier.GetBarrierType();
            switch (type)
            {
                case Visuals.BarrierType.Attenuation:
                    PanelDensity.SetActive(true);
                    SliderDensity.SetValueWithoutNotify(_selectedBarrier.Density);
                    SliderDensity.onValueChanged.AddListener(v => _selectedBarrier.Density = v);
                    break;
                case Visuals.BarrierType.Electromagnet:
                    PanelMagnet.SetActive(true);
                    SliderMagnetStrength.SetValueWithoutNotify(_selectedBarrier.MagneticStrength);
                    SliderMagnetStrength.onValueChanged.AddListener(v => _selectedBarrier.MagneticStrength = v);
                    break;
                case Visuals.BarrierType.GasModerator:
                    PanelGas.SetActive(true);
                    SliderGasSlowdown.SetValueWithoutNotify(_selectedBarrier.SlowdownCoefficient);
                    SliderGasSlowdown.onValueChanged.AddListener(v => _selectedBarrier.SlowdownCoefficient = v);
                    break;
            }
        }
    }
}