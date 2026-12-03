using UnityEngine;
using RadiationSim.Core;

namespace RadiationSim.Visuals
{
    public abstract class InteractableView : MonoBehaviour
    {
        [Header("Выделение (Quick Outline)")]
        [SerializeField] private Color _outlineColor = new Color(1f, 0.55f, 0f, 1f);
        [Range(0f, 10f)]
        [SerializeField] private float _outlineWidth = 5f;
        [SerializeField] private Outline.Mode _outlineMode = Outline.Mode.OutlineAll;

        private Outline _outline;

        [Header("Настройки взаимодействия")]
        public bool IsEnabled = true;

        [Header("Outline")]
        public GameObject OutlineObject; // Дочерний объект с материалом обводки

        protected SimulationRunner Runner;
        public IRadiationInteractable CoreObject { get; protected set; }

        protected virtual void Start()
        {
            Runner = FindObjectOfType<SimulationRunner>();
            if (Runner == null)
            {
                Debug.LogError("SimulationRunner не найден на сцене!");
                return;
            }

            // Создаем объект в ядре (реализуется в наследниках)
            CoreObject = CreateCoreObject();
            Runner.RegisterInteractable(CoreObject);

            SetHighlight(false);
        }

        private void EnsureOutline()
        {
            if (_outline != null) return;

            _outline = GetComponent<Outline>();
            if (_outline == null)
                _outline = gameObject.AddComponent<Outline>();

            _outline.OutlineMode = _outlineMode;
            _outline.OutlineColor = _outlineColor;
            _outline.OutlineWidth = _outlineWidth;
            _outline.enabled = false;
        }

        protected virtual void OnDestroy()
        {
            if (Runner != null && CoreObject != null)
                Runner.UnregisterInteractable(CoreObject);
        }

        protected virtual void Update()
        {
            if (CoreObject == null) return;

            // Синхронизируем трансформ из Unity в Ядро каждый кадр
            CoreObject.Position = transform.position;
            CoreObject.Rotation = transform.rotation;
            CoreObject.Scale = transform.localScale;
            CoreObject.IsEnabled = IsEnabled;
        }

        // Включает/выключает обводку (например, при наведении мыши или выделении в UI)
        public virtual void SetHighlight(bool isHighlighted)
        {
            EnsureOutline();

            if (isHighlighted)
            {
                _outline.OutlineMode = _outlineMode;
                _outline.OutlineColor = _outlineColor;
                _outline.OutlineWidth = _outlineWidth;
            }

            _outline.enabled = isHighlighted;
        }

        // Абстрактный метод, который каждый наследник реализует по-своему
        protected abstract IRadiationInteractable CreateCoreObject();
    }
}