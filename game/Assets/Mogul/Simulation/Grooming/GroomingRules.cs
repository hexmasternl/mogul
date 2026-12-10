using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Time;

namespace Mogul.Simulation.Grooming
{
    /// <summary>
    /// The fixed rules of piste grooming (game-play-piste-grooming design §2–§4): mogul levels by days ungroomed, the
    /// current colour, groomer speeds, travel speed and the night shift. All tunable here.
    /// </summary>
    public static class GroomingRules
    {
        /// <summary>Days ungroomed from which a slope has mogul level 1, 2 and 3.</summary>
        public const int Level1Days = 5;
        public const int Level2Days = 8;
        public const int Level3Days = 11;

        /// <summary>Hectares per hour of a standard and a winch groomer (before the groomer speed effect).</summary>
        public const double StandardHectaresPerHour = 3.0;
        public const double WinchHectaresPerHour = 1.5;

        /// <summary>Straight-line travel speed of a groomer over the map (km/h).</summary>
        public const double TravelKmPerHour = 15.0;

        /// <summary>Local hour the night run starts and the hour every groomer must be home by.</summary>
        public const int RunStartHour = 19;
        public const int RunEndHour = GameClockSettings.DayStartHour;

        /// <summary>Price of converting a standard groomer to a winch groomer (Taler).</summary>
        public static long WinchConversionTaler => Mogul.Simulation.Economy.BalanceCatalogue.Shipped.Staff.WinchGroomerConversionTaler;

        /// <summary>The research node that allows the winch conversion and the one with the groomer speed effect.</summary>
        public const string WinchResearchId = "research.snow.winch-groomer";
        public const string GroomingBasicsResearchId = "research.snow.grooming-basics";

        /// <summary>The research-locked item the winch groomer node unlocks: converting groomers at a garage.</summary>
        public const string WinchConversionItemId = "upgrade.groomer.winch";

        private const long Day = GameCalendar.SecondsPerDay;

        /// <summary>
        /// The grooming day of <paramref name="gameSeconds"/>: the local date of the last 08:00 morning, so the night
        /// from 21:00 to 08:00 belongs to the evening's date.
        /// </summary>
        public static long GroomingDayAt(long gameSeconds)
        {
            var local = GameCalendar.LocalSeconds(gameSeconds);
            var timeOfDay = ((local % Day) + Day) % Day;
            var day = GameCalendar.DayIndexAt(gameSeconds);
            return timeOfDay < GameClockSettings.DayStartHour * 3600L ? day - 1 : day;
        }

        /// <summary>Game seconds of local <paramref name="hour"/>:00 on day <paramref name="day"/> (away from summer-time changes).</summary>
        public static long AtLocal(long day, int hour)
        {
            var local = day * Day + hour * 3600L;
            return GameCalendar.IsSummerTimeAt(local - 3600L) ? local - 3600L : local;
        }

        /// <summary>The number of 08:00 mornings passed since day <paramref name="lastGroomedDay"/> (never negative).</summary>
        public static int DaysUngroomed(long lastGroomedDay, long gameSeconds) =>
            (int)System.Math.Max(0L, GroomingDayAt(gameSeconds) - lastGroomedDay);

        /// <summary>Mogul level 0–3 for a number of days ungroomed (5 / 8 / 11).</summary>
        public static int MogulLevel(int daysUngroomed) =>
            daysUngroomed >= Level3Days ? 3 : daysUngroomed >= Level2Days ? 2 : daysUngroomed >= Level1Days ? 1 : 0;

        /// <summary>The colour a slope skis as: its groomed colour at level 0, one colour harder from level 1 (black stays black).</summary>
        public static PisteColour CurrentColour(PisteColour groomed, int mogulLevel) =>
            mogulLevel >= 1 && groomed != PisteColour.Black ? groomed + 1 : groomed;

        /// <summary>The colour's word: "Green", "Blue", "Red", "Black".</summary>
        public static string ColourName(PisteColour colour) => colour switch
        {
            PisteColour.Green => "Green",
            PisteColour.Blue => "Blue",
            PisteColour.Red => "Red",
            _ => "Black",
        };

        /// <summary>The current colour's name: "Black (moguls)" for a black slope with moguls, else the colour's word.</summary>
        public static string CurrentColourName(PisteColour groomed, int mogulLevel) =>
            groomed == PisteColour.Black && mogulLevel >= 1 ? "Black (moguls)" : ColourName(CurrentColour(groomed, mogulLevel));

        /// <summary>"Smooth" or "Moguls level n".</summary>
        public static string MogulLevelName(int mogulLevel) => mogulLevel <= 0 ? "Smooth" : "Moguls level " + mogulLevel;
    }
}
