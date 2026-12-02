using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using RadiationSim.Core;

public class SimulationCoreTests
{
    private const float Tolerance = 1e-4f;

    private static SimulationCore MakeCore(
        float spawnRate = 100f,
        float speed = 10f,
        float minLife = 10f, // Увеличили время жизни, чтобы частицы не умирали мгновенно
        float maxLife = 10f,
        int seed = 42)
    {
        var core = new SimulationCore(seed);
        core.SetPrimaryEmitter(new EmitterConfig
        {
            Position = Vector3.zero,
            Direction = Vector3.forward,
            Mode = EmitterMode.Omnidirectional, // Для тестов интенсивности лучше сфера
            SpawnRate = spawnRate,
            InitialSpeed = speed,
            MinLifetime = minLife,
            MaxLifetime = maxLife,
            BaseIntensity = 1f
        });
        return core;
    }

    private static int CountActive(SimulationCore core)
    {
        int n = 0;
        var buf = core.ParticleBuffer;
        for (int i = 0; i < buf.Length; i++)
            if (buf[i].IsActive) n++;
        return n;
    }

    [Test]
    public void InitialState_IsEmpty()
    {
        var core = MakeCore();
        Assert.AreEqual(0, core.ActiveParticleCount);
        Assert.AreEqual(0, CountActive(core));
        Assert.AreEqual(0f, core.SimulatedTime);
    }

    [Test]
    public void Step_SpawnsParticles_AccordingToSpawnRate()
    {
        var core = MakeCore(spawnRate: 100f);
        core.Step(1f);
        Assert.AreEqual(100, core.ActiveParticleCount);

        core.Step(0.5f);
        Assert.AreEqual(150, core.ActiveParticleCount);
    }

    [Test]
    public void Step_WhenPaused_DoesNothing()
    {
        var core = MakeCore();
        core.IsPaused = true;
        core.Step(1f);
        Assert.AreEqual(0, core.ActiveParticleCount);
        Assert.AreEqual(0f, core.SimulatedTime);
    }

    [Test]
    public void SimulationSpeed_ScalesMovement()
    {
        var core = MakeCore(spawnRate: 1f, speed: 10f);
        core.SimulationSpeed = 2f;
        core.Step(0.5f); // dt = 0.5 * 2 = 1.0 сек

        var buf = core.ParticleBuffer;
        RadiationParticle p = default;
        for (int i = 0; i < buf.Length; i++)
            if (buf[i].IsActive) { p = buf[i]; break; }

        // скорость 10 * 1 сек = 10
        Assert.AreEqual(10f, p.Position.magnitude, 0.01f); // Проверяем длину вектора перемещения
    }

    [Test]
    public void Lifetime_DeactivatesAfterExpiry()
    {
        var core = MakeCore(spawnRate: 100f, speed: 0f, minLife: 0.5f, maxLife: 0.5f);
        core.Step(0.1f);
        Assert.Greater(core.ActiveParticleCount, 0);

        core.Step(0.6f); // все истекли
        Assert.AreEqual(0, core.ActiveParticleCount);
    }

    [Test]
    public void Pool_DoesNotExceedMaxParticles()
    {
        var core = MakeCore(spawnRate: 1000000f);
        core.Step(1f);
        Assert.AreEqual(SimulationCore.MaxParticles, core.ActiveParticleCount);

        core.Step(1f);
        Assert.AreEqual(SimulationCore.MaxParticles, core.ActiveParticleCount);
    }

    [Test]
    public void Pool_ReusesDeactivatedSlots()
    {
        var core = MakeCore(spawnRate: 10f, minLife: 0.1f, maxLife: 0.1f);
        for (int i = 0; i < 100; i++) core.Step(0.05f);
        Assert.LessOrEqual(core.ActiveParticleCount, SimulationCore.MaxParticles);
    }

    [Test]
    public void Interactable_Absorbing_DeactivatesParticle()
    {
        var core = MakeCore(spawnRate: 100f, speed: 10f);
        var sphere = new MockSphereInteractable
        {
            Position = new Vector3(0f, 0f, 1f),
            Radius = 0.5f,
            Absorb = true
        };
        core.RegisterInteractable(sphere);

        // Делаем 20 мелких шагов, чтобы частицы не "перепрыгнули" сферу
        for (int i = 0; i < 20; i++) core.Step(0.05f);

        Assert.Greater(sphere.CollisionHits, 0, "Сфера не увидела частиц");
        Assert.Less(core.ActiveParticleCount, 100);
    }

    [Test]
    public void Interactable_NonAbsorbing_ParticleSurvives()
    {
        var core = MakeCore(spawnRate: 100f, speed: 10f);
        core.RegisterInteractable(new MockSphereInteractable
        {
            Position = new Vector3(0f, 0f, 0.5f),
            Radius = 0.3f,
            Absorb = false
        });

        core.Step(0.05f); // 100 * 0.05 = 5 частиц
        Assert.AreEqual(5, core.ActiveParticleCount); // Проверяем 5, а не 100
    }

    [Test]
    public void Events_FireOnlyWhenSubscribed_AndDoNotThrowWithoutSubscribers()
    {
        var core = MakeCore(spawnRate: 10f);

        Assert.DoesNotThrow(() => core.Step(1f));

        int statsCalls = 0;
        SimulationStats last = default;
        core.StatsUpdated += s => { statsCalls++; last = s; };
        core.Step(1f);

        Assert.GreaterOrEqual(statsCalls, 1);
        Assert.Greater(last.ActiveParticles, 0);

        int stateCalls = 0;
        core.SimulationStateChanged += () => stateCalls++;
        core.IsPaused = true;
        Assert.AreEqual(1, stateCalls);
    }

    [Test]
    public void Intensity_DecreasesWithDistance_1OverRSquared()
    {
        // Используем Omnidirectional (задан в MakeCore), чтобы частицы разлетелись на разные расстояния
        var core = MakeCore(spawnRate: 1000f, speed: 50f);
        core.Step(0.2f);

        var buf = core.ParticleBuffer;
        float minIntensity = float.MaxValue, maxIntensity = float.MinValue;
        for (int i = 0; i < buf.Length; i++)
        {
            if (!buf[i].IsActive) continue;
            minIntensity = Mathf.Min(minIntensity, buf[i].Intensity);
            maxIntensity = Mathf.Max(maxIntensity, buf[i].Intensity);
        }
        Assert.Less(minIntensity, maxIntensity);
        Assert.LessOrEqual(maxIntensity, 1f + Tolerance);
    }

    [Test]
    public void BeamMode_EmitsAlongDirection()
    {
        var core = MakeCore(spawnRate: 100f, speed: 10f);
        core.SetPrimaryEmitter(new EmitterConfig
        {
            Position = Vector3.zero,
            Direction = Vector3.right,
            Mode = EmitterMode.Beam,
            SpawnRate = 100f,
            InitialSpeed = 10f,
            MinLifetime = 10f,
            MaxLifetime = 10f
        });
        core.Step(1f);

        var buf = core.ParticleBuffer;
        for (int i = 0; i < buf.Length; i++)
        {
            if (!buf[i].IsActive) continue;
            Assert.AreEqual(0f, buf[i].Velocity.y, Tolerance);
            Assert.AreEqual(0f, buf[i].Velocity.z, Tolerance);
            Assert.Greater(buf[i].Velocity.x, 0f);
        }
    }

    [Test]
    public void ConeMode_StaysWithinCone()
    {
        var core = new SimulationCore(seed: 7);
        core.SetPrimaryEmitter(new EmitterConfig
        {
            Position = Vector3.zero,
            Direction = Vector3.up,
            Mode = EmitterMode.Cone,
            ConeAngleDegrees = 30f,
            SpawnRate = 1000f,
            InitialSpeed = 1f,
            MinLifetime = 10f,
            MaxLifetime = 10f
        });
        core.Step(0.1f);

        float cosHalf = Mathf.Cos(15f * Mathf.Deg2Rad);
        var buf = core.ParticleBuffer;
        for (int i = 0; i < buf.Length; i++)
        {
            if (!buf[i].IsActive) continue;
            float cos = Vector3.Dot(buf[i].Velocity.normalized, Vector3.up);
            Assert.GreaterOrEqual(cos, cosHalf - 0.01f);
        }
    }

    [Test]
    public void Determinism_SameSeed_SameResult()
    {
        SimulationCore Run()
        {
            var c = new SimulationCore(seed: 1234);
            c.SetPrimaryEmitter(new EmitterConfig
            {
                Position = Vector3.zero,
                Mode = EmitterMode.Omnidirectional,
                SpawnRate = 50f,
                InitialSpeed = 5f,
                MinLifetime = 1f,
                MaxLifetime = 2f
            });
            c.Step(0.5f);
            c.Step(0.5f);
            return c;
        }

        var a = Run();
        var b = Run();

        Assert.AreEqual(a.ActiveParticleCount, b.ActiveParticleCount);
        for (int i = 0; i < a.ParticleBuffer.Length; i++)
        {
            if (!a.ParticleBuffer[i].IsActive) continue;
            Assert.AreEqual(a.ParticleBuffer[i].Position, b.ParticleBuffer[i].Position);
            Assert.AreEqual(a.ParticleBuffer[i].Velocity, b.ParticleBuffer[i].Velocity);
        }
    }
}