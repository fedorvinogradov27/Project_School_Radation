using UnityEngine;
using RadiationSim.Visuals;
using System;
using UnityEngine.EventSystems;

namespace RadiationSim.Interaction
{
    public class ObjectSelectorAndDragger : MonoBehaviour
    {
        public static event Action<InteractableView> OnObjectSelected;

        [Header("Настройки перетаскивания")]
        public float TableHeightY = 0f; // Высота поверхности стола
        public float RotationSpeed = 100f;
        public LayerMask DraggableLayers = ~0; // Все слои

        private Camera _cam;
        private InteractableView _selectedObject;
        private Vector3 _dragOffset;
        private float _targetY;
        private bool _isDragging;

        private void Awake()
        {
            _cam = Camera.main;
        }

        private void Update()
        {
            _cam = Camera.main;
            if (_cam == null) return;
            // 1. Выделение и начало перетаскивания
            if (Input.GetMouseButtonDown(0))
            {
                if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                    return;

                Ray ray = _cam.ScreenPointToRay(Input.mousePosition);
                if (Physics.Raycast(ray, out RaycastHit hit, 1000f, DraggableLayers))
                {
                    var view = hit.collider.GetComponentInParent<InteractableView>();
                    if (view != null)
                    {
                        SelectObject(view);

                        // Вычисляем нужную высоту Y так, чтобы НИЗ модели лег ровно на TableHeightY
                        _targetY = CalculateGroundedY(view.transform);

                        // Плоскость перетаскивания строим на высоте объекта, чтобы не было скачка из-за перспективы
                        Plane plane = new Plane(Vector3.up, new Vector3(0f, _targetY, 0f));
                        if (plane.Raycast(ray, out float enter))
                        {
                            Vector3 hitPoint = ray.GetPoint(enter);
                            _dragOffset = view.transform.position - hitPoint;
                            _dragOffset.y = 0f;
                            _isDragging = true;
                        }
                    }
                    else
                    {
                        DeselectObject();
                    }
                }
                else
                {
                    DeselectObject();
                }
            }

            // 2. Процесс перетаскивания
            if (Input.GetMouseButton(0) && _isDragging && _selectedObject != null)
            {
                Ray ray = _cam.ScreenPointToRay(Input.mousePosition);
                Plane plane = new Plane(Vector3.up, new Vector3(0f, _targetY, 0f));
                if (plane.Raycast(ray, out float enter))
                {
                    Vector3 hitPoint = ray.GetPoint(enter);
                    Vector3 newPos = hitPoint + _dragOffset;
                    newPos.y = _targetY; // Дно модели всегда ровно на столе
                    _selectedObject.transform.position = newPos;
                }
            }

            // Отпускание мыши
            if (Input.GetMouseButtonUp(0)) _isDragging = false;

            // 3. Вращение (Колесо мыши или Q/E)
            if (_selectedObject != null)
            {
                float scroll = Input.mouseScrollDelta.y;
                float keyRot = 0f;
                if (Input.GetKey(KeyCode.Q)) keyRot = 1f;
                if (Input.GetKey(KeyCode.E)) keyRot = -1f;

                if (Mathf.Abs(scroll) > 0.01f || Mathf.Abs(keyRot) > 0.01f)
                {
                    _selectedObject.transform.Rotate(Vector3.up, (scroll * 5f + keyRot * RotationSpeed * Time.deltaTime), Space.World);
                }
            }
        }

        /// <summary>
        /// Возвращает Y-координату для transform.position, при которой самая нижняя точка модели касается TableHeightY.
        /// </summary>
        private float CalculateGroundedY(Transform target)
        {
            Renderer[] renderers = target.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
                return TableHeightY;

            Bounds combinedBounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                combinedBounds.Encapsulate(renderers[i].bounds);

            // Расстояние от Pivot объекта до его нижней визуальной границы
            float pivotToBottom = target.position.y - combinedBounds.min.y;
            return TableHeightY + pivotToBottom;
        }

        private void SelectObject(InteractableView view)
        {
            if (_selectedObject == view) return;

            DeselectObject();
            _selectedObject = view;
            _selectedObject.SetHighlight(true);

            OnObjectSelected?.Invoke(_selectedObject);
        }

        private void DeselectObject()
        {
            if (_selectedObject != null)
            {
                _selectedObject.SetHighlight(false);
                _selectedObject = null;
                OnObjectSelected?.Invoke(null);
            }
        }
    }
}