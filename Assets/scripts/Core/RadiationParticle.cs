using UnityEngine;

namespace RadiationSim.Core
{
    /// <summary>
    /// Частица радиации. Struct — чтобы жить в пуле без аллокаций.
    /// Расширение SourcePosition добавлено для корректного расчёта закона обратных квадратов,
    /// когда Velocity изменяется при взаимодействии с преградами.
    /// </summary>
    public struct RadiationParticle
    {
        public Vector3 Position;
        public Vector3 Velocity;
        public float Lifetime;
        public float MaxLifetime;
        public float Intensity;
        public float InitialIntensity;
        public float Charge;
        public bool IsActive;

        /// <summary>Позиция источника в момент спавна — база для расчёта 1/r?.</summary>
        public Vector3 SourcePosition;
    }
}