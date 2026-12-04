using UnityEngine;
using RadiationSim.Core;

namespace RadiationSim.Visuals
{
    public abstract class InteractableView : MonoBehaviour
    {
        [Header("Физика (опционально)")]
        [Tooltip("Если задано — ядро берет позицию, поворот и размер строго с этого коллайдера (например, только с экрана зеркала).")]
        [SerializeField] private Collider _physicsCollider;

        [Header("Выделение (Quick Outline)")]
        [SerializeField] private Color _outlineColor = new Color(1f, 0.55f, 0f, 1f);
        [Range(0f, 10f)]
        [SerializeField] private float _outlineWidth = 5f;
        [SerializeField] private Outline.Mode _outlineMode = Outline.Mode.OutlineAll;

        [Header("Настройки взаимодействия")]
        public bool IsEnabled = true;

        private Collider _collider;
        private Outline _outline;

        protected SimulationRunner Runner;
        public IRadiationInteractable CoreObject { get; protected set; }

        protected virtual bool UseSphereGizmo => false;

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

            GetPhysicsBounds(out Vector3 worldPos, out Quaternion worldRot, out Vector3 worldScale);
            CoreObject.Position = worldPos;
            CoreObject.Rotation = worldRot;
            CoreObject.Scale = worldScale;
            CoreObject.IsEnabled = IsEnabled;
        }

        private void GetPhysicsBounds(out Vector3 worldPos, out Quaternion worldRot, out Vector3 worldScale)
        {
            Collider targetCol = _physicsCollider != null ? _physicsCollider : (_collider != null ? _collider : GetComponent<Collider>());
            Transform targetTr = targetCol != null ? targetCol.transform : transform;

            worldRot = targetTr.rotation;

            if (targetCol is BoxCollider box)
            {
                worldPos = targetTr.TransformPoint(box.center);
                Vector3 lossy = targetTr.lossyScale;
                worldScale = new Vector3(
                    Mathf.Abs(box.size.x * lossy.x),
                    Mathf.Abs(box.size.y * lossy.y),
                    Mathf.Abs(box.size.z * lossy.z));
            }
            else if (targetCol is SphereCollider sphere)
            {
                worldPos = targetTr.TransformPoint(sphere.center);
                Vector3 lossy = targetTr.lossyScale;
                float maxAxis = Mathf.Max(Mathf.Abs(lossy.x), Mathf.Max(Mathf.Abs(lossy.y), Mathf.Abs(lossy.z)));
                worldScale = Vector3.one * (sphere.radius * 2f * maxAxis);
            }
            else
            {
                worldPos = targetTr.position;
                worldScale = targetTr.localScale;
            }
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

        protected abstract IRadiationInteractable CreateCoreObject();

        protected virtual void OnDrawGizmosSelected()
        {
            GetPhysicsBounds(out Vector3 worldPos, out Quaternion worldRot, out Vector3 worldScale);

            Gizmos.color = Color.magenta;
            if (UseSphereGizmo)
            {
                Gizmos.DrawWireSphere(worldPos, worldScale.x * 0.5f);
            }
            else
            {
                Gizmos.matrix = Matrix4x4.TRS(worldPos, worldRot, worldScale);
                Gizmos.DrawWireCube(Vector3.zero, Vector3.one);
            }
        }
    }
}