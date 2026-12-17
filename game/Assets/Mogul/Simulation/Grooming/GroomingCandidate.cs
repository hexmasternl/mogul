using Mogul.Simulation.Economy.ResortValue;
using Unity.Mathematics;

namespace Mogul.Simulation.Grooming
{
    /// <summary>
    /// A slope the night run may groom (design §4): its groomed colour, mogul level, last groomed day and moment, area
    /// and the centres of its start and end zones (map X/Z) where grooming starts and ends.
    /// </summary>
    public readonly struct GroomingCandidate
    {
        /// <param name="lastGroomedSeconds">
        /// The game time its last grooming ended, or its build moment when never groomed (game-play-grooming-order
        /// design D1); null when neither is known, which counts from 00:00 on <paramref name="lastGroomedDay"/>.
        /// </param>
        public GroomingCandidate(int slopeId, PisteColour colour, int mogulLevel, long lastGroomedDay, double areaHectares, float2 start, float2 end,
            long? lastGroomedSeconds = null)
        {
            SlopeId = slopeId;
            Colour = colour;
            MogulLevel = mogulLevel;
            LastGroomedDay = lastGroomedDay;
            AreaHectares = areaHectares;
            Start = start;
            End = end;
            LastGroomedSeconds = lastGroomedSeconds ?? GroomingRules.AtLocal(lastGroomedDay, 0);
        }

        public int SlopeId { get; }

        /// <summary>The colour from the steepest stretch (which groomers may groom it), not the current colour.</summary>
        public PisteColour Colour { get; }

        public int MogulLevel { get; }

        public long LastGroomedDay { get; }

        /// <summary>
        /// The last groomed moment in game seconds: when its last grooming ended, else when it was built, else 00:00 on
        /// <see cref="LastGroomedDay"/> (older saves).
        /// </summary>
        public long LastGroomedSeconds { get; }

        /// <summary>Length × width in hectares.</summary>
        public double AreaHectares { get; }

        public float2 Start { get; }

        public float2 End { get; }

        /// <summary>
        /// The run's order (game-play-grooming-order design D1): groomed longest ago first by the last groomed moment,
        /// then lower slope id. The mogul level follows from the same date, so it breaks no tie.
        /// </summary>
        public static int Compare(GroomingCandidate a, GroomingCandidate b)
        {
            var c = a.LastGroomedSeconds.CompareTo(b.LastGroomedSeconds);
            return c != 0 ? c : a.SlopeId.CompareTo(b.SlopeId);
        }
    }
}
