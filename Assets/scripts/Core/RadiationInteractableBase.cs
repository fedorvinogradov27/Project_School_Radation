using UnityEngine;

namespace RadiationSim.Core
{
    public abstract class RadiationInteractableBase : IRadiationInteractable
    {
        private static int _nextId = 1;

        public int Id { get; set; } = System.Threading.Interlocked.Increment(ref _nextId);
        public Vector3 Position { get; set; }
        public Quaternion Rotation { get; set; } = Quaternion.identity;
        public Vector3 Scale { get; set; } = Vector3.one;
        public bool IsEnabled { get; set; } = true;

        public abstract bool CheckCollision(Vector3 startPos, Vector3 endPos, out Vector3 hitPoint, out Vector3 collisionNormal, out float penetrationDepth);
        public abstract bool ApplyEffect(ref RadiationParticle particle, Vector3 hitPoint, Vector3 collisionNormal, float penetrationDepth, float dt);
    }
}