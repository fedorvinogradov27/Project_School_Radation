using UnityEngine;
using RadiationSim.Core;

public class MockSphereInteractable : IRadiationInteractable
{
    public int Id { get; set; }
    public Vector3 Position { get; set; }
    public Quaternion Rotation { get; set; } = Quaternion.identity;
    public Vector3 Scale { get; set; } = Vector3.one;
    public bool IsEnabled { get; set; } = true;

    public float Radius = 1f;
    public bool Absorb = true;
    public int CollisionHits;

    // Обновленный метод под новый интерфейс
    public bool CheckCollision(Vector3 start, Vector3 end, out Vector3 hitPoint, out Vector3 normal, out float depth)
    {
        bool hit = MathCollision.IntersectSphere(start, end, Position, Radius, out hitPoint, out normal);
        depth = 0f;
        if (hit) CollisionHits++;
        return hit;
    }

    public bool ApplyEffect(ref RadiationParticle p, Vector3 hitPoint, Vector3 normal, float depth, float dt)
    {
        return Absorb;
    }
}