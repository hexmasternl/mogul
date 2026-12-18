using System;
using Mogul.Simulation.Time;
using Mogul.Simulation.Views;
using Unity.Mathematics;

namespace Mogul.Simulation.Visitors
{
    /// <summary>
    /// Whether the resort is open to the public (game-play-open-to-public, resort-opening spec). Only the player sets
    /// <see cref="OpenToPublic"/>; a new game starts closed. The first step of a season (November to April) in which the
    /// resort is open records the season's opening: its opening day, the first-week guarantee and the notification. An
    /// opening during the day gets that day's arrivals at once, and the generator runs at most once per day.
    /// </summary>
    public sealed partial class VisitorSystem
    {
        /// <summary>The opening of the current season.</summary>
        public SeasonOpening Opening { get; private set; } = new SeasonOpening();

        /// <summary>Whether the player has opened the resort to the public (design §1). Carries over between seasons.</summary>
        public bool OpenToPublic { get; private set; }

        /// <summary>The local day index of the last generation run (06:00 or same-day), -1 before the first (design §3).</summary>
        public long LastGeneratedDay { get; private set; } = -1;

        /// <summary>The date the resort first opened on this season, or null before that.</summary>
        public DateTime? OpeningDate => Opening.Open ? GameCalendar.LocalDateTimeAt(At(Opening.OpeningDay, 12.0)).Date : (DateTime?)null;

        /// <summary>Ready for guests: a ski loop and at least one apartment, hotel or parking lot (the not-ready hint's query).</summary>
        public static bool IsReady(IVisitorWorld world) =>
            world != null && world.Network != null && world.Network.HasSkiLoop
            && ((world.Accommodations?.Count ?? 0) > 0 || (world.ParkingLots?.Count ?? 0) > 0);

        /// <summary>
        /// Opens or closes the resort to the public. Only flips the flag: the opening itself (opening day, same-day
        /// arrivals, guarantee, notification) happens on the next step, so commands stay deterministic and work while
        /// paused (design §2). Returns true when the state changed.
        /// </summary>
        public bool SetOpenToPublic(bool open)
        {
            if (open == OpenToPublic)
            {
                return false;
            }

            OpenToPublic = open;
            return true;
        }

        /// <summary>
        /// Starts a new season record in November and records the season's first opening when the resort is open at
        /// <paramref name="time"/>. Nothing is recorded from May to October. Returns the record's state (open or not).
        /// </summary>
        private bool RecordOpening(long time)
        {
            var date = GameCalendar.LocalDateTimeAt(time).Date;
            if (date.Month >= 5 && date.Month <= 10)
            {
                return false; // the off-season: the last season's record stays until November
            }

            var season = SeasonDemand.SeasonYearOf(date);
            if (Opening.SeasonYear != season)
            {
                Opening = new SeasonOpening { SeasonYear = season };
            }

            if (OpenToPublic && !Opening.Open)
            {
                Opening.Open = true;
                Opening.OpeningDay = DayOf(time);
                Opening.GuaranteeDaysLeft = Tuning.GuaranteeDays;
                Opening.Announced = false;
            }

            return Opening.Open;
        }

        /// <summary>
        /// At the start of a step: records the season's first opening, and when the resort is open during the day (after
        /// 06:00, before the last stay-guest arrival hour) and no generation ran today, runs the day's generation at once
        /// (design §2, §3). Closing and reopening never gives a second run on a day.
        /// </summary>
        private void CheckOpening(IVisitorWorld world, long before)
        {
            if (!RecordOpening(before) || !OpenToPublic)
            {
                return;
            }

            var day = DayOf(before);
            if (LastGeneratedDay < day && At(day, Tuning.GenerateHour) <= before && HourOf(before) < Tuning.StayArrivalToHour)
            {
                Generate(world, before, sameDay: true);
            }
        }

        /// <summary>Raises the opening notification for the first group after the season's first opening (design §4).</summary>
        private void Announce(IVisitorWorld world, VisitorGroup group, long time)
        {
            if (Opening.Announced || group == null)
            {
                return;
            }

            Opening.Announced = true;
            var at = HomePosition(world, group.HomeKind, group.HomeId);
            if (group.HomeKind == VisitorHomeKind.ParkingLot && group.HomeId < 0 && world.ParkingLots.Count > 0)
            {
                at = world.ParkingLots[0].Position; // the car picks its lot only on entering (game-play-main-road-cars D4)
            }

            var name = string.IsNullOrWhiteSpace(world.ResortName) ? "The resort" : world.ResortName;
            Raise(new Notification(NextNotificationId(), NotificationSeverity.Info, OpeningTitle(name), OpeningMessage(name), time, at));
        }

        public static string OpeningTitle(string resort) => resort + " is open";

        public static string OpeningMessage(string resort) => resort + " is open: the first guests are on their way.";

        /// <summary>Restores the opening record, the open state and the last generation day from a save (already migrated).</summary>
        internal void RestoreOpening(SeasonOpening opening, bool openToPublic, long lastGeneratedDay)
        {
            Opening = opening?.Clone() ?? new SeasonOpening();
            OpenToPublic = openToPublic;
            LastGeneratedDay = lastGeneratedDay;
        }

        /// <summary>The guarantee applies on the first <see cref="VisitorTuning.GuaranteeDays"/> days from the opening day (design §4).</summary>
        private bool GuaranteeAppliesOn(long day)
        {
            if (!Opening.Open)
            {
                return false;
            }

            var since = day - Opening.OpeningDay;
            Opening.GuaranteeDaysLeft = (int)math.max(0L, Tuning.GuaranteeDays - since - 1);
            return since >= 0 && since < Tuning.GuaranteeDays;
        }

        /// <summary>Marks <paramref name="day"/> as generated: no further run that day.</summary>
        private void MarkGenerated(long day) => LastGeneratedDay = math.max(LastGeneratedDay, day);
    }
}
