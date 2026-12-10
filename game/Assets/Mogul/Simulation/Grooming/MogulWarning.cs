using Unity.Mathematics;

namespace Mogul.Simulation.Grooming
{
    /// <summary>Why a slope turned into moguls (design §5, game-play-mechanic-pool design §3).</summary>
    public enum MogulReason
    {
        /// <summary>The groomers had no time for it in 5 nights: build another garage for more groomers.</summary>
        Missed,

        /// <summary>There is no maintenance garage, so no groomer.</summary>
        NoGarage,

        /// <summary>A black slope and no winch groomer in the fleet.</summary>
        WinchNeeded,

        /// <summary>A groomer able to groom it stood parked without a driver on a night it was skipped: hire mechanics.</summary>
        ShortOfMechanics,
    }

    /// <summary>
    /// The morning mogul warning (slope-grooming "Mogul warning"): the first slope with grooming on that reached mogul
    /// level 1 this morning, how many others did, the first slope's reason and where to show it.
    /// </summary>
    public readonly struct MogulWarning
    {
        /// <summary>The label of the notification's action when mechanics were short.</summary>
        public const string OpenStaffLabel = "Open Staff";

        public MogulWarning(int firstSlopeId, int otherCount, MogulReason reason, float2 location, bool winchInvented,
            int groomersWithoutDriver = 0, int groomers = 0)
        {
            FirstSlopeId = firstSlopeId;
            OtherCount = otherCount;
            Reason = reason;
            Location = location;
            WinchInvented = winchInvented;
            GroomersWithoutDriver = groomersWithoutDriver;
            Groomers = groomers;
        }

        public int FirstSlopeId { get; }

        public int OtherCount { get; }

        public MogulReason Reason { get; }

        /// <summary>The middle of the first slope (map X/Z), for Show me.</summary>
        public float2 Location { get; }

        /// <summary>Whether the winch groomer research is invented (changes the advice for black slopes).</summary>
        public bool WinchInvented { get; }

        /// <summary>Groomers that had no driver last night.</summary>
        public int GroomersWithoutDriver { get; }

        /// <summary>The fleet size last night.</summary>
        public int Groomers { get; }

        /// <summary>Whether the notification carries the Open Staff action (mechanics were short).</summary>
        public bool OffersOpenStaff => Reason == MogulReason.ShortOfMechanics;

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
            MogulReason.ShortOfMechanics => "The groomers couldn't reach it in " + GroomingRules.Level1Days + " nights. Hire more mechanics: "
                + GroomersWithoutDriver + " of " + Groomers + " groomers had no driver last night.",
            _ => "The groomers couldn't reach it in " + GroomingRules.Level1Days + " nights. Build another maintenance garage for more groomers.",
        };
    }
}
