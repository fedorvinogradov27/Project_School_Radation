using System.Collections.Generic;
using UnityEngine;

namespace RadiationSim.Visuals
{
    public class DosimeterGridManager : MonoBehaviour
    {
        [Header("Настройки сетки")]
        public int GridWidth = 0;
        public int GridDepth = 0;
        public float Spacing = 2f;
        public float SphereRadius = 0.5f;

        [Header("Высота стола")]
        [Tooltip("На какой высоте (Y) должны летать дозиметры")]
        public float TableHeightY = 1f;

        [Header("Префаб дозиметра")]
        [Tooltip("На префабе уже должен висеть RadiationBarrierView с типом 'DosimeterSphere'")]
        public GameObject DosimeterPrefab;

        private List<GameObject> _spawnedObjects = new List<GameObject>();
        private int _lastWidth, _lastDepth;

        private void Start()
        {
            RebuildGrid();
        }

        private void Update()
        {
            if (GridWidth != _lastWidth || GridDepth != _lastDepth)
            {
                RebuildGrid();
            }
        }

        public void RebuildGrid()
        {
            _lastWidth = GridWidth;
            _lastDepth = GridDepth;

            // Удаляем старую сетку
            foreach (var obj in _spawnedObjects)
            {
                if (obj != null) Destroy(obj);
            }
            _spawnedObjects.Clear();

            if (DosimeterPrefab == null || GridWidth <= 0 || GridDepth <= 0) return;

            Vector3 offset = new Vector3((GridWidth - 1) * Spacing * 0.5f, 0, (GridDepth - 1) * Spacing * 0.5f);

            int counter = 1; // <--- ДОБАВЛЕН СЧЕТЧИК

            for (int x = 0; x < GridWidth; x++)
            {
                for (int z = 0; z < GridDepth; z++)
                {
                    Vector3 pos = transform.position + new Vector3(x * Spacing, TableHeightY, z * Spacing) - offset;

                    GameObject go = Instantiate(DosimeterPrefab, pos, Quaternion.identity, transform);

                    // <--- ПЕРЕИМЕНОВЫВАЕМ ОБЪЕКТ --->
                    // Формат "D2" делает так, чтобы числа были двузначными (01, 02, ... 10, 11). 
                    // Это нужно, чтобы в Hierarchy они не сортировались как 1, 10, 2, 3...
                    go.name = $"indicator_{counter:D2}";
                    counter++;
                    // ---------------------------------

                    go.transform.rotation = Quaternion.Euler(270f, 0f, 0f);

                    _spawnedObjects.Add(go);
                }
            }
        }
    }
}