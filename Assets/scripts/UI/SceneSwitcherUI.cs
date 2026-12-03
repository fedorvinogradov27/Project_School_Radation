using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RadiationSim.UI
{
    public class SceneSwitcherUI : MonoBehaviour
    {
        [Serializable]
        public struct SceneEntry
        {
            public string DisplayName; // Название, которое увидит пользователь в Dropdown
            public string SceneName;   // Точное имя файла .unity без расширения
        }

        [Header("UI")]
        [SerializeField] private TMP_Dropdown _sceneDropdown;
        private static int _lastSelectedIndex = -1;

        [Header("Сцены (обязательно добавить в Build Settings)")]
        [SerializeField]
        private List<SceneEntry> _scenes = new List<SceneEntry>
        {
            new SceneEntry { DisplayName = "1. Затухание (Бетон)", SceneName = "Scene1_Attenuation" },
            new SceneEntry { DisplayName = "2. Зеркало и магниты", SceneName = "Scene2_MirrorMagnet" },
            new SceneEntry { DisplayName = "3. Вторичная эмиссия", SceneName = "Scene3_SecondaryEmission" }
        };

        private void OnEnable()
        {
            if (_sceneDropdown == null) return;

            PopulateDropdown();
            SyncDropdownWithActiveScene();
            _sceneDropdown.onValueChanged.AddListener(OnDropdownChanged);
        }

        private void OnDisable()
        {
            if (_sceneDropdown != null)
                _sceneDropdown.onValueChanged.RemoveListener(OnDropdownChanged);
        }

        private void PopulateDropdown()
        {
            _sceneDropdown.ClearOptions();
            var options = new List<string>(_scenes.Count);
            for (int i = 0; i < _scenes.Count; i++)
                options.Add(_scenes[i].DisplayName);

            _sceneDropdown.AddOptions(options);
        }

        private void SyncDropdownWithActiveScene()
        {
            string activeSceneName = SceneManager.GetActiveScene().name;
            int index = _scenes.FindIndex(s =>
                string.Equals(s.SceneName.Trim(), activeSceneName, StringComparison.OrdinalIgnoreCase));

            if (index < 0 && _lastSelectedIndex >= 0 && _lastSelectedIndex < _scenes.Count)
                index = _lastSelectedIndex;

            if (index >= 0)
            {
                _lastSelectedIndex = index;
                _sceneDropdown.SetValueWithoutNotify(index);
                _sceneDropdown.RefreshShownValue(); // <-- обновляет видимый текст на кнопке
            }
        }

        private void OnDropdownChanged(int index)
        {
            if (index < 0 || index >= _scenes.Count) return;

            string targetScene = _scenes[index].SceneName;
            if (SceneManager.GetActiveScene().name == targetScene) return;

            Time.timeScale = 1f;
            SceneManager.LoadScene(targetScene);
        }

        /// <summary>Можно привязать к кнопке «Перезагрузка симуляции» в UI.</summary>
        public void ReloadCurrentScene()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }
}