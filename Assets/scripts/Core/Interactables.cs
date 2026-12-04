using UnityEngine;
using UnityEngine.UIElements;

namespace RadiationSim.Core
{
    // 1. Глухая преграда (Опаковая, кирпич)
    public class OpaqueBarrier : RadiationInteractableBase
    {
        public override bool CheckCollision(Vector3 startPos, Vector3 endPos, out Vector3 hitPoint, out Vector3 collisionNormal, out float penetrationDepth)
        {
            bool hit = MathCollision.IntersectOBB(startPos, endPos, Position, Scale * 0.5f, Rotation, out hitPoint, out collisionNormal);
            penetrationDepth = 0f;
            return hit;
        }

        public override bool ApplyEffect(ref RadiationParticle particle, Vector3 hitPoint, Vector3 collisionNormal, float penetrationDepth, float dt)
        {
            return true; // Поглощает частицу
        }
    }

    // 2. Преграда с затуханием (Бетон / Вода)
    public class AttenuationBarrier : RadiationInteractableBase
    {
        public float Density { get; set; } = 1f;
        public float MinIntensity { get; set; } = 0.05f;

        public override bool CheckCollision(Vector3 startPos, Vector3 endPos, out Vector3 hitPoint, out Vector3 collisionNormal, out float penetrationDepth)
        {
            bool hit = MathCollision.IntersectOBB(startPos, endPos, Position, Scale * 0.5f, Rotation, out hitPoint, out collisionNormal);
            penetrationDepth = 0f;
            return hit;
        }

        public override bool ApplyEffect(ref RadiationParticle particle, Vector3 hitPoint, Vector3 collisionNormal, float penetrationDepth, float dt)
        {
            float distanceStep = particle.Velocity.magnitude * dt;

            // ВАЖНО: Меняем InitialIntensity, а не Intensity! 
            // Ядро каждый кадр считает Intensity = InitialIntensity / (1 + r?)
            particle.InitialIntensity *= Mathf.Exp(-Density * distanceStep);

            // Если базовая интенсивность упала ниже порога — поглощаем
            return particle.InitialIntensity < MinIntensity;
        }
    }

    // 3. Зеркало (Отражение)
    public class ReflectiveMirror : RadiationInteractableBase
    {
        public override bool CheckCollision(Vector3 startPos, Vector3 endPos, out Vector3 hitPoint, out Vector3 collisionNormal, out float penetrationDepth)
        {
            bool hit = MathCollision.IntersectOBB(startPos, endPos, Position, Scale * 0.5f, Rotation, out hitPoint, out collisionNormal);
            penetrationDepth = 0f;
            return hit;
        }

        public override bool ApplyEffect(ref RadiationParticle particle, Vector3 hitPoint, Vector3 collisionNormal, float penetrationDepth, float dt)
        {
            particle.Velocity = Vector3.Reflect(particle.Velocity, collisionNormal);
            // Сдвигаем чуть вперед по нормали, чтобы не застрять в грани
            particle.Position = hitPoint + collisionNormal * 0.01f;
            return false;
        }
    }

    // 4. Замедлитель (Газ / Графит)
    public class GasModerator : RadiationInteractableBase
    {
        public float SlowdownCoefficient { get; set; } = 2f;

        public override bool CheckCollision(Vector3 startPos, Vector3 endPos, out Vector3 hitPoint, out Vector3 collisionNormal, out float penetrationDepth)
        {
            bool hit = MathCollision.IntersectOBB(startPos, endPos, Position, Scale * 0.5f, Rotation, out hitPoint, out collisionNormal);
            penetrationDepth = 0f;
            return hit;
        }

        public override bool ApplyEffect(ref RadiationParticle particle, Vector3 hitPoint, Vector3 collisionNormal, float penetrationDepth, float dt)
        {
            // Плавное торможение внутри объема
            particle.Velocity *= Mathf.Exp(-SlowdownCoefficient * dt);
            return false;
        }
    }

    // 5. Электромагнит (Сфера влияния)
    public class Electromagnet : RadiationInteractableBase
    {
        public float MagneticStrength { get; set; } = 10f;
        public Vector3 MagneticAxis { get; set; } = Vector3.up;

        public override bool CheckCollision(Vector3 startPos, Vector3 endPos, out Vector3 hitPoint, out Vector3 collisionNormal, out float penetrationDepth)
        {
            // Радиус влияния магнита = половина Scale.x
            float radius = Scale.x * 0.5f;
            bool hit = MathCollision.IntersectSphere(startPos, endPos, Position, radius, out hitPoint, out collisionNormal);
            penetrationDepth = 0f;
            return hit;
        }

        public override bool ApplyEffect(ref RadiationParticle particle, Vector3 hitPoint, Vector3 collisionNormal, float penetrationDepth, float dt)
        {
            float radius = Scale.x * 0.5f;
            float dist = Vector3.Distance(particle.Position, Position);

            // Затухание поля от расстояния (1 в центре, 0 на краю)
            float falloff = Mathf.Clamp01(1f - (dist / radius));

            // Сила Лоренца: F = q * (v x B)
            Vector3 B = MagneticAxis.normalized;
            Vector3 force = Vector3.Cross(particle.Velocity, B) * particle.Charge * MagneticStrength * falloff;

            particle.Velocity += force * dt;
            return false;
        }
    }

    // 6. Сфера-дозиметр
    public class DosimeterSphere : RadiationInteractableBase
    {
        public float MaxDose { get; set; } = 100f;
        public float AccumulatedDose { get; private set; } = 0f;

        public bool HasDecay { get; set; } = false;
        public float DecaySpeed { get; set; } = 1f; // Единиц дозы в секунду

        // Нормализованная доза для цвета 0..1
        public float NormalizedDose => Mathf.Clamp01(AccumulatedDose / MaxDose);

        public override bool CheckCollision(Vector3 startPos, Vector3 endPos, out Vector3 hitPoint, out Vector3 collisionNormal, out float penetrationDepth)
        {
            float radius = Scale.x * 0.5f;
            bool hit = MathCollision.IntersectSphere(startPos, endPos, Position, radius, out hitPoint, out collisionNormal);
            penetrationDepth = 0f;
            return hit;
        }

        public override bool ApplyEffect(ref RadiationParticle particle, Vector3 hitPoint, Vector3 collisionNormal, float penetrationDepth, float dt)
        {
            // Домножаем на dt, так как частица находится внутри сферы несколько кадров подряд
            AccumulatedDose += particle.Intensity * 50f * dt;
            AccumulatedDose = Mathf.Min(AccumulatedDose, MaxDose);
            return false; // Пропускаем частицу дальше
        }


        public void UpdateDecay(float dt)
        {
            if (HasDecay && AccumulatedDose > 0f)
                AccumulatedDose = Mathf.Max(0f, AccumulatedDose - DecaySpeed * dt);
        }
    }

    // 7. Графитовый стержень (Вторичный излучатель)
    public class SecondaryEmitterRod : RadiationInteractableBase
    {
        public float CriticalDose { get; set; } = 50f;
        public float AccumulatedDose { get; private set; } = 0f;
        public bool IsCritical { get; private set; } = false;

        public bool HasDecay { get; set; } = false;
        public float DecaySpeed { get; set; } = 1f;

        private SimulationCore _core;
        private EmitterConfig _secondaryEmitter; // <-- сохраняем ссылку на излучатель

        public void Initialize(SimulationCore core) => _core = core;

        public override bool CheckCollision(Vector3 startPos, Vector3 endPos, out Vector3 hitPoint, out Vector3 collisionNormal, out float penetrationDepth)
        {
            bool hit = MathCollision.IntersectOBB(startPos, endPos, Position, Scale * 0.5f, Rotation, out hitPoint, out collisionNormal);
            penetrationDepth = 0f;
            return hit;
        }

        public override bool ApplyEffect(ref RadiationParticle particle, Vector3 hitPoint, Vector3 collisionNormal, float penetrationDepth, float dt)
        {
            // Если частица родилась внутри этого стержня, не поглощаем её
            if (Vector3.Distance(particle.SourcePosition, Position) < 0.1f)
            {
                return false;
            }

            if (!IsCritical)
            {
                AccumulatedDose += particle.Intensity * 10f;
                if (AccumulatedDose >= CriticalDose)
                {
                    IsCritical = true;
                    if (_core != null)
                    {
                        _secondaryEmitter = new EmitterConfig
                        {
                            Position = Position,
                            Mode = EmitterMode.Omnidirectional,
                            SpawnRate = 500f,
                            InitialSpeed = 5f,
                            MinLifetime = 1f,
                            MaxLifetime = 3f,
                            BaseIntensity = 0.8f
                        };
                        _core.AddSecondaryEmitter(_secondaryEmitter);
                        Debug.Log("Стержень создал излучатель!");
                    }
                }
            }
            return true;
        }

        public void UpdateDecay(float dt)
        {
            // Двигаем точку спавна вслед за стержнем
            if (_secondaryEmitter != null)
            {
                _secondaryEmitter.Position = Position;
                _secondaryEmitter.SpawnRate = IsEnabled ? 500f : 0f;
            }

            if (HasDecay && !IsCritical && AccumulatedDose > 0f)
                AccumulatedDose = Mathf.Max(0f, AccumulatedDose - DecaySpeed * dt);
        }
    }
}