using System;
using System.Collections.Generic;
using Mogul.Simulation.Visitors.Appearance;
using Unity.Mathematics;

namespace Mogul.Simulation.Visitors
{
    /// <summary>
    /// One visitor (game-play-visitor-spawning design §1): who they are, where they sleep or park, their stay and
    /// passes, and their agent state and place in the resort network. A small class rather than a struct so the
    /// agent code can update it in place; the registry keeps them in an id-indexed array.
    /// </summary>
    public sealed class Visitor
    {
        public int Id { get; internal set; }

        public VisitorKind Kind;
        public int GroupId;
        public VisitorSex Sex;
        public VisitorSport Sport;
        public VisitorSkill Skill;

        /// <summary>
        /// Skill points 0–100 behind <see cref="Skill"/> (game-play-ski-school-lessons design §1). Change them with
        /// <see cref="SetSkillPoints"/>, which keeps the level in step; the level stays a field for the hot routing code.
        /// </summary>
        public byte SkillPoints;

        /// <summary>Sets the skill points (clamped to 0–100) and the level that follows from them.</summary>
        public void SetSkillPoints(int points)
        {
            SkillPoints = (byte)Math.Max(0, Math.Min(VisitorSkills.MaxPoints, points));
            Skill = VisitorSkills.LevelOf(SkillPoints);
        }

        // --- lessons (game-play-ski-school-lessons) --------------------------------------------------------------

        /// <summary>The lesson the visitor wants; drawn at arrival.</summary>
        public LessonType Lesson;

        /// <summary>The visitor refused a lesson price: no more lessons this stay.</summary>
        public bool LessonsRefused;

        /// <summary>The day index of the visitor's booked lesson (one a day); −1: none.</summary>
        public long LessonDay = -1;

        /// <summary>The day the visitor found the school full (they may book again the next day); −1: none.</summary>
        public long LessonFullDay = -1;

        /// <summary>The school of the booked lesson, its slot (0 morning, 1 afternoon) and the visitor's lesson phase.</summary>
        public int LessonSchool = -1;

        public byte LessonSlot;

        public LessonPhase LessonPhase;

        /// <summary>The seed the appearance is made from (with sex, sport and rental), so only the seed is saved.</summary>
        public ulong AppearanceSeed;

        public bool Rental;

        public VisitorHomeKind HomeKind;
        public int HomeId;

        /// <summary>The day index (GameCalendar.DayIndexAt) the stay began, and its length in days.</summary>
        public long StayStartDay;

        public int StayDays;

        /// <summary>Days of each pass bought (1, 3, 5 or 7) and what they cost in total at the time.</summary>
        public int[] Passes = Array.Empty<int>();

        public long PassesPaidTaler;

        // --- agent -----------------------------------------------------------------------------------------------

        public VisitorState State;

        /// <summary>Map position (x, z) now and one step ago (for drawing between steps).</summary>
        public float2 Position;

        public float2 PreviousPosition;

        /// <summary>The node the visitor is at or heading to, the edge being travelled (−1: none) and the metres along it.</summary>
        public int Node = -1;

        public int Edge = -1;

        public float Along;

        /// <summary>
        /// While riding (game-play-real-time-motion design §2): the lift and the index of the carrier on its ring the
        /// visitor sits on. <see cref="Carrier"/> is −1 when not on a carrier (and for a rider from an older save until
        /// the first step puts them on one).
        /// </summary>
        public int LiftId = -1;

        public int Carrier = -1;

        /// <summary>Sideways offset on a slope as a share of its half width (−1 … 1).</summary>
        public float Offset;

        /// <summary>The walk target while walking off the network (home, a venue): its position.</summary>
        public float2 WalkTarget;

        /// <summary>What the walk leads to: 0 network node, 1 home, 2 venue.</summary>
        public byte WalkPurpose;

        /// <summary>The planned edges still to travel (homeward route), front first.</summary>
        public List<int> Route = new List<int>();

        /// <summary>Game time (seconds) until which the visitor waits (in a venue, at home, before retrying).</summary>
        public double WaitUntil;

        /// <summary>The motion clock (<see cref="VisitorSystem.MotionSeconds"/>) when the visitor joined their lift queue (game-play-lift-queues).</summary>
        public double QueuedAt;

        /// <summary>Game time the visitor ran out of ways on (stuck after the tuning's wait); NaN when not waiting.</summary>
        public double NoWaySince = double.NaN;

        /// <summary>Venues still to visit this evening.</summary>
        public int VenuesLeft;

        /// <summary>The venue the visitor is in or walking to (−1: none).</summary>
        public int VenueId = -1;

        /// <summary>
        /// Why the visitor is at or heading to <see cref="VenueId"/> (game-play-food-drink-catalogue-expansion): 0 an
        /// evening out, 1 a day visitor's stop before driving off, 2 a mountain lunch stop, 3 a slopeside party.
        /// </summary>
        public byte VenueStop;

        /// <summary>Venues visited today (the first evening stop prefers a restaurant).</summary>
        public byte VenueVisitsToday;

        /// <summary>The last day the visitor stopped for lunch on the mountain; −1: none.</summary>
        public long LunchDay = -1;

        /// <summary>The slope the visitor left for a lunch stop or a party (they ski on from it); −1: none.</summary>
        public int StopSlopeId = -1;

        /// <summary>The retail building the visitor is walking to, waiting in or inside; −1 when none (game-play-ski-rental-and-shop).</summary>
        public int RetailId = -1;

        /// <summary>At the retail building: 1 in the rental line, 2 being fitted, 3 shopping.</summary>
        public byte RetailPhase;

        /// <summary>When the visitor joined the rental line (game seconds).</summary>
        public double RetailSince;

        /// <summary>The last ski day the visitor has rented gear for, or decided to go without for the stay; −1: none.</summary>
        public long RentedUntilDay = -1;

        /// <summary>The day the visitor left a rental line without gear (they try again the next morning); −1: none.</summary>
        public long WentWithoutDay = -1;

        /// <summary>The last day the visitor decided about a shop visit (at most one per day); −1: none.</summary>
        public long ShopDay = -1;

        /// <summary>The sale rolled on entering a shop (Tl; 0: buys nothing), booked on leaving.</summary>
        public int ShopSale;

        // --- guest amenities (game-play-guest-amenities) -----------------------------------------------------------

        /// <summary>The last day the visitor's passes cover; −1: none (they buy at a sales point before their first lift).</summary>
        public long PassUntilDay = -1;

        /// <summary>The day the visitor gave up queueing for a pass (no skiing that day); −1: none.</summary>
        public long WentWithoutPassDay = -1;

        /// <summary>A local season-pass holder (game-play-lift-pass-types-periods design §4): never buys a pass.</summary>
        public bool IsSeasonHolder;

        /// <summary>The sales point the visitor walks to or waits at.</summary>
        public Mogul.Simulation.Structures.StructureRef SalesPoint;

        /// <summary>0 none, 1 walking to the sales point, 2 in its line.</summary>
        public byte SalesPhase;

        /// <summary>When the visitor joined the pass line (game seconds).</summary>
        public double SalesSince;

        /// <summary>Comfort 0–100: 100 when going out, falling while out; met by a toilet.</summary>
        public float Comfort = 100f;

        /// <summary>Comfort lost per game hour out (9–15, drawn once per visitor).</summary>
        public float ComfortDropPerHour;

        /// <summary>The toilet the visitor walks to or uses: a toilet block or a venue.</summary>
        public Mogul.Simulation.Structures.StructureRef ToiletAt;

        /// <summary>0 none, 1 walking to the toilet, 2 in its line, 3 inside.</summary>
        public byte ToiletPhase;

        /// <summary>When the visitor joined the toilet line (game seconds).</summary>
        public double ToiletSince;

        /// <summary>The day the visitor ended their ski day early at comfort 0 (they head home); −1: none.</summary>
        public long DayEndedDay = -1;

        /// <summary>The locker room the visitor holds a locker in; −1: none.</summary>
        public int LockerRoom = -1;

        /// <summary>The last day the visitor decided about a locker (rented or refused); −1: none.</summary>
        public long LockerDay = -1;

        // --- mood (game-play-visitor-inspect) --------------------------------------------------------------------

        /// <summary>Mood 0–100 (<see cref="VisitorMood"/>); written only by simulation events.</summary>
        public float Mood = VisitorMood.DayStart;

        /// <summary>Patience 0–100; the accepted lift wait is <see cref="VisitorTuning.AcceptedWaitMinutes"/> of it.</summary>
        public byte Patience = 50;

        /// <summary>The five latest thoughts.</summary>
        public VisitorThoughts Thoughts = new VisitorThoughts();

        /// <summary>Taler spent today and this stay (this visitor's share of nights and passes, their own venue and shop spending).</summary>
        public long SpentToday;

        public long SpentStay;

        // --- ratings (game-play-guest-reviews) -------------------------------------------------------------------

        /// <summary>The day ratings (0–100, the mood at the end of each day) of this visit, oldest first.</summary>
        public List<float> DayRatings = new List<float>();

        /// <summary>The day index of the latest day rating, so a day is rated at most once; −1: none.</summary>
        public long LastRatedDay = -1;

        /// <summary>Per topic the mood gained and lost this visit and where (visitor-ratings "Visit tally").</summary>
        public VisitTally Tally = new VisitTally();

        /// <summary>The visit rating so far: the mean of <see cref="DayRatings"/> (0 without any).</summary>
        public double VisitRating => VisitorRatings.VisitRating(DayRatings);

        /// <summary>The visitor's injury (game-play-ski-patrol-rescue design §3); a minor one lasts the day, a moderate one the stay.</summary>
        public InjurySeverity Injury;

        /// <summary>The injury rolled for the current run, not yet reached; None when the run is safe.</summary>
        public InjurySeverity PendingInjury;

        /// <summary>Where along the current run the pending injury happens (m along the slope); −1: none.</summary>
        public float InjuryAt = -1f;

        /// <summary>The slope a moderately injured visitor lies on; −1: none.</summary>
        public int InjurySlopeId = -1;

        /// <summary>The medical centre the visitor walks to or is treated in; −1: none.</summary>
        public int ClinicId = -1;

        /// <summary>The calendar game second the treatment ends (InTreatment).</summary>
        public double TreatmentUntil;

        /// <summary>The display name, such as "Lena K." (from sex and appearance seed).</summary>
        public string Name => VisitorNames.NameOf(Sex, AppearanceSeed);

        public VisitorMoodBand MoodBand => VisitorMood.BandOf(Mood);

        public VisitorAppearance Appearance => VisitorAppearanceGenerator.Create(Sex, Sport, Rental, AppearanceSeed);

        public bool IsOutside => State == VisitorState.Walking || State == VisitorState.Queueing || State == VisitorState.Riding
                                 || State == VisitorState.Skiing || State == VisitorState.Stuck || State == VisitorState.Leaving || State == VisitorState.InLesson
                                 || State == VisitorState.AtBusStop;
    }

    /// <summary>A group that arrives, stays and leaves together, sharing home, stay and plan (design §1).</summary>
    public sealed class VisitorGroup
    {
        public int Id { get; internal set; }

        public VisitorKind Kind;
        public VisitorHomeKind HomeKind;
        public int HomeId;
        public long StayStartDay;
        public int StayDays;

        /// <summary>Game time the group appears (seconds since the epoch).</summary>
        public double ArriveAt;

        /// <summary>Game time the group goes out today (stay guests) — NaN when it stays in.</summary>
        public double GoOutAt = double.NaN;

        /// <summary>Game time day visitors head back to their lot.</summary>
        public double LeaveAt = double.NaN;

        /// <summary>The nightly price per guest the group accepted.</summary>
        public int NightlyPriceTaler;

        /// <summary>
        /// The group's budget (visitor-arrivals "Every group has a budget"): a stay group's from its accommodation's
        /// budget mix, standard for day visitors. Null only on a group made by hand before it is filled in.
        /// </summary>
        public Mogul.Simulation.Economy.ResortValue.VisitorBudget? Budget;

        public float Tolerance;

        public List<int> Members = new List<int>();

        public bool HasArrived;

        /// <summary>The last day index the group's evening (venue) plan was drawn for.</summary>
        public long EveningPlannedDay = -1;

        /// <summary>The last day a day group decided about a venue stop before driving off; −1: none.</summary>
        public long VenueStopDay = -1;

        /// <summary>The last day index the group's morning plan was drawn for.</summary>
        public long MorningPlannedDay = -1;

        /// <summary>A member was moderately injured: the stay ends early, the next morning (medical-treatment "Going home after treatment").</summary>
        public bool EndsStayEarly;

        /// <summary>The day index the stay ends on (the departure morning).</summary>
        public long DepartureDay => StayStartDay + StayDays;
    }

    /// <summary>
    /// The visitors and groups in the resort (design §1): id-indexed arrays with free lists, so ids are stable while a
    /// visitor exists and are reused after removal. Iteration is in id order, which keeps the simulation deterministic.
    /// </summary>
    public sealed class VisitorRegistry
    {
        private readonly List<Visitor> _visitors = new List<Visitor> { null };
        private readonly List<VisitorGroup> _groups = new List<VisitorGroup> { null };
        private readonly SortedSet<int> _freeVisitors = new SortedSet<int>();
        private readonly SortedSet<int> _freeGroups = new SortedSet<int>();

        public int Count { get; private set; }

        public int GroupCount { get; private set; }

        /// <summary>The highest id slot in use plus one (for loops and saving).</summary>
        public int Capacity => _visitors.Count;

        public int GroupCapacity => _groups.Count;

        public event Action Changed;

        /// <summary>The visitors present in the resort now: every visitor that has arrived (not Expected). Allocates nothing.</summary>
        public int CountPresent()
        {
            var n = 0;
            for (var i = 1; i < _visitors.Count; i++)
            {
                var v = _visitors[i];
                if (v != null && v.Id == i && v.State != VisitorState.Expected)
                {
                    n++;
                }
            }

            return n;
        }

        /// <summary>
        /// The visitors on the slopes now (game-ui-hud-updates design §1): skiing, queueing for a lift, riding a lift,
        /// or in a ski school lesson on the snow. Allocates nothing.
        /// </summary>
        public int CountOnSlopes()
        {
            var n = 0;
            for (var i = 1; i < _visitors.Count; i++)
            {
                var v = _visitors[i];
                if (v != null && v.Id == i && IsOnSlopes(v.State))
                {
                    n++;
                }
            }

            return n;
        }

        /// <summary>Whether <paramref name="state"/> counts as being on the slopes for the HUD's Slopes figure.</summary>
        public static bool IsOnSlopes(VisitorState state) =>
            state == VisitorState.Skiing || state == VisitorState.Queueing || state == VisitorState.Riding || state == VisitorState.InLesson;

        public Visitor Find(int id) => id > 0 && id < _visitors.Count ? _visitors[id] : null;

        public VisitorGroup FindGroup(int id) => id > 0 && id < _groups.Count ? _groups[id] : null;

        /// <summary>Every visitor in id order.</summary>
        public IEnumerable<Visitor> All
        {
            get
            {
                for (var i = 1; i < _visitors.Count; i++)
                {
                    if (_visitors[i] != null)
                    {
                        yield return _visitors[i];
                    }
                }
            }
        }

        public IEnumerable<VisitorGroup> Groups
        {
            get
            {
                for (var i = 1; i < _groups.Count; i++)
                {
                    if (_groups[i] != null)
                    {
                        yield return _groups[i];
                    }
                }
            }
        }

        /// <summary>Adds a group, giving it the lowest free id.</summary>
        public VisitorGroup AddGroup(VisitorGroup group)
        {
            group.Id = Take(_groups, _freeGroups, group);
            GroupCount++;
            return group;
        }

        /// <summary>Adds a visitor to <paramref name="group"/>, sharing its home and stay, with the lowest free id.</summary>
        public Visitor AddMember(VisitorGroup group, Visitor visitor)
        {
            visitor.Id = Take(_visitors, _freeVisitors, visitor);
            visitor.GroupId = group.Id;
            visitor.Kind = group.Kind;
            visitor.HomeKind = group.HomeKind;
            visitor.HomeId = group.HomeId;
            visitor.StayStartDay = group.StayStartDay;
            visitor.StayDays = group.StayDays;
            visitor.Mood = VisitorMood.Start(group.Kind);
            visitor.Patience = VisitorNames.PatienceOf(visitor.AppearanceSeed);
            visitor.SkillPoints = VisitorSkills.PointsFor(visitor.Skill, visitor.AppearanceSeed);
            group.Members.Add(visitor.Id);
            Count++;
            Changed?.Invoke();
            return visitor;
        }

        /// <summary>Removes a group and all its members; their ids become free.</summary>
        public void RemoveGroup(int groupId)
        {
            var group = FindGroup(groupId);
            if (group == null)
            {
                return;
            }

            foreach (var id in group.Members)
            {
                if (Find(id) != null)
                {
                    _visitors[id] = null;
                    _freeVisitors.Add(id);
                    Count--;
                }
            }

            _groups[groupId] = null;
            _freeGroups.Add(groupId);
            GroupCount--;
            Changed?.Invoke();
        }

        /// <summary>Puts a saved visitor back under its own id.</summary>
        internal void Restore(Visitor visitor, int id)
        {
            Place(_visitors, _freeVisitors, visitor, id);
            visitor.Id = id;
            Count++;
        }

        internal void RestoreGroup(VisitorGroup group, int id)
        {
            Place(_groups, _freeGroups, group, id);
            group.Id = id;
            GroupCount++;
        }

        internal void Clear()
        {
            _visitors.Clear();
            _visitors.Add(null);
            _groups.Clear();
            _groups.Add(null);
            _freeVisitors.Clear();
            _freeGroups.Clear();
            Count = 0;
            GroupCount = 0;
            Changed?.Invoke();
        }

        private static int Take<T>(List<T> slots, SortedSet<int> free, T item) where T : class
        {
            if (free.Count > 0)
            {
                var id = free.Min;
                free.Remove(id);
                slots[id] = item;
                return id;
            }

            slots.Add(item);
            return slots.Count - 1;
        }

        private static void Place<T>(List<T> slots, SortedSet<int> free, T item, int id) where T : class
        {
            while (slots.Count <= id)
            {
                free.Add(slots.Count);
                slots.Add(null);
            }

            free.Remove(id);
            slots[id] = item;
        }
    }
}
