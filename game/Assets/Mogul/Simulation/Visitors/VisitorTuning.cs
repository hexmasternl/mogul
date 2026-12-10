using System;

namespace Mogul.Simulation.Visitors
{
    /// <summary>
    /// Every number of the visitor simulation (game-play-visitor-spawning design §3–§5). The code defaults
    /// (<see cref="CreateDefault"/>) are what the tests use; <c>Content/Settings/VisitorSettings.asset</c> holds a copy
    /// designers can tune, mapped onto the session at start-up.
    /// </summary>
    [Serializable]
    public sealed class VisitorTuning
    {
        // --- generator -------------------------------------------------------------------------------------------

        /// <summary>The hour the daily generator runs (06:00).</summary>
        public float GenerateHour;

        /// <summary>Share of free beds that becomes stay-guest candidates per day, before phase, reputation and weekday.</summary>
        public float ArrivalShare;

        /// <summary>Stay-guest arrivals on a Saturday (change-over day) are multiplied by this.</summary>
        public float SaturdayStayFactor;

        /// <summary>Day-visitor weekday factors, Sunday first (System.DayOfWeek order): Mon–Fri 1.0, Sat 2.0, Sun 1.8.</summary>
        public float[] WeekdayFactors;

        /// <summary>Weights of group sizes 1, 2, 3 and 4 (%).</summary>
        public float[] GroupSizeWeights;

        /// <summary>Range of a group's price tolerance.</summary>
        public float ToleranceMin;

        public float ToleranceMax;

        /// <summary>Stay length: StayMinDays + round(StaySpanDays × Beta(a, b)).</summary>
        public int StayMinDays;

        public int StaySpanDays;

        /// <summary>Stay guests arrive uniformly between these hours.</summary>
        public float StayArrivalFromHour;

        public float StayArrivalToHour;

        /// <summary>Potential day visitors per map.</summary>
        public float Catchment;

        public float DayArrivalFromHour;

        public float DayArrivalToHour;

        public float DayLeaveFromHour;

        public float DayLeaveToHour;

        /// <summary>
        /// For this many generation days from the opening day, a run that created no stay-guest group draws one more
        /// (game-play-resort-opening).
        /// </summary>
        public int GuaranteeDays;

        /// <summary>The new-resort boost on 1 November 2026, fading to 1.0 on 30 April 2027 (game-play-first-season-demand; 3.0).</summary>
        public float NewResortBoostStart;

        // --- the day ---------------------------------------------------------------------------------------------

        /// <summary>When lifts take riders (seasons.md §5: 08:30).</summary>
        public float LiftOpenHour;

        /// <summary>Stay guests go out at start times spread from lift opening to this hour.</summary>
        public float GoOutLatestHour;

        /// <summary>From this hour nobody joins a queue and everyone heads home (and lifts stop taking new riders).</summary>
        public float HomewardHour;

        /// <summary>Stay guests arriving at or after this hour stay in on their arrival day.</summary>
        public float LateArrivalHour;

        /// <summary>Visitors still stuck at this hour are moved home.</summary>
        public float StuckReturnHour;

        /// <summary>Everyone is home by this hour (the night starts).</summary>
        public float NightHour;

        /// <summary>Departing groups leave at this hour on day start + N.</summary>
        public float DepartureHour;

        /// <summary>Chance per evening that a stay guest visits venues.</summary>
        public float EveningVenueChance;

        /// <summary>Shop visits after skiing (game-play-ski-rental-and-shop design §4): chance per stay guest and day visitor, minutes inside, closing hour, sale chance and range (Tl), margin booked.</summary>
        public float ShopChanceStay;
        public float ShopChanceDay;
        public float ShopMinMinutes;
        public float ShopMaxMinutes;
        public float ShopCloseHour;
        public float SaleChance;
        public int SaleMinTaler;
        public int SaleMaxTaler;
        public float ShopMargin;

        public int EveningVenuesMin;

        public int EveningVenuesMax;

        public float VenueMinMinutes;

        public float VenueMaxMinutes;

        // --- movement --------------------------------------------------------------------------------------------

        /// <summary>Walking speed (m/s).</summary>
        public float WalkSpeed;

        /// <summary>
        /// Gliding speed on skis or board between a lift exit and a slope's official start point, and from the official
        /// end point to a queue entrance (m/s; game-play-piste-lift-connections design §8).
        /// </summary>
        public float GlideSpeed;

        /// <summary>Ski speed by skill level, beginner to expert (m/s).</summary>
        public float[] SkiSpeeds;

        /// <summary>Riding speed where a lift has no carrier hook (m/s).</summary>
        public float RideSpeed;

        /// <summary>Riders a lift boards per hour when its own capacity is unknown.</summary>
        public float DefaultLiftCapacity;

        // --- lift queues (game-play-lift-queues) -----------------------------------------------------------------
        // Field initialisers so a settings asset saved before these existed still gets the defaults.

        /// <summary>A wait of this many motion minutes or more is very long: avoided by visitors, counted for the warning.</summary>
        public float LongQueueMinutes = 20f;

        /// <summary>The long-queue warning re-arms once the wait falls below this (motion minutes).</summary>
        public float QueueRearmMinutes = 10f;

        /// <summary>Game hours a wait must stay at <see cref="LongQueueMinutes"/> or more before the warning.</summary>
        public float LongQueueHoldHours = 1f;

        /// <summary>Queue-area places of a tow lift, a fixed-grip chairlift and a detachable chairlift.</summary>
        public int TowQueuePlaces = 40;

        public int ChairQueuePlaces = 60;

        public int DetachableQueuePlaces = 80;

        /// <summary>Places per lane, their spacing along the lane and the spacing between lanes (m).</summary>
        public int QueueLanePlaces = 10;

        public float QueuePlaceSpacing = 1.2f;

        public float QueueLaneSpacing = 1.5f;

        // --- mood (game-play-visitor-inspect): starting values, all tunable --------------------------------------------

        /// <summary>The accepted wait in a lift queue: base + per-patience × patience (minutes).</summary>
        public float AcceptedWaitBaseMinutes = 5f;

        public float AcceptedWaitPerPatience = 0.15f;

        /// <summary>A wait of this many minutes or less is pleasantly short.</summary>
        public float ShortWaitMinutes = 2f;

        /// <summary>The long-wait loss is base + minutes over the accepted wait ÷ this, at most the maximum.</summary>
        public float LongWaitMoodBase = 2f;

        public float LongWaitMinutesPerPoint = 2f;

        public float LongWaitMoodMax = 12f;

        public float ShortWaitMood = 1f;
        public float GoodRunMood = 3f;
        public float DullRunMood = 1f;
        public float StuckMood = 15f;
        public float LiftStoppedMood = 6f;
        public float VenueMood = 5f;
        public float ArrivalMood = 3f;

        // --- lessons (game-play-ski-school-lessons design §2–§6) ---------------------------------------------------

        /// <summary>The share of Novices who want a lesson (every Beginner does).</summary>
        public float NoviceLessonShare = 0.4f;

        /// <summary>The share of Private among lesson visitors per budget (premium and luxury share one value).</summary>
        public float PrivateLessonShareEconomy = 0.05f;

        public float PrivateLessonShareStandard = 0.15f;

        public float PrivateLessonSharePremium = 0.4f;

        /// <summary>What a lesson is worth before tolerance (Tl per lesson day) per type.</summary>
        public int KidsGroupLessonValue = 50;

        public int AdultGroupLessonValue = 60;

        public int PrivateLessonValue = 180;

        /// <summary>The sessions: morning 10:00–12:30, afternoon 13:30–15:30; no booking from the afternoon start.</summary>
        public float MorningLessonStartHour = 10f;

        public float MorningLessonEndHour = 12.5f;

        public float AfternoonLessonStartHour = 13.5f;

        public float AfternoonLessonEndHour = 15.5f;

        /// <summary>Pupils per group lesson.</summary>
        public int LessonGroupSize = 8;

        /// <summary>Skill points a pupil gains per group or private session; no lessons from this many points.</summary>
        public int GroupLessonPoints = 4;

        public int PrivateLessonPoints = 7;

        public int LessonSkillLimit = 40;

        /// <summary>Below this many points a group stays in the garden.</summary>
        public int GardenOnlyBelowPoints = 10;

        /// <summary>Instructor wage per instructor per season day (Tl).</summary>
        public int InstructorWagePerDay = 190;

        public float LessonFinishedMood = 6f;
        public float LessonRefusedMood = 4f;

        /// <summary>The lesson value of <paramref name="type"/> before tolerance.</summary>
        public int LessonValue(LessonType type) => type switch
        {
            LessonType.KidsGroup => KidsGroupLessonValue,
            LessonType.AdultGroup => AdultGroupLessonValue,
            LessonType.Private => PrivateLessonValue,
            _ => 0,
        };

        /// <summary>The wait a visitor with <paramref name="patience"/> accepts without losing mood (minutes).</summary>
        public float AcceptedWaitMinutes(int patience) => AcceptedWaitBaseMinutes + AcceptedWaitPerPatience * patience;

        /// <summary>The queue area's places of a lift of <paramref name="kind"/>.</summary>
        public int QueueAreaPlaces(NetworkLiftKind kind) => kind switch
        {
            NetworkLiftKind.Chair => ChairQueuePlaces > 0 ? ChairQueuePlaces : 60,
            NetworkLiftKind.Detachable => DetachableQueuePlaces > 0 ? DetachableQueuePlaces : 80,
            NetworkLiftKind.Gondola => DetachableQueuePlaces > 0 ? DetachableQueuePlaces : 80,
            NetworkLiftKind.CableCar => 160,
            _ => TowQueuePlaces > 0 ? TowQueuePlaces : 40,
        };

        /// <summary>Two nodes outside the valley are joined by a walk only within this distance (m).</summary>
        public float WalkRadius;

        /// <summary>Most of the sideways spread a skier takes on a slope, as a share of the half width.</summary>
        public float SkiSpread;

        /// <summary>A colour the visitor enjoys weighs this many times as much when choosing a slope.</summary>
        public float EnjoyedColourWeight;

        /// <summary>A visitor with no way on waits this long before counting as stuck (game seconds).</summary>
        public float StuckWaitSeconds;

        // --- pricing ---------------------------------------------------------------------------------------------

        public int RefusalsToWarn;

        public int RefusalWindowDays;

        /// <summary>Visitors a parking lot takes per day (60 cars × 2.5).</summary>
        public int ParkingVisitors;

        /// <summary>The code defaults from the design.</summary>
        public static VisitorTuning CreateDefault() => new VisitorTuning
        {
            GenerateHour = 6f,
            ArrivalShare = 0.12f,
            SaturdayStayFactor = 2.5f,
            WeekdayFactors = new[] { 1.8f, 1f, 1f, 1f, 1f, 1f, 2f },
            GroupSizeWeights = new[] { 15f, 35f, 20f, 30f },
            ToleranceMin = 0.85f,
            ToleranceMax = 1.25f,
            StayMinDays = 3,
            StaySpanDays = 11,
            StayArrivalFromHour = 10f,
            StayArrivalToHour = 20f,
            Catchment = 300f,
            DayArrivalFromHour = 8f,
            DayArrivalToHour = 10f,
            DayLeaveFromHour = 16f,
            DayLeaveToHour = 18f,
            GuaranteeDays = 7,
            NewResortBoostStart = 3f,
            LiftOpenHour = 8.5f,
            GoOutLatestHour = 11f,
            HomewardHour = 16f,
            LateArrivalHour = 16f,
            StuckReturnHour = 18f,
            NightHour = 21f,
            DepartureHour = 7f,
            EveningVenueChance = 0.6f,
            ShopChanceStay = 0.3f,
            ShopChanceDay = 0.15f,
            ShopMinMinutes = 15f,
            ShopMaxMinutes = 30f,
            ShopCloseHour = 19f,
            SaleChance = 0.6f,
            SaleMinTaler = 10,
            SaleMaxTaler = 80,
            ShopMargin = 0.25f,
            EveningVenuesMin = 1,
            EveningVenuesMax = 2,
            VenueMinMinutes = 45f,
            VenueMaxMinutes = 120f,
            WalkSpeed = 1.2f,
            GlideSpeed = 4f,
            SkiSpeeds = new[] { 4f, 6f, 8f, 10f, 12f },
            RideSpeed = 3f,
            DefaultLiftCapacity = 600f,
            WalkRadius = 300f,
            SkiSpread = 0.7f,
            EnjoyedColourWeight = 2f,
            StuckWaitSeconds = 300f,
            RefusalsToWarn = 3,
            RefusalWindowDays = 7,
            ParkingVisitors = 150,
        };

        public VisitorTuning Clone()
        {
            var copy = (VisitorTuning)MemberwiseClone();
            copy.WeekdayFactors = (float[])WeekdayFactors?.Clone();
            copy.GroupSizeWeights = (float[])GroupSizeWeights?.Clone();
            copy.SkiSpeeds = (float[])SkiSpeeds?.Clone();
            return copy;
        }

        /// <summary>The day-visitor factor of a weekday.</summary>
        public float WeekdayFactor(DayOfWeek day) => WeekdayFactors != null && WeekdayFactors.Length == 7 ? WeekdayFactors[(int)day] : 1f;

        public float SkiSpeed(VisitorSkill skill)
        {
            var i = (int)skill;
            return SkiSpeeds != null && i < SkiSpeeds.Length ? SkiSpeeds[i] : 6f;
        }
    }
}
