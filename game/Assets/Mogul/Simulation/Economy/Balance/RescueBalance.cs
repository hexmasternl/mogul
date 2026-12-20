using System.Collections.Generic;

namespace Mogul.Simulation.Economy
{
    /// <summary>
    /// The money numbers of the ski patrol and the medical centre (section <c>rescue</c>, game-play-ski-patrol-rescue):
    /// the patroller wage and the treatment fees the visitors' insurance pays.
    /// </summary>
    public sealed class RescueBalance
    {
        /// <summary>The starting numbers: Tl 200 per patroller per day, Tl 400 per moderate and Tl 80 per minor treatment.</summary>
        public static readonly RescueBalance Default = new RescueBalance(200, 400, 80);

        public RescueBalance(long patrollerWagePerDayTaler, long moderateTreatmentFeeTaler, long minorTreatmentFeeTaler)
        {
            PatrollerWagePerDayTaler = patrollerWagePerDayTaler;
            ModerateTreatmentFeeTaler = moderateTreatmentFeeTaler;
            MinorTreatmentFeeTaler = minorTreatmentFeeTaler;
        }

        /// <summary>Wage per ski patroller per game day.</summary>
        public long PatrollerWagePerDayTaler { get; }

        /// <summary>The fee booked when a moderately injured visitor's treatment finishes.</summary>
        public long ModerateTreatmentFeeTaler { get; }

        /// <summary>The fee booked when a minor injury's treatment finishes.</summary>
        public long MinorTreatmentFeeTaler { get; }

        /// <summary>The problems of these numbers, for <see cref="BalanceValidator"/>: anything not above 0.</summary>
        public IEnumerable<string> Problems()
        {
            if (PatrollerWagePerDayTaler <= 0)
            {
                yield return "rescue.patrollerWagePerDayTaler must be above 0.";
            }

            if (ModerateTreatmentFeeTaler <= 0)
            {
                yield return "rescue.moderateTreatmentFeeTaler must be above 0.";
            }

            if (MinorTreatmentFeeTaler <= 0)
            {
                yield return "rescue.minorTreatmentFeeTaler must be above 0.";
            }
        }
    }
}
