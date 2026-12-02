using UnityEngine;
using RadiationSim.Core;

namespace RadiationSim.Visuals
{
    public abstract class InteractableView : MonoBehaviour
    {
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
        public void SetHighlight(bool active)
        {
            if (OutlineObject != null)
                OutlineObject.SetActive(active);
        }

        // Абстрактный метод, который каждый наследник реализует по-своему
        protected abstract IRadiationInteractable CreateCoreObject();
    }
}