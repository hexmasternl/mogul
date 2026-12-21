using System;
using Mogul.Simulation.Economy.ResortValue;
using Unity.Mathematics;

namespace Mogul.Simulation.Visitors
{
    /// <summary>
    /// Mood, thoughts and spending (game-play-visitor-inspect). Mood changes only here, on simulation events, by the
    /// tuning's amounts; every event writes a thought. Nothing here reads randomness or changes behaviour, reputation
    /// or arrivals, so the existing simulation keeps its exact course.
    /// </summary>
    public sealed partial class VisitorSystem
    {
        /// <summary>The thoughts of the last 24 game hours by kind and place (the What visitors say panel).</summary>
        [Mogul.Simulation.Saving.NotSaved("Rebuilt from the visitors' saved thoughts on loading.")]
        public ThoughtFeed Feed { get; } = new ThoughtFeed();

        [Mogul.Simulation.Saving.NotSaved("Lifts that boarded at the last update, to see one stop; rebuilt every step.")]
        private readonly System.Collections.Generic.HashSet<int> _boardingLifts = new System.Collections.Generic.HashSet<int>();

        [Mogul.Simulation.Saving.NotSaved("Set once the boarding lifts were first seen, so a load does not count lifts already stopped as stopping.")]
        private bool _boardingSeen;

        /// <summary>Changes a visitor's mood by <paramref name="delta"/> (clamped 0–100) and writes a thought.</summary>
        public void Think(Visitor v, long time, ThoughtKind kind, ThoughtSubjectKind subjectKind, long subjectId, int value, bool positive, float delta)
        {
            v.Mood = VisitorMood.Clamp(v.Mood + delta);
            var thought = new Thought(time, kind, subjectKind, subjectId, value, positive);
            v.Thoughts.Add(thought);
            Feed.Record(v.Id, thought);
            v.Tally.Add(kind, delta, subjectKind, subjectId);
        }

        /// <summary>Raised with every day rating (0–100) a visitor gives; the session records it for tonight's reputation update.</summary>
        public event Action<double> DayRated;

        /// <summary>
        /// The end of a visitor's day (visitor-ratings "Day rating", design §1): going home, going to their accommodation for
        /// the night or leaving early. Their mood becomes today's day rating, at most once per day; false when today is rated.
        /// </summary>
        public bool EndDay(Visitor v, long now)
        {
            var day = DayOf(now);
            if (v == null || v.LastRatedDay == day)
            {
                return false;
            }

            v.LastRatedDay = day;
            var rating = VisitorRatings.DayRating(v.Mood);
            v.DayRatings.Add(rating);
            DayRated?.Invoke(rating);
            return true;
        }

        /// <summary>
        /// A group leaves the resort for good (day visitors going home, a stay ending): day visitors end their day here (a
        /// stay guest's last day was rated the night before).
        /// </summary>
        private void LeaveResort(VisitorGroup group, long now)
        {
            if (group == null || !group.HasArrived)
            {
                return;
            }

            var members = new System.Collections.Generic.List<Visitor>(group.Members.Count);
            foreach (var id in group.Members)
            {
                var v = Registry.Find(id);
                if (v == null)
                {
                    continue;
                }

                members.Add(v);
                if (group.Kind == VisitorKind.DayVisitor)
                {
                    EndDay(v, now);
                }
            }

            Reviews.Add(Mogul.Simulation.Visitors.Reviews.ReviewWriter.Write(group, members, ReviewTemplates, SubjectName, now));
        }

        /// <summary>The reviews of the groups that left (guest-reviews), newest last; the latest 200.</summary>
        public Mogul.Simulation.Visitors.Reviews.ReviewFeed Reviews { get; } = new Mogul.Simulation.Visitors.Reviews.ReviewFeed();

        /// <summary>The review sentences (code defaults; the runner maps the designer asset onto it).</summary>
        [Mogul.Simulation.Saving.NotSaved("Design text from the ReviewTemplates asset, not player state.")]
        public Mogul.Simulation.Visitors.Reviews.ReviewTemplates ReviewTemplates { get; set; } = Mogul.Simulation.Visitors.Reviews.ReviewTemplates.CreateDefault();

        /// <summary>A place was removed (demolished): visit tallies that name it keep their sums but no longer name it.</summary>
        public void RemovePlace(ThoughtSubjectKind kind, long id)
        {
            foreach (var v in Registry.All)
            {
                v.Tally.RemovePlace(kind, id);
            }
        }

        /// <summary>The current name of a thought's place ("Dorfbahn"); a place that is gone reads "a place that is gone".</summary>
        public string SubjectName(ThoughtSubjectKind kind, long id)
        {
            switch (kind)
            {
                case ThoughtSubjectKind.Lift:
                    return _network.Lifts.TryGetValue((int)id, out var lift) && !string.IsNullOrEmpty(lift.Name) ? lift.Name : "the lift";
                case ThoughtSubjectKind.Slope:
                    return "Slope " + id;
                case ThoughtSubjectKind.StuckPlace:
                {
                    var node = NodeByKey(id);
                    return node == null ? "somewhere" : StuckPlaceName(node);
                }

                case ThoughtSubjectKind.None:
                    return string.Empty;
                default:
                {
                    var node = _network.Node(_network.Place(PlaceKindOf(kind), (int)id));
                    return node == null || string.IsNullOrEmpty(node.Name) ? "a building" : node.Name;
                }
            }
        }

        /// <summary>Where a thought's place is on the map (a lift's base station, a slope's start, a building), for Show me.</summary>
        public float2? SubjectPosition(ThoughtSubjectKind kind, long id)
        {
            switch (kind)
            {
                case ThoughtSubjectKind.Lift:
                    return _network.Lifts.TryGetValue((int)id, out var lift) ? lift.Entrance : (float2?)null;
                case ThoughtSubjectKind.Slope:
                    return _network.Slopes.TryGetValue((int)id, out var slope) && slope.CentreLine.Count > 0 ? slope.CentreLine[0] : (float2?)null;
                case ThoughtSubjectKind.StuckPlace:
                    return NodeByKey(id)?.Position;
                case ThoughtSubjectKind.None:
                    return null;
                default:
                    return _network.Node(_network.Place(PlaceKindOf(kind), (int)id))?.Position;
            }
        }

        /// <summary>The sentence of a thought with its place named as it is called now (visitor-mood "Renamed lift").</summary>
        public string Text(in Thought thought) => ThoughtKinds.Sentence(thought.Kind, thought.Value, SubjectName(thought.SubjectKind, thought.SubjectId));

        public static ThoughtSubjectKind SubjectOf(VisitorHomeKind kind) => kind switch
        {
            VisitorHomeKind.Hotel => ThoughtSubjectKind.Hotel,
            VisitorHomeKind.Lodging => ThoughtSubjectKind.Lodging,
            VisitorHomeKind.ParkingLot => ThoughtSubjectKind.ParkingLot,
            _ => ThoughtSubjectKind.Apartment,
        };

        private static NetworkPlaceKind PlaceKindOf(ThoughtSubjectKind kind) => kind switch
        {
            ThoughtSubjectKind.Hotel => NetworkPlaceKind.Hotel,
            ThoughtSubjectKind.Lodging => NetworkPlaceKind.Lodging,
            ThoughtSubjectKind.Venue => NetworkPlaceKind.Venue,
            ThoughtSubjectKind.ParkingLot => NetworkPlaceKind.ParkingLot,
            _ => NetworkPlaceKind.Apartment,
        };

        private NetworkNode NodeByKey(long key)
        {
            foreach (var node in _network.Nodes)
            {
                if (KeyOf(node) == key)
                {
                    return node;
                }
            }

            return null;
        }

        // --- events ------------------------------------------------------------------------------------------------

        /// <summary>A visitor boarded lift <paramref name="liftId"/> after <paramref name="waitSeconds"/> in its queue.</summary>
        private void OnBoarded(Visitor v, int liftId, double waitSeconds, long now)
        {
            var minutes = waitSeconds / 60.0;
            var accepted = Tuning.AcceptedWaitMinutes(v.Patience);
            if (minutes > accepted)
            {
                var loss = math.min(Tuning.LongWaitMoodMax, Tuning.LongWaitMoodBase + ((float)minutes - accepted) / Tuning.LongWaitMinutesPerPoint);
                Think(v, now, ThoughtKind.LongWait, ThoughtSubjectKind.Lift, liftId, (int)Math.Round(minutes), false, -loss);
            }
            else if (minutes <= Tuning.ShortWaitMinutes && !HadToday(v, ThoughtKind.ShortWait, ThoughtSubjectKind.Lift, liftId, now))
            {
                Think(v, now, ThoughtKind.ShortWait, ThoughtSubjectKind.Lift, liftId, (int)Math.Round(minutes), true, Tuning.ShortWaitMood);
            }
        }

        private bool HadToday(Visitor v, ThoughtKind kind, ThoughtSubjectKind subjectKind, long subjectId, long now)
        {
            var day = DayOf(now);
            foreach (var t in v.Thoughts.Items)
            {
                if (t.Kind == kind && t.SubjectKind == subjectKind && t.SubjectId == subjectId && DayOf(t.Time) == day)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>A visitor finished a run on slope <paramref name="slopeId"/> of <paramref name="colour"/>.</summary>
        private void OnRunFinished(Visitor v, int slopeId, PisteColour colour, long now)
        {
            RunFinished?.Invoke(v.Id);
            SlopeRunFinished?.Invoke(slopeId);
            if (VisitorSkills.Enjoys(v.Skill, colour))
            {
                Think(v, now, ThoughtKind.GoodRun, ThoughtSubjectKind.Slope, slopeId, 0, true, Tuning.GoodRunMood);
            }
            else if (VisitorSkills.CanSki(v.Skill, colour))
            {
                Think(v, now, ThoughtKind.EasyRun, ThoughtSubjectKind.Slope, slopeId, 0, false, -Tuning.DullRunMood);
            }

            // A run above their skill writes nothing more: they complained it was too difficult (stuck-routing design §6).
        }

        /// <summary>
        /// A visitor skis slope <paramref name="slopeId"/> above their skill (game-play-visitor-stuck-routing design §6): a
        /// "too difficult" thought and its mood drop, once per slope within the thoughts' merge window.
        /// </summary>
        private void ComplainTooDifficult(Visitor v, int slopeId, long now)
        {
            foreach (var t in v.Thoughts.Items)
            {
                if (t.Kind == ThoughtKind.TooDifficult && t.SubjectKind == ThoughtSubjectKind.Slope && t.SubjectId == slopeId
                    && now - t.Time <= VisitorThoughts.MergeSeconds)
                {
                    return;
                }
            }

            Think(v, now, ThoughtKind.TooDifficult, ThoughtSubjectKind.Slope, slopeId, 0, false, -Tuning.TooDifficultMood);
        }

        private void OnStuck(Visitor v, NetworkNode node, long now) =>
            Think(v, now, ThoughtKind.Stuck, ThoughtSubjectKind.StuckPlace, KeyOf(node), 0, false, -Tuning.StuckMood);

        private void OnVenueLeft(Visitor v, long now)
        {
            if (v.VenueId >= 0)
            {
                Think(v, now, ThoughtKind.Venue, ThoughtSubjectKind.Venue, v.VenueId, 0, true, Tuning.VenueMood);
            }
        }

        /// <summary>A group reached its accommodation: nice when the price it accepted is at most the value, pricey when above.</summary>
        private void OnArrived(IVisitorWorld world, VisitorGroup group, long now)
        {
            if (group.Kind != VisitorKind.StayGuest)
            {
                return;
            }

            var value = 0.0;
            foreach (var home in world.Accommodations)
            {
                if (home.Kind == group.HomeKind && home.Id == group.HomeId)
                {
                    value = home.NightlyValue;
                    break;
                }
            }

            var nice = group.NightlyPriceTaler <= value;
            var subject = SubjectOf(group.HomeKind);
            foreach (var id in group.Members)
            {
                var v = Registry.Find(id);
                Think(v, now, nice ? ThoughtKind.ArrivalNice : ThoughtKind.ArrivalPricey, subject, group.HomeId, 0, nice,
                    nice ? Tuning.ArrivalMood : -Tuning.ArrivalMood);
            }
        }

        /// <summary>The lift stopped running (breakdown or switched off) while visitors queued for it or rode it.</summary>
        private void OnLiftStopped(int liftId, bool riders, long now)
        {
            if (Queues.TryGetValue(liftId, out var queue))
            {
                foreach (var id in queue)
                {
                    var v = Registry.Find(id);
                    if (v != null)
                    {
                        Think(v, now, ThoughtKind.LiftStoppedQueueing, ThoughtSubjectKind.Lift, liftId, 0, false, -Tuning.LiftStoppedMood);
                    }
                }
            }

            if (!riders)
            {
                return;
            }

            foreach (var v in Registry.All)
            {
                if (v.State == VisitorState.Riding && v.LiftId == liftId)
                {
                    Think(v, now, ThoughtKind.LiftStoppedRiding, ThoughtSubjectKind.Lift, liftId, 0, false, -Tuning.LiftStoppedMood);
                }
            }
        }

        /// <summary>Compares the lifts that board now with the last update: a lift that stopped during the day hits its queue and riders.</summary>
        private void NoteBoardingLifts(System.Collections.Generic.List<int> boardingNow, long now)
        {
            var open = HourOf(now) >= Tuning.LiftHours.OpenHour;
            if (_boardingSeen && open)
            {
                foreach (var id in _liftIds)
                {
                    if (_boardingLifts.Contains(id) && !boardingNow.Contains(id) && !IsLiftClosed(id) && !IsClosedForHours(id) && _network.Lifts.ContainsKey(id))
                    {
                        OnLiftStopped(id, true, now);
                    }
                }
            }

            _boardingLifts.Clear();
            foreach (var id in boardingNow)
            {
                _boardingLifts.Add(id);
            }

            _boardingSeen = true;
        }

        // --- spending ----------------------------------------------------------------------------------------------

        /// <summary>Books <paramref name="taler"/> on a visitor's spending today and this stay.</summary>
        private static void Spend(Visitor v, long taler)
        {
            if (taler > 0)
            {
                v.SpentToday += taler;
                v.SpentStay += taler;
            }
        }

        /// <summary>A visitor gave up queueing for a lift pass (game-play-guest-amenities).</summary>
        private void OnGaveUpPass(Visitor v, long now) =>
            Think(v, now, ThoughtKind.PassQueueGaveUp, ThoughtSubjectKind.None, 0, 0, false, -AmenityTuning.GaveUpPassMood);

        /// <summary>A visitor's comfort ran out with no toilet reached: they end their ski day.</summary>
        private void OnComfortRanOut(Visitor v, long now) =>
            Think(v, now, ThoughtKind.NoToilet, ThoughtSubjectKind.None, 0, 0, false, -AmenityTuning.NoToiletMood);

        /// <summary>A visitor rented a locker.</summary>
        private void OnLockerRented(Visitor v, long now) =>
            Think(v, now, ThoughtKind.LockerHandy, ThoughtSubjectKind.None, 0, 0, true, AmenityTuning.LockerMood);

        /// <summary>The night (21:00): a stay guest's mood moves halfway back to its start and today's spending starts over.</summary>
        private void NightMood()
        {
            foreach (var v in Registry.All)
            {
                v.SpentToday = 0;
                if (v.Kind == VisitorKind.StayGuest)
                {
                    v.Mood = VisitorMood.Overnight(v.Mood);
                }
            }
        }
    }
}
