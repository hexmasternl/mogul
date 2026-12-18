namespace Mogul.Simulation.Economy
{
    /// <summary>
    /// The season pass numbers of the balance file (<c>seasonPasses</c>, game-play-lift-pass-types-periods design §4): the
    /// base number of local buyers, the season-to-day price ratios at which acceptance is full (≤ 8) and gone (≥ 16), and
    /// the share of holders that comes on a weekday and on a Saturday or Sunday.
    /// </summary>
    public sealed class SeasonPassBalance
    {
        public SeasonPassBalance(int localBuyersBase, float fullAcceptanceRatio, float zeroAcceptanceRatio, float weekdayVisitRate, float weekendVisitRate)
        {
            LocalBuyersBase = localBuyersBase;
            FullAcceptanceRatio = fullAcceptanceRatio;
            ZeroAcceptanceRatio = zeroAcceptanceRatio;
            WeekdayVisitRate = weekdayVisitRate;
            WeekendVisitRate = weekendVisitRate;
        }

        public int LocalBuyersBase { get; }

        public float FullAcceptanceRatio { get; }

        public float ZeroAcceptanceRatio { get; }

        public float WeekdayVisitRate { get; }

        public float WeekendVisitRate { get; }

        /// <summary>
        /// The price acceptance: 1 up to <see cref="FullAcceptanceRatio"/> × the standard 1-day price, 0 from
        /// <see cref="ZeroAcceptanceRatio"/> ×, linear in between. A free season pass is always accepted; a free day pass
        /// next to a paid season pass never.
        /// </summary>
        public float Acceptance(int seasonPriceTaler, int standardDayPriceTaler)
        {
            if (seasonPriceTaler <= 0)
            {
                return 1f;
            }

            if (standardDayPriceTaler <= 0)
            {
                return 0f;
            }

            var ratio = seasonPriceTaler / (double)standardDayPriceTaler;
            if (ratio <= FullAcceptanceRatio)
            {
                return 1f;
            }

            if (ratio >= ZeroAcceptanceRatio)
            {
                return 0f;
            }

            return (float)((ZeroAcceptanceRatio - ratio) / (ZeroAcceptanceRatio - FullAcceptanceRatio));
        }

        /// <summary>How many season passes sell: base × reputation factor × acceptance, rounded half up.</summary>
        public int Buyers(float reputationFactor, int seasonPriceTaler, int standardDayPriceTaler) =>
            (int)System.Math.Floor(LocalBuyersBase * (double)reputationFactor * Acceptance(seasonPriceTaler, standardDayPriceTaler) + 0.5 + 1e-6);

        /// <summary>The share of holders that comes on a day of the week.</summary>
        public float VisitRate(System.DayOfWeek day) =>
            day == System.DayOfWeek.Saturday || day == System.DayOfWeek.Sunday ? WeekendVisitRate : WeekdayVisitRate;
    }
}
