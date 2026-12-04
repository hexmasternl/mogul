using System;
using Mogul.Simulation.Time;
using Mogul.Simulation.Views;
using Unity.Mathematics;

namespace Mogul.Simulation.Visitors
{
    /// <summary>
    /// The season opening (game-play-resort-opening): the resort opens on the first day it is ready (a ski loop plus an
    /// apartment, hotel or parking lot), the first Saturday of December at the latest, and stays open for the season.
    /// </summary>
    public sealed partial class VisitorSystem
    {
        /// <summary>The opening of the current season.</summary>
        public SeasonOpening Opening { get; private set; } = new SeasonOpening();

        /// <summary>A save without an opening record was loaded: the next check works it out without an announcement.</summary>
        [Mogul.Simulation.Saving.NotSaved("Set on loading a save without an opening record; cleared by the first step.")]
        private bool _migrateOpening;

        /// <summary>The date the resort opened on, or null while it is closed.</summary>
        public DateTime? OpeningDate => Opening.Open ? GameCalendar.LocalDateTimeAt(At(Opening.OpeningDay, 12.0)).Date : (DateTime?)null;

        /// <summary>Ready to open: a ski loop and at least one apartment, hotel or parking lot.</summary>
        public static bool IsReady(IVisitorWorld world) =>
            world != null && world.Network != null && world.Network.HasSkiLoop
            && ((world.Accommodations?.Count ?? 0) > 0 || (world.ParkingLots?.Count ?? 0) > 0);

        /// <summary>
        /// Opens the resort at <paramref name="time"/> when it is closed and either ready or past the first Saturday of
        /// December; starts a new, closed season record from November. Returns true when it opened just now.
        /// </summary>
        /// <param name="late">
        /// Set when the opening is found after the fact (the first Saturday of December already passed, or an older save):
        /// the opening day is then the fallback day (or today for a ready older save), and nothing is announced.
        /// </param>
        private bool UpdateOpening(IVisitorWorld world, long time, out bool late)
        {
            late = false;
            var date = GameCalendar.LocalDateTimeAt(time).Date;
            if (date.Month >= 5 && date.Month <= 10)
            {
                _migrateOpening = false;
                return false; // the off-season: the last season's record stays until November
            }

            var season = SeasonDemand.SeasonYearOf(date);
            if (Opening.SeasonYear != season)
            {
                Opening = new SeasonOpening { SeasonYear = season };
            }

            if (Opening.Open)
            {
                _migrateOpening = false;
                return false;
            }

            var fallback = SeasonDemand.OpeningDay(season, Tuning.OpeningEarliestDecemberDay);
            var today = DayOf(time);
            var past = date > fallback;
            if (!past && date < fallback && !IsReady(world))
            {
                _migrateOpening = false;
                return false;
            }

            late = past || _migrateOpening;
            var openingDay = past ? today - (long)(date - fallback).TotalDays : today;
            Opening.Open = true;
            Opening.OpeningDay = openingDay;
            Opening.GuaranteeDaysLeft = (int)math.max(0L, Tuning.GuaranteeDays - (today - openingDay));
            Opening.Announced = late;
            _migrateOpening = false;
            return true;
        }

        /// <summary>
        /// Checks the opening at the start of a step (<paramref name="before"/>: the world changed before this step). An
        /// opening during the day, after the day's 06:00 run and before the last stay-guest arrival hour, generates the
        /// day's arrivals at once (design §3); an older save or a fresh system past the fallback day only opens.
        /// </summary>
        private void CheckOpening(IVisitorWorld world, long before)
        {
            if (!UpdateOpening(world, before, out var late) || late)
            {
                return;
            }

            var day = DayOf(before);
            if (At(day, Tuning.GenerateHour) <= before && HourOf(before) < Tuning.StayArrivalToHour)
            {
                Generate(world, before, sameDay: true);
            }
        }

        /// <summary>Raises the opening notification for the first group after the opening (design §5).</summary>
        private void Announce(IVisitorWorld world, VisitorGroup group, long time)
        {
            if (Opening.Announced || group == null)
            {
                return;
            }

            Opening.Announced = true;
            var at = HomePosition(world, group.HomeKind, group.HomeId);
            var name = string.IsNullOrWhiteSpace(world.ResortName) ? "The resort" : world.ResortName;
            Raise(new Notification(NextNotificationId(), NotificationSeverity.Info, OpeningTitle(name), OpeningMessage(name), time, at));
        }

        public static string OpeningTitle(string resort) => resort + " is open";

        public static string OpeningMessage(string resort) => resort + " is open: the first guests are on their way.";

        /// <summary>Restores the opening record; null (an older save) is worked out on the first step.</summary>
        internal void RestoreOpening(SeasonOpening opening)
        {
            Opening = opening?.Clone() ?? new SeasonOpening();
            _migrateOpening = opening == null;
        }
    }
}
