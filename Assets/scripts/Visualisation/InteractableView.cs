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

        private Collider _collider;

        private Outline _outline;

        [Header("Настройки взаимодействия")]
        public bool IsEnabled = true;

        protected SimulationRunner Runner;
        public IRadiationInteractable CoreObject { get; protected set; }

        protected virtual void Start()
        {
            _collider = GetComponent<Collider>();

            Runner = FindAnyObjectByType<SimulationRunner>();
            if (Runner == null)
            {
                Debug.LogError("SimulationRunner не найден на сцене!");
                return;
            }

            CoreObject = CreateCoreObject();
            SyncTransformToCore();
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
            SyncTransformToCore();
        }

        protected void SyncTransformToCore()
        {
            if (CoreObject == null) return;

            CoreObject.Rotation = transform.rotation;
            CoreObject.IsEnabled = IsEnabled;

            if (_collider is BoxCollider box)
            {
                CoreObject.Position = transform.TransformPoint(box.center);
                Vector3 lossy = transform.lossyScale;
                CoreObject.Scale = new Vector3(
                    Mathf.Abs(box.size.x * lossy.x),
                    Mathf.Abs(box.size.y * lossy.y),
                    Mathf.Abs(box.size.z * lossy.z));
            }
            else if (_collider is SphereCollider sphere)
            {
                CoreObject.Position = transform.TransformPoint(sphere.center);
                Vector3 lossy = transform.lossyScale;
                float maxAxis = Mathf.Max(Mathf.Abs(lossy.x), Mathf.Max(Mathf.Abs(lossy.y), Mathf.Abs(lossy.z)));
                CoreObject.Scale = Vector3.one * (sphere.radius * 2f * maxAxis);
            }
            else
            {
                CoreObject.Position = transform.position;
                CoreObject.Scale = transform.localScale;
            }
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