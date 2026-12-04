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
        public float TableHeightY = 1f; // Если стол на высоте 1, ставьте 1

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
            // Если параметры сетки изменились в инспекторе — пересоздаем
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
            foreach (var obj in _spawnedObjects) Destroy(obj);
            _spawnedObjects.Clear();

            if (DosimeterPrefab == null) return;

            Vector3 offset = new Vector3((GridWidth - 1) * Spacing * 0.5f, 0, (GridDepth - 1) * Spacing * 0.5f);

            for (int x = 0; x < GridWidth; x++)
            {
                for (int z = 0; z < GridDepth; z++)
                {
                    Vector3 pos = transform.position + new Vector3(x * Spacing, 0, z * Spacing) - offset;

                    // Просто создаем префаб. Всю работу с ядром и покраску сделает RadiationBarrierView!
                    GameObject go = Instantiate(DosimeterPrefab, pos, Quaternion.identity, transform);
                    go.transform.rotation = Quaternion.Euler(270f, 0f, 0f);
                    go.transform.localScale = Vector3.one * (SphereRadius * 2f);

                    _spawnedObjects.Add(go);
                }
            }
        }
    }
}