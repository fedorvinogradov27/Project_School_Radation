using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using RadiationSim.Visuals;
using RadiationSim.Interaction;

namespace RadiationSim.UI
{
    public class DebugAndControlUI : MonoBehaviour
    {
        [SerializeField] 
        private Button _quitButton;

        [Header("Глобальные ссылки")]
        public SimulationRunner Runner;
        public SceneSwitcherUI SceneSwitcher;
        public DosimeterGridManager GridManager;

        [Header("Инфо-панель (Текст)")]
        public TextMeshProUGUI TextFps;
        public TextMeshProUGUI TextCpuGpu;
        public TextMeshProUGUI TextParticles;

        [Header("Глобальное управление")]
        public Button BtnPausePlay;
        public TextMeshProUGUI TxtPausePlay;
        public Slider SliderSpeed;
        public Button BtnRestart;
        public Image ImgPausePlay;      
        public Sprite SpritePlay;       
        public Sprite SpritePause;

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
        private readonly FrameTiming[] _frameTimings = new FrameTiming[1];

        private void Start()
        {
            // Автопоиск SceneSwitcherUI на этом же Canvas, если забыли перетащить в инспекторе
            if (SceneSwitcher == null)
                SceneSwitcher = GetComponentInChildren<SceneSwitcherUI>();

            ObjectSelectorAndDragger.OnObjectSelected += HandleObjectSelected;

            if (BtnPausePlay != null) BtnPausePlay.onClick.AddListener(TogglePause);
            if (BtnRestart != null) BtnRestart.onClick.AddListener(HandleRestart);

            if (SliderSpeed != null) SliderSpeed.onValueChanged.AddListener(v => { if (Runner != null) Runner.SimulationSpeed = v; });
            if (DropdownMode != null) DropdownMode.onValueChanged.AddListener(v => { if (Runner != null) Runner.Mode = (Core.EmitterMode)v; });
            if (SliderSpawnRate != null) SliderSpawnRate.onValueChanged.AddListener(v => { if (Runner != null) Runner.SpawnRate = (int)v; });
            if (SliderIntensity != null) SliderIntensity.onValueChanged.AddListener(v => { if (Runner != null) Runner.BaseIntensity = v; });

            // ДОБАВЛЕНА ПОДПИСКА ДЛЯ УГЛА КОНУСА
            if (SliderConeAngle != null)
                SliderConeAngle.onValueChanged.AddListener(v => { if (Runner != null) Runner.ConeAngle = v; });

            // Подписки контекстной панели (один раз в Start, без накопления дублей)
            if (SliderObjSize != null)
                SliderObjSize.onValueChanged.AddListener(v =>
                {
                    if (_selectedBarrier != null)
                        _selectedBarrier.transform.localScale = Vector3.one * v;
                });

            if (SliderDensity != null)
                SliderDensity.onValueChanged.AddListener(v =>
                {
                    if (_selectedBarrier != null) _selectedBarrier.Density = v;
                });

            if (SliderMagnetStrength != null)
                SliderMagnetStrength.onValueChanged.AddListener(v =>
                {
                    if (_selectedBarrier != null) _selectedBarrier.MagneticStrength = v;
                });

            if (SliderGasSlowdown != null)
                SliderGasSlowdown.onValueChanged.AddListener(v =>
                {
                    if (_selectedBarrier != null) _selectedBarrier.SlowdownCoefficient = v;
                });

            if (ContextPanelRoot != null) ContextPanelRoot.SetActive(false);

            SyncUIWithSimulation();

            if (SliderGridSize != null)
                SliderGridSize.onValueChanged.AddListener(v =>
                {
                    if (GridManager != null)
                    {
                        GridManager.GridWidth = (int)v;
                        GridManager.GridDepth = (int)v; // Меняем сразу и ширину, и глубину
                        GridManager.RebuildGrid();      // Принудительно перестраиваем
                    }
                });

            if (SliderGridSpacing != null)
                SliderGridSpacing.onValueChanged.AddListener(v =>
                {
                    if (GridManager != null)
                    {
                        GridManager.Spacing = v;
                        GridManager.RebuildGrid();
                    }
                });

            if (ContextPanelRoot != null) ContextPanelRoot.SetActive(false);
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void OnDestroy()
        {
            ObjectSelectorAndDragger.OnObjectSelected -= HandleObjectSelected;
        }

        private void Update()
        {
            if (Runner == null) return;

            // 1. FPS (сглаженный)
            if (Time.unscaledDeltaTime > 0f)
                _fps = Mathf.Lerp(_fps, 1f / Time.unscaledDeltaTime, Time.unscaledDeltaTime * 5f);

            if (TextFps != null) TextFps.text = $"FPS: {Mathf.RoundToInt(_fps)}";

            // 2. CPU/GPU Время
            FrameTimingManager.CaptureFrameTimings();
            if (FrameTimingManager.GetLatestTimings(1, _frameTimings) > 0)
                _gpuTimeMs = (float)_frameTimings[0].gpuFrameTime;

            if (TextCpuGpu != null)
                TextCpuGpu.text = $"CPU (Ядро): {Runner.StepTimeMs:F2} ms\n \n GPU: {_gpuTimeMs:F2} ms";

            // 3. Частицы
            if (TextParticles != null)
                TextParticles.text = $"Частиц: {Runner.ActiveParticles}";

            // 4. Синхронизация размера выделенного объекта
            if (_selectedBarrier != null && SliderObjSize != null)
                SliderObjSize.SetValueWithoutNotify(_selectedBarrier.transform.localScale.x);
        }

        private void TogglePause()
        {
            if (Runner == null) return;
            Runner.IsPaused = !Runner.IsPaused;
            if (ImgPausePlay != null)
            {
                ImgPausePlay.sprite = Runner.IsPaused ? SpritePlay : SpritePause;
            }
        }

        private void HandleRestart()
        {
            if (SceneSwitcher != null)
            {
                SceneSwitcher.ReloadCurrentScene();
            }
            else
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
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
            if (ContextTitle != null) ContextTitle.text = _selectedBarrier.gameObject.name;

            if (PanelDensity != null) PanelDensity.SetActive(false);
            if (PanelMagnet != null) PanelMagnet.SetActive(false);
            if (PanelGas != null) PanelGas.SetActive(false);

            var type = _selectedBarrier.GetBarrierType();
            switch (type)
            {
                case BarrierType.Attenuation:
                    if (PanelDensity != null) PanelDensity.SetActive(true);
                    if (SliderDensity != null) SliderDensity.SetValueWithoutNotify(_selectedBarrier.Density);
                    break;

                case BarrierType.Electromagnet:
                    if (PanelMagnet != null) PanelMagnet.SetActive(true);
                    if (SliderMagnetStrength != null) SliderMagnetStrength.SetValueWithoutNotify(_selectedBarrier.MagneticStrength);
                    break;

                case BarrierType.GasModerator:
                    if (PanelGas != null) PanelGas.SetActive(true);
                    if (SliderGasSlowdown != null) SliderGasSlowdown.SetValueWithoutNotify(_selectedBarrier.SlowdownCoefficient);
                    break;
            }
        }
        public void QuitApplication()
        {
            Application.Quit();
        }
        private void SyncUIWithSimulation()
        {
            if (Runner != null)
            {
                if (SliderSpeed != null)
                    SliderSpeed.SetValueWithoutNotify(Runner.SimulationSpeed);

                if (SliderIntensity != null)
                    SliderIntensity.SetValueWithoutNotify(Runner.BaseIntensity);

                if (SliderSpawnRate != null)
                    SliderSpawnRate.SetValueWithoutNotify(Runner.SpawnRate);

                // ДОБАВЛЕНА СИНХРОНИЗАЦИЯ УГЛА
                if (SliderConeAngle != null)
                    SliderConeAngle.SetValueWithoutNotify(Runner.ConeAngle);

                if (DropdownMode != null)
                {
                    DropdownMode.SetValueWithoutNotify((int)Runner.Mode);
                    DropdownMode.RefreshShownValue();
                }

                if (TxtPausePlay != null)
                    TxtPausePlay.text = Runner.IsPaused ? "Play" : "Pause";
                if (ImgPausePlay != null && SpritePlay != null && SpritePause != null)
                    ImgPausePlay.sprite = Runner.IsPaused ? SpritePlay : SpritePause;

            }

            if (GridManager != null)
            {
                if (SliderGridSize != null)
                    SliderGridSize.SetValueWithoutNotify(GridManager.GridWidth);
                if (SliderGridSpacing != null)
                    SliderGridSpacing.SetValueWithoutNotify(GridManager.Spacing);
            }
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (Runner == null)
                Runner = FindFirstObjectByType<SimulationRunner>();

            if (GridManager == null)
                GridManager = FindFirstObjectByType<DosimeterGridManager>();

            _selectedBarrier = null;
            if (ContextPanelRoot != null)
                ContextPanelRoot.SetActive(false);

            SyncUIWithSimulation();
        }
    }
}