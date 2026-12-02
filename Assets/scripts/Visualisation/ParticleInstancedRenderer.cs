using UnityEngine;
using RadiationSim.Core;

namespace RadiationSim.Visuals
{
    [RequireComponent(typeof(SimulationRunner))]
    public class ParticleInstancedRenderer : MonoBehaviour
    {
        [Header("Настройки рендера")]
        public Mesh ParticleMesh; // Сюда кидаем низкополигональный икосаэдр
        public Material ParticleMaterial; // Материал с галочкой GPU Instancing

        [Header("Визуальные параметры")]
        public float MaxScale = 0.15f; // Размер в центре
        public float MinScale = 0.02f; // Размер на краю

        private SimulationRunner _runner;

        // Буферы, создаваемые ОДИН РАЗ (до 1023 штук для одного батча)
        private const int BatchSize = 1023;
        private readonly Matrix4x4[] _matrices = new Matrix4x4[BatchSize];
        private readonly Vector4[] _colors = new Vector4[BatchSize];
        private MaterialPropertyBlock _propertyBlock;

        private void Awake()
        {
            _runner = GetComponent<SimulationRunner>();
            _propertyBlock = new MaterialPropertyBlock();
        }

        private void LateUpdate()
        {
            if (_runner == null || _runner.Core == null || ParticleMesh == null || ParticleMaterial == null) return;

            var buffer = _runner.Core.ParticleBuffer;
            int count = 0;

            for (int i = 0; i < buffer.Length; i++)
            {
                if (!buffer[i].IsActive) continue;

                RadiationParticle p = buffer[i];

                // Масштаб зависит от интенсивности
                float t = Mathf.Clamp01(p.Intensity);
                float scale = Mathf.Lerp(MinScale, MaxScale, t);

                // Цвет: Черепаший (Cherenkov) голубой. 
                // При потере интенсивности уходим в темно-синий.
                Color color = Color.Lerp(new Color(0.1f, 0.2f, 0.8f, 1f), new Color(0.2f, 1f, 1f, 1f), t);

                // HDR-эффект для ярких частиц
                if (t > 0.8f) color *= 2f;

                _matrices[count] = Matrix4x4.TRS(p.Position, Quaternion.identity, Vector3.one * scale);
                _colors[count] = color;

                count++;

                // Если набрали батч (1023) — рисуем и сбрасываем счетчик
                if (count == BatchSize)
                {
                    RenderBatch(count);
                    count = 0;
                }
            }

            // Рисуем остатки, если они есть
            if (count > 0)
            {
                RenderBatch(count);
            }
        }

        private void RenderBatch(int count)
        {
            _propertyBlock.SetVectorArray("_BaseColor", _colors);
            Graphics.DrawMeshInstanced(
                ParticleMesh, 0, ParticleMaterial,
                _matrices, count, _propertyBlock,
                UnityEngine.Rendering.ShadowCastingMode.Off,
                false, 0, null, UnityEngine.Rendering.LightProbeUsage.Off);
        }
    }
}