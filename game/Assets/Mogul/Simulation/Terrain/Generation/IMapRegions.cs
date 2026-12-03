namespace Mogul.Simulation.Terrain.Generation
{
    /// <summary>Classifies map positions into valley, apron and mountain; lets solvers run on synthetic regions in tests.</summary>
    public interface IMapRegions
    {
        MapRegion Classify(float x, float z);
    }
}
