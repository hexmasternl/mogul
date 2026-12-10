using System;

namespace Mogul.Simulation.Time
{
    /// <summary>
    /// The game's calendar date and time of day (game-hud-time-of-day design §1, §3, §4). Holds whole game seconds
    /// counted from <see cref="GameClockSettings.Epoch"/> in standard time, plus the tenths of a second carried between
    /// steps (<see cref="RemainderTenths"/>), and derives the local date and time (with
    /// European summer time), the weekday and the night window from them. Advanced once per fixed simulation step:
    /// by <see cref="GameClockSettings.DayRate"/> between 08:00 and 21:00, and fast enough at night that the night
    /// passes in about <see cref="GameClockSettings.NightRealSeconds"/> real seconds. A step crossing 21:00 or 08:00
    /// is split there, so the morning starts exactly at 08:00:00. Pure and deterministic: no floating-point drift.
    /// </summary>
    public sealed partial class GameCalendar
    {
        public const long SecondsPerDay = 86_400;

        /// <summary>The calendar's exact unit: tenths of a game second per game second.</summary>
        public const int TenthsPerSecond = 10;
        private const long DayStart = GameClockSettings.DayStartHour * 3600L;
        private const long DayEnd = GameClockSettings.DayEndHour * 3600L;

        /// <summary>A calendar at the start of a new game: Sunday 1 November 2026, 08:00.</summary>
        public GameCalendar() : this(GameClockSettings.NewGameSeconds)
        {
        }

        public GameCalendar(long gameSeconds) => GameSeconds = gameSeconds;

        /// <summary>Whole game seconds since 1 November 2026, 00:00 standard time.</summary>
        public long GameSeconds { get; private set; }

        /// <summary>The local wall-clock date and time (summer time applied).</summary>
        public DateTime LocalDateTime => LocalDateTimeAt(GameSeconds);

        public int Year => LocalDateTime.Year;
        public int Month => LocalDateTime.Month;
        public int Day => LocalDateTime.Day;
        public int Hour => LocalDateTime.Hour;
        public int Minute => LocalDateTime.Minute;
        public int Second => LocalDateTime.Second;
        public DayOfWeek Weekday => LocalDateTime.DayOfWeek;

        /// <summary>Day of the year, 1 = 1 January (local date).</summary>
        public int DayOfYear => LocalDateTime.DayOfYear;

        /// <summary>Whether summer time applies now.</summary>
        public bool IsSummerTime => IsSummerTimeAt(GameSeconds);

        /// <summary>True from 21:00 to 08:00 local time: the night fast-forward runs.</summary>
        public bool IsNight => IsNightAt(GameSeconds);

        /// <summary>
        /// The fraction of a game second carried between steps, in tenths (0–9): a 0.1 s step by day is 1.5 game
        /// seconds, so the calendar carries the half second instead of rounding each step (game-play-game-speeds §2).
        /// </summary>
        public int RemainderTenths { get; private set; }

        /// <summary>The exact game time including the carried fraction (game seconds).</summary>
        public double ExactGameSeconds => GameSeconds + RemainderTenths / (double)TenthsPerSecond;

        /// <summary>
        /// Puts the calendar at <paramref name="gameSeconds"/> plus <paramref name="remainderTenths"/> tenths of a
        /// second (new game, scenario start, save restore).
        /// </summary>
        public void Set(long gameSeconds, int remainderTenths = 0)
        {
            GameSeconds = gameSeconds;
            RemainderTenths = Math.Max(0, Math.Min(TenthsPerSecond - 1, remainderTenths));
        }

        /// <summary>Advances by one fixed simulation step of <paramref name="stepSeconds"/>.</summary>
        public void Advance(double stepSeconds)
        {
            GameSeconds = AdvanceSeconds(GameSeconds, RemainderTenths, stepSeconds, out var remainder);
            RemainderTenths = remainder;
        }

        /// <summary>
        /// The whole game seconds a step of <paramref name="stepSeconds"/> leads to from <paramref name="gameSeconds"/>
        /// plus <paramref name="remainderTenths"/>, with the new carried fraction in <paramref name="newRemainderTenths"/>.
        /// </summary>
        public static long AdvanceSeconds(long gameSeconds, int remainderTenths, double stepSeconds, out int newRemainderTenths)
        {
            var tenths = AdvanceTenths(gameSeconds * TenthsPerSecond + remainderTenths, stepSeconds);
            var whole = FloorDiv(tenths, TenthsPerSecond);
            newRemainderTenths = (int)(tenths - whole * TenthsPerSecond);
            return whole;
        }

        /// <summary>
        /// The game time, in tenths of a second, a step of <paramref name="stepSeconds"/> leads to from
        /// <paramref name="tenths"/>. Each step adds exactly rate × step × 10 tenths (15 by day and 3 960 at night for
        /// the 0.1 s step), so no rounding makes the clock drift. A step crossing 21:00 or 08:00 runs at the old rate
        /// up to the boundary and at the new rate for the rest, so a night ending on a whole step lands on 08:00:00.0.
        /// </summary>
        public static long AdvanceTenths(long tenths, double stepSeconds)
        {
            if (stepSeconds <= 0)
            {
                return tenths;
            }

            var day = Math.Max(1L, (long)Math.Round(GameClockSettings.DayRate * stepSeconds * TenthsPerSecond));
            var night = Math.Max(1L, (long)Math.Round(GameClockSettings.NightRate * stepSeconds * TenthsPerSecond));
            var boundary = NextBoundary(FloorDiv(tenths, TenthsPerSecond), out var isNight) * TenthsPerSecond;
            var whole = isNight ? night : day;
            if (tenths + whole <= boundary)
            {
                return tenths + whole;
            }

            // Split the step at the boundary; the remainder runs at the other rate (rounded to whole tenths).
            var used = boundary - tenths;
            var other = isNight ? day : night;
            var rest = ((whole - used) * other + whole / 2) / whole;
            return boundary + rest;
        }

        /// <summary>
        /// Game time between this step and the next, <paramref name="alpha"/> of the way there (0..1), for drawing
        /// without visible steps.
        /// </summary>
        public static double Interpolate(long gameSeconds, int remainderTenths, double stepSeconds, float alpha)
        {
            var now = gameSeconds * TenthsPerSecond + remainderTenths;
            var next = AdvanceTenths(now, stepSeconds);
            return (now + (next - now) * (double)Math.Max(0f, Math.Min(1f, alpha))) / TenthsPerSecond;
        }

        /// <summary>This calendar's game time <paramref name="alpha"/> of the way to the next step (for drawing).</summary>
        public double Interpolate(double stepSeconds, float alpha) =>
            Interpolate(GameSeconds, RemainderTenths, stepSeconds, alpha);

        /// <summary>The standard-time moment of <paramref name="gameSeconds"/> (no summer time).</summary>
        public static DateTime StandardDateTimeAt(long gameSeconds) =>
            GameClockSettings.Epoch.AddTicks(gameSeconds * TimeSpan.TicksPerSecond);

        /// <summary>The local wall-clock date and time at <paramref name="gameSeconds"/>.</summary>
        public static DateTime LocalDateTimeAt(long gameSeconds) => StandardDateTimeAt(LocalSeconds(gameSeconds));

        /// <summary>The local wall-clock date and time at a fractional game time (for drawing).</summary>
        public static DateTime LocalDateTimeAt(double gameSeconds)
        {
            var whole = (long)Math.Floor(gameSeconds);
            var ticks = (long)Math.Round((gameSeconds - whole) * TimeSpan.TicksPerSecond);
            return LocalDateTimeAt(whole).AddTicks(ticks);
        }

        /// <summary>Local seconds since the epoch: game seconds plus one hour during summer time.</summary>
        public static long LocalSeconds(long gameSeconds) => gameSeconds + (IsSummerTimeAt(gameSeconds) ? 3600L : 0L);

        /// <summary>
        /// European summer time: from the last Sunday of March, 02:00 standard time (clocks go to 03:00), to the last
        /// Sunday of October, 03:00 summer time (02:00 standard, clocks go back to 02:00).
        /// </summary>
        public static bool IsSummerTimeAt(long gameSeconds)
        {
            var standard = StandardDateTimeAt(gameSeconds);
            var start = LastSunday(standard.Year, 3).AddHours(2);
            var end = LastSunday(standard.Year, 10).AddHours(2);
            return standard >= start && standard < end;
        }

        /// <summary>Whether summer time applies on the local date <paramref name="year"/>-<paramref name="month"/>-<paramref name="day"/> at noon.</summary>
        public static bool IsSummerTimeOn(int year, int month, int day)
        {
            var noon = new DateTime(year, month, day, 12, 0, 0);
            var start = LastSunday(year, 3).AddHours(2);
            var end = LastSunday(year, 10).AddHours(2);
            return noon >= start && noon < end;
        }

        public static bool IsNightAt(long gameSeconds)
        {
            var timeOfDay = Mod(LocalSeconds(gameSeconds), SecondsPerDay);
            return timeOfDay < DayStart || timeOfDay >= DayEnd;
        }

        /// <summary>
        /// The game seconds of [<paramref name="from"/>, <paramref name="to"/>) that fall in the day (08:00–21:00 local):
        /// the operating time systems like lift maintenance count, so the night fast-forward adds none.
        /// </summary>
        public static long DaytimeSecondsBetween(long from, long to)
        {
            long sum = 0;
            var t = from;
            while (t < to)
            {
                var boundary = NextBoundary(t, out var isNight);
                var end = Math.Min(boundary, to);
                if (!isNight)
                {
                    sum += end - t;
                }

                t = end;
            }

            return sum;
        }

        /// <summary>The local calendar day of <paramref name="gameSeconds"/>, counted from the epoch (0 = 1 November 2026).</summary>
        public static long DayIndexAt(long gameSeconds)
        {
            var local = LocalSeconds(gameSeconds);
            return (local - Mod(local, SecondsPerDay)) / SecondsPerDay;
        }

        /// <summary>The next 21:00 (by day) or 08:00 (at night) as game seconds.</summary>
        private static long NextBoundary(long gameSeconds, out bool isNight)
        {
            var local = LocalSeconds(gameSeconds);
            var timeOfDay = Mod(local, SecondsPerDay);
            var dayStart = local - timeOfDay;
            isNight = timeOfDay < DayStart || timeOfDay >= DayEnd;
            if (!isNight)
            {
                // Summer time never changes between 08:00 and 21:00, so the offset now holds at 21:00.
                return dayStart + DayEnd - (local - gameSeconds);
            }

            var morning = (timeOfDay >= DayEnd ? dayStart + SecondsPerDay : dayStart) + DayStart;
            return FromLocal(morning);
        }

        /// <summary>Game seconds for a local time that is well away from a summer-time change (e.g. 08:00).</summary>
        private static long FromLocal(long localSeconds) =>
            IsSummerTimeAt(localSeconds - 3600L) ? localSeconds - 3600L : localSeconds;

        private static DateTime LastSunday(int year, int month)
        {
            var last = new DateTime(year, month, DateTime.DaysInMonth(year, month));
            return last.AddDays(-(int)last.DayOfWeek);
        }

        private static long FloorDiv(long value, long divisor) => (value - Mod(value, divisor)) / divisor;

        private static long Mod(long value, long divisor)
        {
            var r = value % divisor;
            return r < 0 ? r + divisor : r;
        }
    }
}
