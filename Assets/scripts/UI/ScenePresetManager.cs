using UnityEngine;
using System.Collections.Generic;
using RadiationSim.Visuals;

namespace RadiationSim.Presets
{
    public class ScenePresetManager : MonoBehaviour
    {
        [Header("Префабы для сцен")]
        public GameObject EmitterPrefab; // Можно использовать пустышку
        public GameObject CubePrefab;    // Для стен и зеркал
        public GameObject SpherePrefab;  // Для магнитов и дозиметров

        public SimulationRunner Runner;
        public DosimeterGridManager GridManager;

        private List<GameObject> _spawnedObjects = new List<GameObject>();

        private void Start()
        {
            LoadPreset(0); // По умолчанию грузим первую сцену
        }

        public void LoadPreset(int index)
        {
            ClearCurrent();

            switch (index)
            {
                case 0: LoadScene1_Attenuation(); break;
                case 1: LoadScene2_MirrorAndMagnet(); break;
                case 2: LoadScene3_SecondaryEmission(); break;
            }
        }

        private void ClearCurrent()
        {
            foreach (var obj in _spawnedObjects) Destroy(obj);
            _spawnedObjects.Clear();

            // Сбрасываем настройки раннера
            if (Runner != null)
            {
                Runner.Mode = Core.EmitterMode.Omnidirectional;
                Runner.transform.position = Vector3.zero; // Позиция излучателя
            }
            if (GridManager != null) GridManager.GridWidth = 0; // Отключаем сетку
        }

        private GameObject Spawn(GameObject prefab, Vector3 pos, Vector3 scale, Quaternion rot, Visuals.BarrierType type, string name)
        {
            GameObject go = Instantiate(prefab, pos, rot, transform);
            go.transform.localScale = scale;
            go.name = name;

            var view = go.AddComponent<RadiationBarrierView>();
            view.SetBarrierType(type);

            _spawnedObjects.Add(go);
            return go;
        }

        // --- Сцена 1: Экспоненциальное затухание ---
        private void LoadScene1_Attenuation()
        {
            Runner.transform.position = new Vector3(0, 1, -5);
            Runner.Mode = Core.EmitterMode.Cone;

            // 3 бетонных блока разной толщины
            Spawn(CubePrefab, new Vector3(0, 1, 0), new Vector3(4, 4, 0.5f), Quaternion.identity, Visuals.BarrierType.Attenuation, "Concrete_Thin");
            Spawn(CubePrefab, new Vector3(0, 1, 3), new Vector3(4, 4, 1.0f), Quaternion.identity, Visuals.BarrierType.Attenuation, "Concrete_Med");
            Spawn(CubePrefab, new Vector3(0, 1, 6), new Vector3(4, 4, 2.0f), Quaternion.identity, Visuals.BarrierType.Attenuation, "Concrete_Thick");

            // Сетка дозиметров сзади
            GridManager.transform.position = new Vector3(0, 1, 10);
            GridManager.GridWidth = 5;
            GridManager.GridDepth = 5;
        }

        // --- Сцена 2: Зеркало и магнит ---
        private void LoadScene2_MirrorAndMagnet()
        {
            Runner.transform.position = new Vector3(-6, 1, 0);
            Runner.Mode = Core.EmitterMode.Beam;

            // Зеркало под углом 45 градусов
            Spawn(CubePrefab, new Vector3(0, 1, 0), new Vector3(4, 4, 0.2f), Quaternion.Euler(0, 45, 0), Visuals.BarrierType.ReflectiveMirror, "Mirror");

            // Активный магнит, заворачивающий поток
            var magnet = Spawn(SpherePrefab, new Vector3(3, 1, 3), new Vector3(6, 6, 6), Quaternion.identity, Visuals.BarrierType.Electromagnet, "ActiveMagnet");
            magnet.GetComponent<RadiationBarrierView>().MagneticStrength = 15f;

            // 2 неактивных магнита в стороне
            Spawn(SpherePrefab, new Vector3(6, 1, -2), Vector3.one * 3, Quaternion.identity, Visuals.BarrierType.Electromagnet, "IdleMagnet_1");
            Spawn(SpherePrefab, new Vector3(-2, 1, 5), Vector3.one * 3, Quaternion.identity, Visuals.BarrierType.Electromagnet, "IdleMagnet_2");

            // Коробка (3 стены) и дозиметр внутри
            Spawn(CubePrefab, new Vector3(5, 1, 7), new Vector3(4, 4, 0.2f), Quaternion.identity, Visuals.BarrierType.Opaque, "Box_Back");
            Spawn(CubePrefab, new Vector3(3, 1, 5), new Vector3(0.2f, 4, 4), Quaternion.identity, Visuals.BarrierType.Opaque, "Box_SideL");
            Spawn(CubePrefab, new Vector3(7, 1, 5), new Vector3(0.2f, 4, 4), Quaternion.identity, Visuals.BarrierType.Opaque, "Box_SideR");

            var dos = Spawn(SpherePrefab, new Vector3(5, 1, 6), Vector3.one * 1.5f, Quaternion.identity, Visuals.BarrierType.DosimeterSphere, "Box_Dosimeter");
        }

        // --- Сцена 3: Вторичная эмиссия ---
        private void LoadScene3_SecondaryEmission()
        {
            Runner.transform.position = new Vector3(-8, 2, 0);
            Runner.Mode = Core.EmitterMode.Beam;

            // Газовый замедлитель
            Spawn(CubePrefab, new Vector3(-3, 2, 0), new Vector3(2, 4, 4), Quaternion.identity, Visuals.BarrierType.GasModerator, "GasModerator");

            // Графитовый стержень
            var rod = Spawn(CubePrefab, new Vector3(2, 2, 0), new Vector3(0.5f, 5, 0.5f), Quaternion.identity, Visuals.BarrierType.SecondaryEmitterRod, "GraphiteRod");
            rod.GetComponent<RadiationBarrierView>().RodCriticalDose = 30f; // Понижаем порог для теста

            // Окружаем стержень дозиметрами
            for (int i = 0; i < 6; i++)
            {
                float angle = i * Mathf.PI * 2f / 6f;
                Vector3 pos = new Vector3(2 + Mathf.Cos(angle) * 4f, 2, Mathf.Sin(angle) * 4f);
                Spawn(SpherePrefab, pos, Vector3.one * 1.5f, Quaternion.identity, Visuals.BarrierType.DosimeterSphere, $"Rod_Dosimeter_{i}");
            }
        }
    }
}