using UnityEngine;

namespace RadiationSim.Core
{
    public enum EmitterMode
    {
        Omnidirectional,
        Cone,
        Beam
    }

    /// <summary>
    ///  онфигураци€ излучател€. Ёто данные Ч SimulationCore не хранит их у себ€ копией,
    /// а работает с переданным экземпл€ром.
    /// </summary>
    public class EmitterConfig
    {
        public Vector3 Position;
        public Vector3 Direction = Vector3.forward;
        public EmitterMode Mode = EmitterMode.Omnidirectional;
        public float ConeAngleDegrees = 45f;
        public float SpawnRate = 100f; // частиц в секунду
        public float InitialSpeed = 10f;
        public float MinLifetime = 1f;
        public float MaxLifetime = 8f;
        public float BaseIntensity = 1f;

        /// <summary>ƒробный аккумул€тор спавна. ”правл€етс€ только SimulationCore.</summary>
        internal float SpawnAccumulator;
    }
}