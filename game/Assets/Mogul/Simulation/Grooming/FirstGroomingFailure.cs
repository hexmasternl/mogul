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

        /// <summary>Whether the notification carries Open Research (a winch groomer is needed and not yet invented).</summary>
        public bool OffersOpenResearch => Reason == GroomingNightResult.NeedsWinch && !WinchInvented;

        /// <summary>Whether the notification carries Open Staff (no mechanic to drive).</summary>
        public bool OffersOpenStaff => Reason == GroomingNightResult.NoDriver;

        /// <summary>"Slope 5 wasn't groomed: no mechanic to drive" or "Slope 3 and 2 other slopes weren't groomed: …".</summary>
        public string Title
        {
            get
            {
                var reason = GroomingRunTexts.Reason(Reason) ?? string.Empty;
                reason = reason.Length > 0 ? char.ToLowerInvariant(reason[0]) + reason.Substring(1) : reason;
                var first = "Slope " + FirstSlopeId;
                return OtherCount <= 0 ? first + " wasn't groomed: " + reason
                    : first + " and " + OtherCount + (OtherCount == 1 ? " other slope" : " other slopes") + " weren't groomed: " + reason;
            }
        }

        /// <summary>The reason and its fix, e.g. "No mechanic to drive. Hire more mechanics in the Staff panel."</summary>
        public string Message => GroomingRunTexts.Reason(Reason) + ". " + GroomingRunTexts.Fix(Reason, WinchInvented);
    }
}
