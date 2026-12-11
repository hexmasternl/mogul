using System;

namespace Mogul.Simulation.Economy
{
    /// <summary>
    /// What a demolished structure gives back and what a demolished lift costs to take down (structure-demolition "Resale
    /// share by age", "Lift refund follows condition", "Lift demolition fee"; game-play-demolish-move-structures design §3).
    /// The share constants are the one place to tune them; the lift fee lives in the balance file (section <c>demolition</c>).
    /// </summary>
    public static class ResaleValue
    {
        /// <summary>The share of the build value refunded in a structure's first game year.</summary>
        public const double FirstYearShare = 0.50;

        /// <summary>The share lost for every full game year of age.</summary>
        public const double SharePerYear = 0.10;

        /// <summary>The share never goes below this.</summary>
        public const double FloorShare = 0.10;

        /// <summary>A move costs this share of the build value, plus the clearing at the new spot (building-relocation "Move price").</summary>
        public const double MoveShare = 0.25;

        /// <summary>One game year in game seconds (365 game days).</summary>
        public const long GameYearSeconds = 365L * 24 * 3600;

        /// <summary>The resale share of a structure <paramref name="ageGameSeconds"/> old: 50 %, −10 points per full game year, never below 10 %.</summary>
        public static double Share(long ageGameSeconds)
        {
            var years = Math.Max(0L, ageGameSeconds) / GameYearSeconds;
            return Math.Max(FloorShare, FirstYearShare - SharePerYear * years);
        }

        /// <summary>
        /// The refund: <paramref name="buildValue"/> × the share for its age × <paramref name="condition"/> (a lift's 0 … 1
        /// condition; null for buildings and parking lots), rounded to whole Taler.
        /// </summary>
        public static long Refund(long buildValue, long ageGameSeconds, double? condition = null)
        {
            var c = condition.HasValue ? Math.Max(0.0, Math.Min(1.0, condition.Value)) : 1.0;
            return Round(Math.Max(0L, buildValue) * Share(ageGameSeconds) * c);
        }

        /// <summary>A lift's demolition fee: 5 % of its build value, at least Tl 5,000 (balance file section <c>demolition</c>).</summary>
        public static long LiftFee(long buildValue) => LiftFee(BalanceCatalogue.Shipped.Demolition, buildValue);

        /// <summary>A lift's demolition fee under <paramref name="balance"/>: its share of the build value, at least its minimum.</summary>
        public static long LiftFee(DemolitionBalance balance, long buildValue) =>
            Math.Max(balance.MinimumLiftFeeTaler, Round(Math.Max(0L, buildValue) * balance.LiftFeeShare));

        /// <summary>The move part of a move price: 25 % of the build value, rounded to whole Taler.</summary>
        public static long MovePrice(long buildValue) => Round(Math.Max(0L, buildValue) * MoveShare);

        private static long Round(double taler) => (long)Math.Round(taler, MidpointRounding.AwayFromZero);
    }
}
