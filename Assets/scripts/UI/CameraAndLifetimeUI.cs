using UnityEngine;
using UnityEngine.SceneManagement;
using RadiationSim.Visuals;

namespace RadiationSim.UI
{
    public class CameraAndLifetimeUI : MonoBehaviour
    {
        [Header("1. ѕереключение камер (3 кнопки)")]
        [SerializeField] private RadioButtonBar _cameraBar;
        [SerializeField] private Camera[] _cameras; // 0 Ч главна€, 1 и 2 Ч дополнительные

        [Header("2. ћакс. врем€ жизни частиц (4 кнопки)")]
        [SerializeField] private RadioButtonBar _lifetimeBar;
        [SerializeField] private float[] _maxLifetimePresets = { 2f, 4f, 6f, 10f };
        [SerializeField] private int _defaultLifetimeIndex = 0;

        [Header("—сылки")]
        [SerializeField] private SimulationRunner _runner;

        private void OnEnable()
        {
            if (_cameraBar != null)
                _cameraBar.OnSelectionChanged += SwitchCamera;

            if (_lifetimeBar != null)
                _lifetimeBar.OnSelectionChanged += ApplyMaxLifetime;

            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDisable()
        {
            if (_cameraBar != null)
                _cameraBar.OnSelectionChanged -= SwitchCamera;

            if (_lifetimeBar != null)
                _lifetimeBar.OnSelectionChanged -= ApplyMaxLifetime;

            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void Start()
        {
            InitState();
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (_runner == null)
                _runner = FindAnyObjectByType<SimulationRunner>();

            InitState();
        }

        private void InitState()
        {
            if (_runner == null)
                _runner = FindAnyObjectByType<SimulationRunner>();

            // »значально активна 1-€ камера (индекс 0)
            if (_cameraBar != null && _cameras != null && _cameras.Length > 0)
            {
                _cameraBar.Select(0, notify: false);
                SwitchCamera(0);
            }

            // »значально активен пресет времени жизни по умолчанию
            if (_lifetimeBar != null && _maxLifetimePresets != null && _maxLifetimePresets.Length > 0)
            {
                int idx = Mathf.Clamp(_defaultLifetimeIndex, 0, _maxLifetimePresets.Length - 1);
                _lifetimeBar.Select(idx, notify: false);
                ApplyMaxLifetime(idx);
            }
        }

        private void SwitchCamera(int index)
        {
            if (_cameras == null || index < 0 || index >= _cameras.Length) return;

            for (int i = 0; i < _cameras.Length; i++)
            {
                if (_cameras[i] == null) continue;

                bool active = (i == index);
                _cameras[i].enabled = active;

                // ќтключаем лишние AudioListener, чтобы Unity не спамила предупреждением в консоль
                var listener = _cameras[i].GetComponent<AudioListener>();
                if (listener != null)
                    listener.enabled = active;
            }
        }

        private void ApplyMaxLifetime(int index)
        {
            if (_runner == null || _maxLifetimePresets == null) return;
            if (index < 0 || index >= _maxLifetimePresets.Length) return;

            _runner.MinLifetime = 1f;
            _runner.MaxLifetime = _maxLifetimePresets[index];
        }
    }
}