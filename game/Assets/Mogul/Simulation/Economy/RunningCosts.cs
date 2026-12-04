using System;

namespace Mogul.Simulation.Economy
{
    /// <summary>
    /// Something with a running cost the session does not know by itself (a later staff room, a maintenance building):
    /// registered with <c>GameSession.AddRunningCostSource</c> and asked every step what it costs per game hour right now.
    /// Implementations must not allocate (they run every simulation step).
    /// </summary>
    public interface IRunningCostSource
    {
        /// <summary>The cost per game hour of what runs now, in Taler (fractions allowed).</summary>
        double RunningCostPerHourTaler(PriceList prices);
    }

    /// <summary>
    /// Hourly running-cost accrual (running-costs spec, game-play-economy design §4). Each step adds the step's share
    /// of the current hourly rate; each time a full game hour has passed, the accrued amount is booked from the
    /// ledger in whole Taler and the rounding remainder carries into the next hour, so nothing is lost. A step that
    /// crosses one or more hour boundaries is split at each, so every booking holds exactly its hour.
    /// </summary>
    public sealed class RunningCosts
    {
        public const long SecondsPerHour = 3_600;

        /// <summary>Taler accrued since the last booking, including the carried rounding remainder.</summary>
        public double AccruedTaler { get; private set; }

        /// <summary>Game seconds since the last hour boundary (0 to 3,599).</summary>
        public long SecondsIntoHour { get; private set; }

        /// <summary>The amount of the last booking (0 before the first).</summary>
        [Mogul.Simulation.Saving.NotSaved("Information about the last booking only; the next booking replaces it.")]
        public long LastBookedTaler { get; private set; }

        /// <summary>Raised after a booking with the whole Taler booked.</summary>
        public event Action<long> Booked;

        /// <summary>
        /// Accrues <paramref name="gameSeconds"/> of game time at <paramref name="ratePerHourTaler"/> and books every
        /// hour completed on the way from <paramref name="ledger"/> (which may go below zero).
        /// </summary>
        public void Accrue(long gameSeconds, double ratePerHourTaler, Ledger ledger)
        {
            if (gameSeconds <= 0)
            {
                return;
            }

            var perSecond = ratePerHourTaler / SecondsPerHour;
            var remaining = gameSeconds;
            while (SecondsIntoHour + remaining >= SecondsPerHour)
            {
                var part = SecondsPerHour - SecondsIntoHour;
                AccruedTaler += perSecond * part;
                remaining -= part;
                SecondsIntoHour = 0;
                BookHour(ledger);
            }

            AccruedTaler += perSecond * remaining;
            SecondsIntoHour += remaining;
        }

        /// <summary>Sets the state from a save.</summary>
        public void Restore(double accruedTaler, long secondsIntoHour)
        {
            AccruedTaler = accruedTaler;
            SecondsIntoHour = ((secondsIntoHour % SecondsPerHour) + SecondsPerHour) % SecondsPerHour;
        }

        private void BookHour(Ledger ledger)
        {
            var booked = (long)Math.Round(AccruedTaler, MidpointRounding.AwayFromZero);
            AccruedTaler -= booked;
            LastBookedTaler = booked;
            ledger.Book(booked);
            Booked?.Invoke(booked);
        }
    }
}
