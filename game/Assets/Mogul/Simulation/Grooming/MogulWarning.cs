using Unity.Mathematics;

namespace Mogul.Simulation.Grooming
{
    /// <summary>Why a slope turned into moguls (design §5); a later change may add reasons (no drivers).</summary>
    public enum MogulReason
    {
        /// <summary>The groomers had no time for it in 5 nights.</summary>
        Missed,

        /// <summary>There is no maintenance garage, so no groomer.</summary>
        NoGarage,

        /// <summary>A black slope and no winch groomer in the fleet.</summary>
        WinchNeeded,
    }

    /// <summary>
    /// The morning mogul warning (slope-grooming "Mogul warning"): the first slope with grooming on that reached mogul
    /// level 1 this morning, how many others did, the first slope's reason and where to show it.
    /// </summary>
    public readonly struct MogulWarning
    {
        public MogulWarning(int firstSlopeId, int otherCount, MogulReason reason, float2 location, bool winchInvented)
        {
            FirstSlopeId = firstSlopeId;
            OtherCount = otherCount;
            Reason = reason;
            Location = location;
            WinchInvented = winchInvented;
        }

        public int FirstSlopeId { get; }

        public int OtherCount { get; }

        public MogulReason Reason { get; }

        /// <summary>The middle of the first slope (map X/Z), for Show me.</summary>
        public float2 Location { get; }

        /// <summary>Whether the winch groomer research is invented (changes the advice for black slopes).</summary>
        public bool WinchInvented { get; }

        /// <summary>"Slope 3 has turned into moguls" or "Slope 3 and 2 other slopes have turned into moguls".</summary>
        public string Title
        {
            get
            {
                var first = "Slope " + FirstSlopeId;
                return OtherCount <= 0 ? first + " has turned into moguls"
                    : first + " and " + OtherCount + (OtherCount == 1 ? " other slope have" : " other slopes have") + " turned into moguls";
            }
        }

        /// <summary>The reason and the advice.</summary>
        public string Message => Reason switch
        {
            MogulReason.NoGarage => "There is no maintenance garage to groom it. Build a maintenance garage: each one comes with 2 groomers.",
            MogulReason.WinchNeeded => WinchInvented
                ? "Black slopes need a winch groomer. Convert a groomer to a winch groomer at a maintenance garage."
                : "Black slopes need a winch groomer. Research the winch groomer, then convert a groomer at a maintenance garage.",
            _ => "The groomers couldn't reach it in " + GroomingRules.Level1Days + " nights. Build another maintenance garage for more groomers.",
        };
    }
}
