using Unity.Mathematics;

namespace Mogul.Simulation.Grooming
{
    /// <summary>
    /// Slopes skipped tonight for the first time for one reason (grooming-run-report "First-failure notification",
    /// game-ui-grooming-run-report design D3): the first of them in the run's candidate order, how many others, the reason
    /// and where to show the first slope.
    /// </summary>
    public readonly struct FirstGroomingFailure
    {
        public FirstGroomingFailure(int firstSlopeId, int otherCount, GroomingNightResult reason, float2 location, bool winchInvented)
        {
            FirstSlopeId = firstSlopeId;
            OtherCount = otherCount;
            Reason = reason;
            Location = location;
            WinchInvented = winchInvented;
        }

        public int FirstSlopeId { get; }

        public int OtherCount { get; }

        /// <summary>NeedsWinch, NoDriver or NoTimeLeft.</summary>
        public GroomingNightResult Reason { get; }

        /// <summary>The middle of the first slope (map X/Z), for Show me.</summary>
        public float2 Location { get; }

        /// <summary>Whether the winch groomer research is invented (no Open Research once it is).</summary>
        public bool WinchInvented { get; }
    }
}
