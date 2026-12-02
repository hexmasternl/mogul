namespace Mogul.Simulation
{
    /// <summary>
    /// Marker for the simulation assembly. The simulation is plain C#: it never derives from
    /// <c>UnityEngine.Object</c> and never touches scenes, rendering or UI.
    /// Replaced by real simulation types as features land.
    /// </summary>
    public static class SimulationAssembly
    {
        public const string Name = "Mogul.Simulation";
    }
}
