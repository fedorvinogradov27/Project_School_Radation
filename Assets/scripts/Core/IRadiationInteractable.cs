using UnityEngine;

namespace RadiationSim.Core
{
    public interface IRadiationInteractable
    {
        int Id { get; }
        Vector3 Position { get; set; } 
        Quaternion Rotation { get; set; } 
        Vector3 Scale { get; set; } 
        bool IsEnabled { get; set; } 

        bool CheckCollision(Vector3 startPos, Vector3 endPos, out Vector3 hitPoint, out Vector3 collisionNormal, out float penetrationDepth);

        bool ApplyEffect(ref RadiationParticle particle, Vector3 hitPoint, Vector3 collisionNormal, float penetrationDepth, float dt);
    }
}