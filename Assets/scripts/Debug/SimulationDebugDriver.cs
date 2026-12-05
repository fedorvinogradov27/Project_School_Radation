using UnityEngine;
using RadiationSim.Core;
using System.Collections.Generic;

public class SimulationDebugDriver : MonoBehaviour
{
    [Header("Управление симуляцией")]
    [Range(0f, 5f)] public float SpeedMultiplier = 1f;
    public bool Pause = false;
    [Range(100, 5000)] public int SpawnRate = 1000;

    [Header("Визуализация")]
    public float ParticleSize = 0.1f; 

    private SimulationCore _core;
    private EmitterConfig _primaryEmitter;
    private List<IRadiationInteractable> _allBarriers = new List<IRadiationInteractable>();

    private bool _rodCriticalLogged = false;

    void Awake()
    {
        _core = new SimulationCore(seed: 42);

        _primaryEmitter = new EmitterConfig
        {
            Position = Vector3.zero,
            Mode = EmitterMode.Omnidirectional,
            SpawnRate = SpawnRate,
            InitialSpeed = 8f,
            MinLifetime = 2f,
            MaxLifetime = 4f,
            BaseIntensity = 1f
        };
        _core.SetPrimaryEmitter(_primaryEmitter);

        SetupBarriers();
    }

    private void SetupBarriers()
    {
        var opaqueWall = new OpaqueBarrier
        {
            Position = new Vector3(6, 0, 0),
            Scale = new Vector3(1, 6, 6),
            Rotation = Quaternion.identity
        };
        Register(opaqueWall);

        var concrete = new AttenuationBarrier
        {
            Position = new Vector3(-6, 0, 0),
            Scale = new Vector3(2, 6, 6),
            Rotation = Quaternion.identity,
            Density = 1f 
        };
        Register(concrete);

        var mirror = new ReflectiveMirror
        {
            Position = new Vector3(0, 0, 6),
            Scale = new Vector3(6, 6, 0.5f),
            Rotation = Quaternion.identity
        };
        Register(mirror);

        var gas = new GasModerator
        {
            Position = new Vector3(0, -5, 0),
            Scale = new Vector3(6, 2, 6),
            Rotation = Quaternion.identity,
            SlowdownCoefficient = 3f
        };
        Register(gas);

        var magnet = new Electromagnet
        {
            Position = new Vector3(0, 5, 0),
            Scale = new Vector3(6, 6, 6),
            MagneticStrength = 15f,
            MagneticAxis = Vector3.forward
        };
        Register(magnet);

        var dosimeter = new DosimeterSphere
        {
            Position = new Vector3(3, 3, 3),
            Scale = new Vector3(1.5f, 1.5f, 1.5f),
            MaxDose = 100f
        };
        Register(dosimeter);

        var rod = new SecondaryEmitterRod
        {
            Position = new Vector3(-3, -3, -3),
            Scale = new Vector3(0.5f, 5, 0.5f),
            CriticalDose = 30f 
        };
        rod.Initialize(_core);
        Register(rod);
    }

    private void Register(IRadiationInteractable obj)
    {
        _core.RegisterInteractable(obj);
        _allBarriers.Add(obj);
    }

    void Update()
    {
        _core.SimulationSpeed = SpeedMultiplier;
        _core.IsPaused = Pause;

        if (_primaryEmitter != null) _primaryEmitter.SpawnRate = SpawnRate;

        _core.Step(Time.deltaTime);

        foreach (var barrier in _allBarriers)
        {
            if (barrier is DosimeterSphere dosimeter) dosimeter.UpdateDecay(Time.deltaTime);
            if (barrier is SecondaryEmitterRod rod)
            {
                rod.UpdateDecay(Time.deltaTime);
                if (rod.IsCritical && !_rodCriticalLogged)
                {
                    _rodCriticalLogged = true;
                    Debug.Log("Стержень стал критическим! Он должен начать излучать частицы.");
                }
            }
        }
    }

    void OnDrawGizmos()
    {
        if (_core == null) return;

        var buf = _core.ParticleBuffer;
        Gizmos.color = Color.green;
        for (int i = 0; i < buf.Length; i++)
        {
            if (!buf[i].IsActive) continue;
            Gizmos.DrawSphere(buf[i].Position, ParticleSize);
        }

        foreach (var barrier in _allBarriers)
        {
            if (barrier is Electromagnet)
            {
                Gizmos.color = new Color(1f, 1f, 0f, 0.3f);
                Gizmos.DrawWireSphere(barrier.Position, barrier.Scale.x * 0.5f);
            }
            else if (barrier is DosimeterSphere dosimeter)
            {
                Gizmos.color = Color.Lerp(Color.green, Color.red, dosimeter.NormalizedDose);
                Gizmos.DrawSphere(barrier.Position, barrier.Scale.x * 0.5f);
            }
            else if (barrier is SecondaryEmitterRod rod)
            {
                Gizmos.color = rod.IsCritical ? Color.red : Color.gray;
                DrawOBB(rod.Position, rod.Rotation, rod.Scale);

                if (rod.IsCritical)
                {
                    Gizmos.color = new Color(1f, 0f, 0f, 0.2f);
                    Gizmos.DrawSphere(rod.Position, 1f);
                }
            }
            else
            {
                if (barrier is OpaqueBarrier) Gizmos.color = new Color(0.5f, 0.5f, 0.5f, 0.5f);
                else if (barrier is AttenuationBarrier) Gizmos.color = new Color(0.8f, 0.4f, 0f, 0.5f);
                else if (barrier is ReflectiveMirror) Gizmos.color = new Color(0f, 1f, 1f, 0.5f);
                else if (barrier is GasModerator) Gizmos.color = new Color(0.5f, 0f, 0.5f, 0.5f);

                DrawOBB(barrier.Position, barrier.Rotation, barrier.Scale);
            }
        }
    }

    private void DrawOBB(Vector3 position, Quaternion rotation, Vector3 scale)
    {
        Matrix4x4 oldMatrix = Gizmos.matrix;
        Gizmos.matrix = Matrix4x4.TRS(position, rotation, scale);
        Gizmos.DrawWireCube(Vector3.zero, Vector3.one);
        Gizmos.matrix = oldMatrix;
    }
}