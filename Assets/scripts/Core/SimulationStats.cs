namespace RadiationSim.Core
{
    /// <summary>
    /// —нимок статистики, передаваемый через событие. Readonly struct Ч ноль аллокаций.
    /// </summary>
    public readonly struct SimulationStats
    {
        public readonly int ActiveParticles;
        public readonly int InteractableCount;
        public readonly int EmitterCount;
        public readonly float SimulatedTime;
        public readonly float SimulationSpeed;

        public SimulationStats(
            int activeParticles,
            int interactableCount,
            int emitterCount,
            float simulatedTime,
            float simulationSpeed)
        {
            ActiveParticles = activeParticles;
            InteractableCount = interactableCount;
            EmitterCount = emitterCount;
            SimulatedTime = simulatedTime;
            SimulationSpeed = simulationSpeed;
        }
    }
}