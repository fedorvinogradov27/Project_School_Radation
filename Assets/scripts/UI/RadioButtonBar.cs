using System;
using UnityEngine;
using UnityEngine.UI;

namespace RadiationSim.UI
{
    public class RadioButtonBar : MonoBehaviour
    {
        [Header("Кнопки полосы (по порядку)")]
        [SerializeField] private Button[] _buttons;

        [Header("Цвета состояний")]
        [SerializeField] private Color _activeColor = new Color(0.2f, 0.75f, 1f, 1f);   // Голубой (активна)
        [SerializeField] private Color _inactiveColor = new Color(0.35f, 0.35f, 0.4f, 1f); // Серый (отжата)

        public int SelectedIndex { get; private set; } = -1;
        public event Action<int> OnSelectionChanged;

        private void Awake()
        {
            for (int i = 0; i < _buttons.Length; i++)
            {
                int index = i; // Захватываем индекс для лямбды
                if (_buttons[i] != null)
                    _buttons[i].onClick.AddListener(() => Select(index, true));
            }
        }

        /// <summary>
        /// Выбирает кнопку по индексу, отжимает остальные и обновляет их внешний вид.
        /// </summary>
        public void Select(int index, bool notify = true)
        {
            if (_buttons == null || index < 0 || index >= _buttons.Length) return;
            if (SelectedIndex == index) return;

            SelectedIndex = index;
            UpdateVisuals();

            if (notify)
                OnSelectionChanged?.Invoke(SelectedIndex);
        }

        private void UpdateVisuals()
        {
            for (int i = 0; i < _buttons.Length; i++)
            {
                if (_buttons[i] == null) continue;

                bool isSelected = (i == SelectedIndex);

                // Меняем цвет кнопки (Target Graphic)
                if (_buttons[i].targetGraphic != null)
                    _buttons[i].targetGraphic.color = isSelected ? _activeColor : _inactiveColor;

                // Чтобы выбранная кнопка визуально выглядела "вдавленной" и не мигала при наведении
                var colors = _buttons[i].colors;
                colors.normalColor = isSelected ? _activeColor : _inactiveColor;
                colors.selectedColor = isSelected ? _activeColor : _inactiveColor;
                _buttons[i].colors = colors;
            }
        }
    }
}