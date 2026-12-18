namespace Mogul.Simulation.Economy
{
    /// <summary>
    /// The lift demolition fee of the balance file (section <c>demolition</c>, game-play-demolish-move-structures design §3):
    /// a share of the lift's build value with a minimum in Taler.
    /// </summary>
    public sealed class DemolitionBalance
    {
        public DemolitionBalance(double liftFeeShare, long minimumLiftFeeTaler)
        {
            LiftFeeShare = liftFeeShare;
            MinimumLiftFeeTaler = minimumLiftFeeTaler;
        }

        /// <summary>A lift's demolition fee as a share of its build value (0.05).</summary>
        public double LiftFeeShare { get; }

        /// <summary>The smallest lift demolition fee (Tl 5,000).</summary>
        public long MinimumLiftFeeTaler { get; }
    }
}
