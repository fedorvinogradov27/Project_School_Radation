using UnityEngine;

namespace RadiationSim.Core
{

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

        public Vector3 SourcePosition;
    }
}