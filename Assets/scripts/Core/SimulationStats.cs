namespace RadiationSim.Core
{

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