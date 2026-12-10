using Mogul.Simulation.Economy.ResortValue;
using Unity.Mathematics;

namespace Mogul.Simulation.Grooming
{
    /// <summary>
    /// A slope the night run may groom (design §4): its groomed colour, mogul level, last groomed day, area and the
    /// centres of its start and end zones (map X/Z) where grooming starts and ends.
    /// </summary>
    public readonly struct GroomingCandidate
    {
        public GroomingCandidate(int slopeId, PisteColour colour, int mogulLevel, long lastGroomedDay, double areaHectares, float2 start, float2 end)
        {
            SlopeId = slopeId;
            Colour = colour;
            MogulLevel = mogulLevel;
            LastGroomedDay = lastGroomedDay;
            AreaHectares = areaHectares;
            Start = start;
            End = end;
        }

        public int SlopeId { get; }

        /// <summary>The colour from the steepest stretch (which groomers may groom it), not the current colour.</summary>
        public PisteColour Colour { get; }

        public int MogulLevel { get; }

        public long LastGroomedDay { get; }

        /// <summary>Length × width in hectares.</summary>
        public double AreaHectares { get; }

        public float2 Start { get; }

        public float2 End { get; }

        /// <summary>The run's order: oldest last groomed first, then higher mogul level, then lower slope id.</summary>
        public static int Compare(GroomingCandidate a, GroomingCandidate b)
        {
            var c = a.LastGroomedDay.CompareTo(b.LastGroomedDay);
            if (c != 0)
            {
                return c;
            }

            c = b.MogulLevel.CompareTo(a.MogulLevel);
            return c != 0 ? c : a.SlopeId.CompareTo(b.SlopeId);
        }
    }
}
