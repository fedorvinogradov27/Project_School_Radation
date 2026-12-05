using System;
using UnityEngine;
using UnityEngine.UI;

namespace RadiationSim.UI
{
    public class RadioButtonBar : MonoBehaviour
    {
        [Header(" нопки полосы (по пор€дку)")]
        [SerializeField] private Button[] _buttons;

        [Header("÷вета состо€ний")]
        [SerializeField] private Color _activeColor = new Color(0.2f, 0.75f, 1f, 1f);   
        [SerializeField] private Color _inactiveColor = new Color(0.35f, 0.35f, 0.4f, 1f); 

        public int SelectedIndex { get; private set; } = -1;
        public event Action<int> OnSelectionChanged;

        private void Awake()
        {
            for (int i = 0; i < _buttons.Length; i++)
            {
                int index = i; 
                if (_buttons[i] != null)
                    _buttons[i].onClick.AddListener(() => Select(index, true));
            }
        }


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

                if (_buttons[i].targetGraphic != null)
                    _buttons[i].targetGraphic.color = isSelected ? _activeColor : _inactiveColor;

                var colors = _buttons[i].colors;
                colors.normalColor = isSelected ? _activeColor : _inactiveColor;
                colors.selectedColor = isSelected ? _activeColor : _inactiveColor;
                _buttons[i].colors = colors;
            }
        }
    }
}