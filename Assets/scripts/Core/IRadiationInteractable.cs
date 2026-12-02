using UnityEngine;

namespace RadiationSim.Core
{
    public interface IRadiationInteractable
    {
        int Id { get; }
        Vector3 Position { get; set; } // Добавили set
        Quaternion Rotation { get; set; } // Добавили set
        Vector3 Scale { get; set; } // Добавили set
        bool IsEnabled { get; set; } // Добавили set

        // Проверка пересечения отрезка (startPos -> endPos) с преградой
        bool CheckCollision(Vector3 startPos, Vector3 endPos, out Vector3 hitPoint, out Vector3 collisionNormal, out float penetrationDepth);

        // Применение эффекта. Возвращает true, если частица поглощена (деактивирована)
        bool ApplyEffect(ref RadiationParticle particle, Vector3 hitPoint, Vector3 collisionNormal, float penetrationDepth, float dt);
    }
}