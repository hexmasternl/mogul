namespace Mogul.Simulation.Infrastructure
{
    /// <summary>
    /// The "No parking lot" and "Parking full" warnings (game-play-main-road-cars design D6, parking-lots spec): each is
    /// raised at most once per game day, when a day visitor car drives through. The days they were last raised are saved.
    /// </summary>
    public sealed class ParkingWarnings
    {
        public const string NoLotTitle = "No parking lot";
        public const string FullTitle = "Parking full";
        public const string TooExpensiveTitle = "Parking too expensive";
        public const string SetParkingFeeLabel = "Set parking fee";

        public const string NoLotsMessage =
            "Day visitors are driving past because there is nowhere to park. Build a parking lot by the main road and connect it with a road.";

        public const string NoneConnectedMessage =
            "Day visitors are driving past: none of your parking lots is connected to a road. Draw a road from the main road to a lot's entrance.";

        public const string FullMessage =
            "Every parking lot is full and arriving visitors are driving away. Make a lot bigger or build another one.";

        /// <summary>The game day the "No parking lot" warning was last raised (-1: never).</summary>
        public long LastNoLotDay = -1;

        /// <summary>The game day the "Parking full" warning was last raised (-1: never).</summary>
        public long LastFullDay = -1;

        /// <summary>The game day the "Parking too expensive" warning was last raised (-1: never; game-play-parking-lot-upgrade D8).</summary>
        public long LastTooExpensiveDay = -1;

        /// <summary>
        /// True (and remembers <paramref name="day"/>) when <paramref name="driveOnsToday"/> fee drive-ons pass the balance
        /// file's threshold and the warning was not raised within its period (one game day).
        /// </summary>
        public bool TryRaiseTooExpensive(int driveOnsToday, Mogul.Simulation.Economy.ParkingBalance balance, long day)
        {
            if (driveOnsToday <= balance.WarningThreshold || (LastTooExpensiveDay >= 0 && day - LastTooExpensiveDay < balance.WarningPeriodDays))
            {
                return false;
            }

            LastTooExpensiveDay = day;
            return true;
        }

        /// <summary>The "Parking too expensive" message naming the fee.</summary>
        public static string TooExpensiveMessage(int feeTaler) =>
            $"Visitors are driving away because the parking fee of Tl {feeTaler} is more than they will pay. Lower the fee or build more lifts.";

        /// <summary>True (and remembers <paramref name="day"/>) when the warning for <paramref name="reason"/> was not raised today yet.</summary>
        public bool TryRaise(DriveThroughReason reason, long day)
        {
            if (reason == DriveThroughReason.NoLot)
            {
                if (LastNoLotDay == day)
                {
                    return false;
                }

                LastNoLotDay = day;
                return true;
            }

            if (LastFullDay == day)
            {
                return false;
            }

            LastFullDay = day;
            return true;
        }

        public void Clear()
        {
            LastNoLotDay = -1;
            LastFullDay = -1;
            LastTooExpensiveDay = -1;
        }

        /// <summary>The "No parking lot" message: no lot at all, or lots none of which is connected.</summary>
        public static string NoLotMessage(int lots) => lots == 0 ? NoLotsMessage : NoneConnectedMessage;
    }
}
