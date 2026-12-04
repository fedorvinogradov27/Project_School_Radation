using UnityEngine;
using RadiationSim.Core;

namespace RadiationSim.Visuals
{
    public enum BarrierType
    {
        [InspectorName("Глухая стена (Opaque)")] Opaque,
        [InspectorName("Бетон (Attenuation)")] Attenuation,
        [InspectorName("Зеркало (Reflective)")] ReflectiveMirror,
        [InspectorName("Замедлитель (Gas)")] GasModerator,
        [InspectorName("Электромагнит")] Electromagnet,
        [InspectorName("Дозиметр")] DosimeterSphere,
        [InspectorName("Графитовый стержень")] SecondaryEmitterRod
    }

    [DisallowMultipleComponent]
    public class RadiationBarrierView : InteractableView
    {
        public BarrierType GetBarrierType() => _type;
        public void SetBarrierType(BarrierType type) { _type = type; _lastType = type; }

        [Header("Тип преграды")]
        [SerializeField] private BarrierType _type = BarrierType.Opaque;

        [Header("Параметры: Бетон (Attenuation)")]
        [Range(0.1f, 10f)] public float Density = 1.5f;
        public float MinIntensity = 0.05f;

        [Header("Параметры: Замедлитель (Gas)")]
        [Range(0.1f, 10f)] public float SlowdownCoefficient = 2f;

        [Header("Параметры: Электромагнит")]
        public float MagneticRadius = 3f;
        public float MagneticStrength = 15f;
        public Vector3 MagneticAxis = Vector3.up;

        [Header("Параметры: Дозиметр")]
        public float DosimeterMaxDose = 100f;
        public bool DosimeterHasDecay = true;
        public float DosimeterDecaySpeed = 1f;

        [Header("Параметры: Графитовый стержень")]
        public float RodCriticalDose = 50f;
        public bool RodHasDecay = false;
        public float RodDecaySpeed = 1f;

        // ---- Внутреннее состояние ----
        private BarrierType _lastType;
        private Renderer _renderer;
        private MaterialPropertyBlock _mpb;
        private bool _rodWarned = false;

        [SerializeField] private Renderer _colorTargetRenderer;

        protected override void Start()
        {
            _renderer = _colorTargetRenderer != null
                ? _colorTargetRenderer
                : GetComponentInChildren<Renderer>(); _mpb = new MaterialPropertyBlock();
            _lastType = _type;

            base.Start(); // находит Runner и регистрирует объект в ядре
        }

        protected override IRadiationInteractable CreateCoreObject()
        {
            Vector3 pos = transform.position;
            Quaternion rot = transform.rotation;
            Vector3 scl = transform.localScale;

            switch (_type)
            {
                case BarrierType.Opaque:
                    return new OpaqueBarrier { Position = pos, Rotation = rot, Scale = scl };

                case BarrierType.Attenuation:
                    return new AttenuationBarrier
                    {
                        Position = pos,
                        Rotation = rot,
                        Scale = scl,
                        Density = Density,
                        MinIntensity = MinIntensity
                    };

                case BarrierType.ReflectiveMirror:
                    return new ReflectiveMirror { Position = pos, Rotation = rot, Scale = scl };

                case BarrierType.GasModerator:
                    return new GasModerator
                    {
                        Position = pos,
                        Rotation = rot,
                        Scale = scl,
                        SlowdownCoefficient = SlowdownCoefficient
                    };

                case BarrierType.Electromagnet:
                    return new Electromagnet
                    {
                        Position = pos,
                        Rotation = rot,
                        Scale = scl,
                        MagneticStrength = MagneticStrength,
                        MagneticAxis = MagneticAxis
                    };

                case BarrierType.DosimeterSphere:
                    return new DosimeterSphere
                    {
                        Position = pos,
                        Rotation = rot,
                        Scale = scl,
                        MaxDose = DosimeterMaxDose,
                        HasDecay = DosimeterHasDecay,
                        DecaySpeed = DosimeterDecaySpeed
                    };

                case BarrierType.SecondaryEmitterRod:
                    var rod = new SecondaryEmitterRod
                    {
                        Position = pos,
                        Rotation = rot,
                        Scale = scl,
                        CriticalDose = RodCriticalDose,
                        HasDecay = RodHasDecay,
                        DecaySpeed = RodDecaySpeed
                    };
                    if (Runner != null && Runner.Core != null)
                        rod.Initialize(Runner.Core);
                    return rod;

                default:
                    return new OpaqueBarrier { Position = pos, Rotation = rot, Scale = scl };
            }
        }

        protected override void Update()
        {
            // Переключение типа прямо во время Play
            if (_type != _lastType)
            {
                RebuildCoreObject();
                _lastType = _type;
            }

            base.Update(); // синхронизация Position, Rotation, Scale, IsEnabled

            if (CoreObject == null) return;

            switch (CoreObject)
            {
                case AttenuationBarrier ab:
                    ab.Density = Density;
                    ab.MinIntensity = MinIntensity;
                    break;

                case GasModerator gm:
                    gm.SlowdownCoefficient = SlowdownCoefficient;
                    break;

                case Electromagnet em:
                    em.Scale = Vector3.one * (MagneticRadius * 2f);
                    em.MagneticStrength = MagneticStrength;
                    em.MagneticAxis = MagneticAxis;
                    break;

                case DosimeterSphere ds:
                    ds.UpdateDecay(Time.deltaTime);
                    UpdateColor(Color.Lerp(Color.green, Color.red, ds.NormalizedDose));
                    break;

                case SecondaryEmitterRod rod:
                    rod.UpdateDecay(Time.deltaTime);
                    UpdateColor(rod.IsCritical ? Color.red : Color.gray);

                    if (rod.IsCritical && !_rodWarned)
                    {
                        _rodWarned = true;
                        Debug.Log($"[{name}] Стержень критический! Начался выброс радиации.", this);
                    }
                    break;
            }
        }

        private void RebuildCoreObject()
        {
            if (Runner != null && CoreObject != null)
                Runner.UnregisterInteractable(CoreObject);

            CoreObject = CreateCoreObject();

            if (Runner != null && CoreObject != null)
                Runner.RegisterInteractable(CoreObject);

            _rodWarned = false;
        }

        private void UpdateColor(Color c)
        {
            if (_renderer == null || _mpb == null) return;
            _renderer.GetPropertyBlock(_mpb);
            _mpb.SetColor("_BaseColor", c);  // URP
            // _mpb.SetColor("_Color", c);    // Built-in
            _renderer.SetPropertyBlock(_mpb);
        }

        private void OnDrawGizmosSelected()
        {
            if (_type == BarrierType.Electromagnet)
            {
                Gizmos.color = Color.yellow;
                Vector3 center = CoreObject != null ? CoreObject.Position : transform.position;
                Gizmos.DrawWireSphere(center, MagneticRadius);
            }
        }
    }
}