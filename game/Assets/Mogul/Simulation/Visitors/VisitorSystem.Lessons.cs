using System;
using System.Collections.Generic;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Structures;
using Unity.Mathematics;

namespace Mogul.Simulation.Visitors
{
    /// <summary>
    /// Ski school lessons (game-play-ski-school-lessons): the morning booking at the nearest school, the price check,
    /// sessions with instructor-led groups in the garden and on an easy lift-and-slope loop, skill points, instructor
    /// wages and the lesson figures and warnings.
    /// </summary>
    public sealed partial class VisitorSystem
    {
        private const byte ToSchool = 6;
        private const byte ToGarden = 7;

        /// <summary>One lap of the garden figure (game seconds): up the conveyor and skiing down.</summary>
        public const float GardenLapSeconds = 240f;

        /// <summary>The gap between two figures of a group in the garden, as a share of a lap.</summary>
        public const float GardenSpacing = 0.025f;

        private readonly List<LessonSession> _sessions = new List<LessonSession>();
        private readonly SortedDictionary<int, LessonDayFigures> _lessonFigures = new SortedDictionary<int, LessonDayFigures>();

        /// <summary>The day the sessions and figures belong to and wages were paid up to (wages are paid for days before it).</summary>
        private long _lessonDay = -1;

        /// <summary>The lesson prices for every ski school (design §2).</summary>
        public LessonPrices LessonPrices { get; } = new LessonPrices();

        /// <summary>The lesson warnings' records (design §7).</summary>
        public LessonWarnings LessonWarnings { get; } = new LessonWarnings();

        /// <summary>Today's sessions of every school.</summary>
        public IReadOnlyList<LessonSession> LessonSessions => _sessions;

        /// <summary>Raised when a lesson visitor refuses (school id, visitor id, reason).</summary>
        public event Action<int, int, LessonRefusal> LessonRefused;

        /// <summary>Raised when a visitor books a lesson (school id, visitor id, price paid).</summary>
        public event Action<int, int, int> LessonBooked;

        /// <summary>Raised when a pupil's session ends (visitor id, skill points gained).</summary>
        public event Action<int, int> LessonFinished;

        /// <summary>Today's figures of school <paramref name="schoolId"/> (zeros when nothing happened).</summary>
        public LessonDayFigures LessonFiguresOf(int schoolId) =>
            _lessonFigures.TryGetValue(schoolId, out var f) ? f : new LessonDayFigures();

        /// <summary>The session of school <paramref name="schoolId"/> in <paramref name="slot"/> today, or null.</summary>
        public LessonSession SessionOf(int schoolId, byte slot)
        {
            foreach (var s in _sessions)
            {
                if (s.SchoolId == schoolId && s.Slot == slot)
                {
                    return s;
                }
            }

            return null;
        }

        private LessonDayFigures Figures(int schoolId)
        {
            if (!_lessonFigures.TryGetValue(schoolId, out var f))
            {
                _lessonFigures[schoolId] = f = new LessonDayFigures();
            }

            return f;
        }

        private static IReadOnlyList<LessonSchool> SchoolsOf(IVisitorWorld world) =>
            (world as ILessonWorld)?.SkiSchools ?? Array.Empty<LessonSchool>();

        private static bool TryFindSchool(IVisitorWorld world, int id, out LessonSchool school)
        {
            foreach (var s in SchoolsOf(world))
            {
                if (s.Id == id)
                {
                    school = s;
                    return true;
                }
            }

            school = default;
            return false;
        }

        // --- booking (design §3) ---------------------------------------------------------------------------------

        /// <summary>Whether <paramref name="v"/> goes to a ski school to book today's lesson at <paramref name="t"/>.</summary>
        private bool WantsLesson(Visitor v, long t)
        {
            var day = DayOf(t);
            return v.Lesson != LessonType.None && !v.LessonsRefused && v.SkillPoints < Tuning.LessonSkillLimit
                   && v.LessonDay != day && v.LessonFullDay != day && HourOf(t) < Tuning.AfternoonLessonStartHour;
        }

        /// <summary>Going out (after any rental): walks to the nearest ski school by walking distance to book a lesson.</summary>
        private bool TryWalkToSchool(IVisitorWorld world, Visitor v, long t)
        {
            if (!WantsLesson(v, t))
            {
                return false;
            }

            var schools = SchoolsOf(world);
            var best = -1;
            var bestD = float.MaxValue;
            for (var i = 0; i < schools.Count; i++)
            {
                var d = math.distance(v.Position, schools[i].Entrance);
                if (d < bestD - 1e-3f)
                {
                    bestD = d;
                    best = i;
                }
            }

            if (best < 0)
            {
                return false;
            }

            v.LessonSchool = schools[best].Id;
            v.LessonPhase = LessonPhase.ToSchool;
            v.State = VisitorState.Walking;
            v.WalkPurpose = ToSchool;
            v.WalkTarget = schools[best].Entrance;
            v.Node = v.Edge = -1;
            v.Route.Clear();
            return true;
        }

        /// <summary>At the school: the price check, then a place in a session (morning first), payment and waiting (design §3).</summary>
        private void ArriveAtSchool(IVisitorWorld world, Visitor v, long t)
        {
            var day = DayOf(t);
            StartLessonDay(world, t);
            if (!TryFindSchool(world, v.LessonSchool, out var school))
            {
                EndLessonVisit(world, v, t);
                return;
            }

            var group = Registry.FindGroup(v.GroupId);
            var tolerance = group?.Tolerance ?? 1f;
            if (tolerance <= 0f)
            {
                tolerance = 1f;
            }

            var price = LessonPrices[v.Lesson];
            if (price > Tuning.LessonValue(v.Lesson) * tolerance + 1e-4f)
            {
                v.LessonsRefused = true;
                Refuse(world, v, school.Id, LessonRefusal.Price, t);
                return;
            }

            var hour = HourOf(t);
            var placed = false;
            for (byte slot = 0; slot < 2 && !placed; slot++)
            {
                var start = slot == 0 ? Tuning.MorningLessonStartHour : Tuning.AfternoonLessonStartHour;
                if (hour >= start)
                {
                    continue; // the session has started
                }

                placed = TryPlace(school, day, slot, v);
            }

            if (!placed)
            {
                v.LessonFullDay = day;
                Refuse(world, v, school.Id, LessonRefusal.Full, t);
                return;
            }

            if (price > 0)
            {
                var structure = new StructureRef(StructureKind.SkiSchool, school.Id);
                world.Receive(price, Economy.Finance.FinanceCategory.SkiSchool, structure);
                Income.StartDay(day);
                Income.SkiSchool(structure, price);
                Spend(v, price);
                Figures(school.Id).IncomeTaler += price;
            }

            LessonWarnings.Record(day, school.Id, null);
            Figures(school.Id).Pupils++;
            v.LessonDay = day;
            v.LessonPhase = LessonPhase.Waiting;
            v.State = VisitorState.InVenue;
            v.Position = school.Entrance;
            LessonBooked?.Invoke(school.Id, v.Id, price);
        }

        /// <summary>Puts <paramref name="v"/> in a group of today's <paramref name="slot"/> session; false when there is no place.</summary>
        private bool TryPlace(in LessonSchool school, long day, byte slot, Visitor v)
        {
            var session = SessionOf(school.Id, slot);
            if (session == null)
            {
                session = new LessonSession { SchoolId = school.Id, Day = day, Slot = slot };
                _sessions.Add(session);
            }

            if (LessonTypes.IsGroup(v.Lesson))
            {
                foreach (var g in session.Groups)
                {
                    if (g.Type == v.Lesson && g.Pupils.Count < Math.Max(1, Tuning.LessonGroupSize))
                    {
                        g.Pupils.Add(v.Id);
                        v.LessonSlot = slot;
                        return true;
                    }
                }
            }

            var instructor = session.FreeInstructor(school.Instructors);
            if (instructor < 0)
            {
                return false;
            }

            var group = new LessonGroup { Instructor = instructor, Type = v.Lesson };
            group.Pupils.Add(v.Id);
            session.Groups.Add(group);
            v.LessonSlot = slot;
            return true;
        }

        private void Refuse(IVisitorWorld world, Visitor v, int schoolId, LessonRefusal reason, long t)
        {
            var day = DayOf(t);
            var f = Figures(schoolId);
            if (reason == LessonRefusal.Price)
            {
                f.RefusedPrice++;
            }
            else
            {
                f.RefusedFull++;
            }

            Think(v, t, reason == LessonRefusal.Price ? ThoughtKind.LessonTooExpensive : ThoughtKind.LessonFull, ThoughtSubjectKind.None, 0, 0, false,
                -Tuning.LessonRefusedMood);
            LessonWarnings.Record(day, schoolId, reason);
            Raise(CheckLessonWarning(world, day, reason, t));
            LessonRefused?.Invoke(schoolId, v.Id, reason);
            EndLessonVisit(world, v, t);
        }

        /// <summary>Out of the school (refused) or out of a finished lesson: on to a lift as usual.</summary>
        private void EndLessonVisit(IVisitorWorld world, Visitor v, long t)
        {
            v.LessonPhase = LessonPhase.None;
            v.WalkPurpose = ToNode;
            v.State = VisitorState.Walking;
            v.Edge = -1;
            v.Route.Clear();
            v.Node = NearestNode(v.Position);
            Decide(world, v, t);
        }

        // --- sessions (design §4) --------------------------------------------------------------------------------

        /// <summary>
        /// Day change: pays the instructor wages of the days that ended (season days only) and clears yesterday's
        /// sessions and figures. Pupils of a session that never ended go on as normal visitors.
        /// </summary>
        private void StartLessonDay(IVisitorWorld world, long now)
        {
            var day = DayOf(now);
            if (_lessonDay == day)
            {
                return;
            }

            if (_lessonDay >= 0 && day > _lessonDay)
            {
                var lessonWorld = world as ILessonWorld;
                for (var d = _lessonDay; d < day && d < _lessonDay + 400; d++)
                {
                    if (!IsSeasonDay(d) || lessonWorld == null)
                    {
                        continue;
                    }

                    foreach (var school in lessonWorld.SkiSchools)
                    {
                        var wage = (long)Tuning.InstructorWagePerDay * school.Instructors;
                        if (wage > 0)
                        {
                            lessonWorld.PayInstructorWages(school.Id, wage);
                        }
                    }
                }
            }

            foreach (var session in _sessions)
            {
                foreach (var g in session.Groups)
                {
                    foreach (var id in g.Pupils)
                    {
                        var v = Registry.Find(id);
                        if (v != null && v.LessonPhase != LessonPhase.None)
                        {
                            v.LessonPhase = LessonPhase.None;
                        }
                    }
                }
            }

            _sessions.Clear();
            _lessonFigures.Clear();
            _lessonDay = day;
        }

        /// <summary>Whether day index <paramref name="day"/> lies in the ski season, 1 November to 30 April (design §6).</summary>
        public static bool IsSeasonDay(long day)
        {
            var month = Time.GameCalendar.LocalDateTimeAt(At(day, 12.0)).Month;
            return month >= 11 || month <= 4;
        }

        /// <summary>Starts and ends today's sessions at their times and moves the garden groups.</summary>
        private void StepLessons(IVisitorWorld world, long now)
        {
            StartLessonDay(world, now);
            if (_sessions.Count == 0)
            {
                return;
            }

            var hour = HourOf(now);
            foreach (var session in _sessions)
            {
                var start = session.Slot == 0 ? Tuning.MorningLessonStartHour : Tuning.AfternoonLessonStartHour;
                var end = session.Slot == 0 ? Tuning.MorningLessonEndHour : Tuning.AfternoonLessonEndHour;
                if (!session.Started && hour >= start)
                {
                    StartSession(world, session, now);
                }

                if (session.Started && !session.Ended && hour >= end)
                {
                    EndSession(world, session, now);
                }
            }
        }

        private void StartSession(IVisitorWorld world, LessonSession session, long now)
        {
            session.Started = true;
            TryFindSchool(world, session.SchoolId, out var school);
            foreach (var g in session.Groups)
            {
                g.Pupils.RemoveAll(id => Registry.Find(id) is not { } p || p.LessonPhase != LessonPhase.Waiting);
                if (g.Pupils.Count == 0)
                {
                    continue;
                }

                var weakest = 100;
                foreach (var id in g.Pupils)
                {
                    weakest = Math.Min(weakest, Registry.Find(id).SkillPoints);
                }

                g.Pace = VisitorSkills.LevelOf(weakest);
                g.Hardest = g.Pace == VisitorSkill.Beginner ? PisteColour.Green : PisteColour.Blue;
                g.LoopLift = weakest < Tuning.GardenOnlyBelowPoints ? -1 : NearestLessonLoop(school.Garden, g.Hardest);
                g.Started = true;
                foreach (var id in g.Pupils)
                {
                    var v = Registry.Find(id);
                    v.LessonPhase = LessonPhase.ToGarden;
                    v.State = VisitorState.Walking;
                    v.WalkPurpose = ToGarden;
                    v.WalkTarget = school.Garden;
                    v.Node = v.Edge = -1;
                    v.Route.Clear();
                }
            }
        }

        private void EndSession(IVisitorWorld world, LessonSession session, long now)
        {
            session.Ended = true;
            foreach (var g in session.Groups)
            {
                foreach (var id in g.Pupils.ToArray())
                {
                    var v = Registry.Find(id);
                    if (v == null)
                    {
                        continue;
                    }

                    // In the garden or still walking there: done now. On the loop: they finish the run they are on and
                    // end the lesson at their next decision.
                    if (v.LessonPhase is LessonPhase.Garden or LessonPhase.ToGarden)
                    {
                        FinishLesson(world, v, g, now);
                    }
                }
            }
        }

        /// <summary>
        /// The base node of the nearest lift (by distance from <paramref name="from"/>) whose exit has a way down no harder
        /// than <paramref name="hardest"/>, as its lift id; −1 when there is none (design §4).
        /// </summary>
        public int NearestLessonLoop(float2 from, PisteColour hardest)
        {
            var best = -1;
            var bestD = float.MaxValue;
            foreach (var pair in _network.Lifts)
            {
                var lift = pair.Value;
                if (lift.Down)
                {
                    continue;
                }

                var exit = _network.LiftExit(lift.Id);
                if (exit < 0 || exit >= _network.EasiestWayDown.Length)
                {
                    continue;
                }

                var way = _network.EasiestWayDown[exit];
                if (way < 0 || way > (int)hardest)
                {
                    continue;
                }

                var d = math.distance(from, lift.Entrance);
                if (d < bestD - 1e-3f || (math.abs(d - bestD) <= 1e-3f && lift.Id < best))
                {
                    bestD = d;
                    best = lift.Id;
                }
            }

            return best;
        }

        /// <summary>A pupil reached the garden: the garden figure, or on to the group's loop lift.</summary>
        private void ArriveAtGarden(IVisitorWorld world, Visitor v, long t)
        {
            var (session, group) = LessonOf(v);
            if (group == null || session.Ended)
            {
                if (group != null)
                {
                    FinishLesson(world, v, group, t);
                }
                else
                {
                    EndLessonVisit(world, v, t);
                }

                return;
            }

            var lift = group.LoopLift >= 0 ? _network.LiftBase(group.LoopLift) : -1;
            if (lift < 0)
            {
                v.LessonPhase = LessonPhase.Garden;
                v.State = VisitorState.InLesson;
                v.Node = v.Edge = -1;
                return;
            }

            v.LessonPhase = LessonPhase.Loop;
            WalkToNode(v, lift);
        }

        private void WalkToNode(Visitor v, int node)
        {
            v.State = VisitorState.Walking;
            v.WalkPurpose = ToNode;
            v.Node = node;
            v.Edge = -1;
            v.Route.Clear();
            v.WalkTarget = _network.Nodes[node].Position;
        }

        /// <summary>The session and group of a pupil, or (null, null).</summary>
        private (LessonSession Session, LessonGroup Group) LessonOf(Visitor v)
        {
            if (v.LessonPhase == LessonPhase.None)
            {
                return (null, null);
            }

            foreach (var s in _sessions)
            {
                if (s.SchoolId != v.LessonSchool || s.Slot != v.LessonSlot)
                {
                    continue;
                }

                var g = s.GroupOf(v.Id);
                if (g != null)
                {
                    return (s, g);
                }
            }

            return (null, null);
        }

        /// <summary>The level whose speed a visitor skis at: a pupil on the loop keeps to the slowest pupil's pace.</summary>
        private VisitorSkill PaceOf(Visitor v)
        {
            if (v.LessonPhase != LessonPhase.Loop)
            {
                return v.Skill;
            }

            var (_, g) = LessonOf(v);
            return g != null && g.Pace < v.Skill ? g.Pace : v.Skill;
        }

        /// <summary>
        /// A pupil on the loop decides at a node (design §4): at the loop lift's base they queue; on the mountain they take
        /// the way the group's first pupil took from that node, or choose at the group's pace; once the session has ended
        /// the lesson finishes here. Returns false when the visitor should decide as usual.
        /// </summary>
        private bool DecideInLesson(IVisitorWorld world, Visitor v, NetworkNode node, double t)
        {
            if (v.LessonPhase != LessonPhase.Loop)
            {
                return false;
            }

            var (session, g) = LessonOf(v);
            if (g == null)
            {
                v.LessonPhase = LessonPhase.None;
                return false;
            }

            if (session.Ended || g.LoopLift < 0 || !_network.Lifts.ContainsKey(g.LoopLift))
            {
                FinishLesson(world, v, g, (long)t, false);
                return false;
            }

            if (node.Kind == NetworkNodeKind.LiftBase && node.RefId == g.LoopLift)
            {
                Join(v, g.LoopLift);
                return true;
            }

            if (node.Kind is NetworkNodeKind.LiftExit or NetworkNodeKind.Zone)
            {
                // Back at the loop lift's zone: the connection to its base.
                foreach (var ei in node.Out)
                {
                    var e = _network.Edges[ei];
                    var to = _network.Nodes[e.To];
                    if (e.Kind != NetworkEdgeKind.Slope && to.Kind == NetworkNodeKind.LiftBase && to.RefId == g.LoopLift)
                    {
                        Travel(v, e);
                        return true;
                    }
                }

                if (g.LeadNode == node.Index && _network.Edge(g.LeadEdge) is { } lead && lead.From == node.Index)
                {
                    Travel(v, lead);
                    return true;
                }

                var own = v.Skill;
                v.Skill = g.Pace; // the group skis what its weakest pupil can
                var choice = ChooseOnMountain(v, node);
                v.Skill = own;
                if (choice >= 0)
                {
                    g.LeadNode = node.Index;
                    g.LeadEdge = choice;
                    Travel(v, _network.Edges[choice]);
                    return true;
                }
            }

            // Anywhere else (or no way on): walk to the loop lift's base.
            var basis = _network.LiftBase(g.LoopLift);
            if (basis >= 0 && basis != node.Index)
            {
                WalkToNode(v, basis);
                return true;
            }

            FinishLesson(world, v, g, (long)t, false);
            return false;
        }

        /// <summary>
        /// A pupil's session is over (design §5): 4 points for a group lesson or 7 for a private one, the level follows,
        /// mood rises and the thought is written; then the visitor goes on with their own day.
        /// </summary>
        private void FinishLesson(IVisitorWorld world, Visitor v, LessonGroup g, long t, bool decide = true)
        {
            var gain = g.Type == LessonType.Private ? Tuning.PrivateLessonPoints : Tuning.GroupLessonPoints;
            v.SetSkillPoints(v.SkillPoints + gain);
            g.Pupils.Remove(v.Id);
            Think(v, t, ThoughtKind.LessonFinished, ThoughtSubjectKind.None, 0, 0, true, Tuning.LessonFinishedMood);
            LessonFinished?.Invoke(v.Id, gain);
            if (decide)
            {
                EndLessonVisit(world, v, t);
            }
            else
            {
                v.LessonPhase = LessonPhase.None;
            }
        }

        /// <summary>The garden figure: pupils follow the instructor up the conveyor and down the slope, one behind the other.</summary>
        private void StepGardenPupil(IVisitorWorld world, Visitor v, long t)
        {
            var (session, g) = LessonOf(v);
            if (g == null || session.Ended)
            {
                if (g != null)
                {
                    FinishLesson(world, v, g, t);
                }
                else
                {
                    EndLessonVisit(world, v, t);
                }

                return;
            }

            TryFindSchool(world, session.SchoolId, out var school);
            var index = g.Pupils.IndexOf(v.Id);
            v.Position = GardenPoint(school, (float)(MotionSeconds / GardenLapSeconds) - (index + 1) * GardenSpacing, g.Instructor);
        }

        /// <summary>
        /// A point on the garden figure at lap position <paramref name="lap"/> (fractional part used): the first half rides
        /// up along the conveyor, the second skis down in gentle turns. Each instructor's group keeps its own lane.
        /// </summary>
        public static float2 GardenPoint(in LessonSchool school, float lap, int instructor)
        {
            var s = lap - math.floor(lap);
            var half = Services.SkiSchool.SkiSchoolCatalogue.GardenLengthM * 0.5f - 4f;
            var lane = -4f + 2.5f * (instructor % 4);
            float2 local;
            if (s < 0.5f)
            {
                local = new float2(-7f, math.lerp(-half, half, s * 2f));
            }
            else
            {
                var k = (s - 0.5f) * 2f;
                local = new float2(lane + 2f * math.sin(k * math.PI * 4f), math.lerp(half, -half, k));
            }

            return Services.ServiceBuildingPlacement.ToWorld(school.Garden, school.GardenYawDegrees, local);
        }

        /// <summary>
        /// The instructors teaching now and where they are (design §6): at the head of a garden group or in front of the
        /// first pupil of a group on its loop.
        /// </summary>
        public IReadOnlyList<TeachingInstructor> TeachingInstructors()
        {
            var list = new List<TeachingInstructor>();
            TeachingInstructors(list);
            return list;
        }

        /// <summary>Fills <paramref name="list"/> (cleared first) with the instructors teaching now, without allocating.</summary>
        public void TeachingInstructors(List<TeachingInstructor> list)
        {
            list.Clear();
            foreach (var session in _sessions)
            {
                if (!session.Started)
                {
                    continue;
                }

                foreach (var g in session.Groups)
                {
                    Visitor head = null;
                    foreach (var id in g.Pupils)
                    {
                        var p = Registry.Find(id);
                        if (p != null && p.LessonPhase is LessonPhase.Garden or LessonPhase.Loop or LessonPhase.ToGarden)
                        {
                            head = p;
                            break;
                        }
                    }

                    if (head == null)
                    {
                        continue;
                    }

                    var at = head.Position;
                    if (head.LessonPhase == LessonPhase.Garden && _world != null && TryFindSchool(_world, session.SchoolId, out var school))
                    {
                        at = GardenPoint(school, (float)(MotionSeconds / GardenLapSeconds), g.Instructor);
                    }
                    else if (head.LessonPhase == LessonPhase.Loop)
                    {
                        at = head.Position + math.normalizesafe(head.Position - head.PreviousPosition) * 4f;
                    }

                    list.Add(new TeachingInstructor(session.SchoolId, g.Instructor, at));
                }
            }
        }

        // --- warnings (design §7) --------------------------------------------------------------------------------

        private Views.Notification CheckLessonWarning(IVisitorWorld world, long day, LessonRefusal reason, long now)
        {
            var warned = reason == LessonRefusal.Price ? LessonWarnings.PriceWarnedDay : LessonWarnings.FullWarnedDay;
            if (warned >= 0 && day - warned < LessonWarnings.Days)
            {
                return null;
            }

            var (refused, tried, worst) = LessonWarnings.Count(day, reason);
            if (refused < LessonWarnings.MinRefusals || (reason == LessonRefusal.Price && refused < LessonWarnings.MinShare * tried))
            {
                return null;
            }

            var at = float2.zero;
            var name = "the ski school";
            if (TryFindSchool(world, worst, out var school))
            {
                at = school.Entrance;
                name = school.Name;
            }

            if (reason == LessonRefusal.Price)
            {
                LessonWarnings.PriceWarnedDay = day;
                return new Views.Notification(NextNotificationId(), Views.NotificationSeverity.Warning, "Visitors find ski lessons too expensive",
                    $"{refused} of {tried} lesson visitors refused the price in the last {LessonWarnings.Days} days and skied without a lesson. " +
                    $"Lower the lesson prices in the {name} panel.", now, at);
            }

            LessonWarnings.FullWarnedDay = day;
            return new Views.Notification(NextNotificationId(), Views.NotificationSeverity.Warning, "The ski school is fully booked: hire more instructors",
                $"{refused} lesson visitors found no place in the last {LessonWarnings.Days} days. Hire instructors in the {name} panel.", now, at);
        }

        /// <summary>A lesson price or an instructor count changed: the lesson warnings may be raised again.</summary>
        public void LessonSettingsChanged() => LessonWarnings.Rearm();

        private void ResetLessons()
        {
            _sessions.Clear();
            _lessonFigures.Clear();
            _lessonDay = -1;
            LessonPrices.Reset();
            LessonWarnings.Clear();
        }

        /// <summary>
        /// Gives visitors from a save before lessons their lesson type, drawn from their seed and their group's budget
        /// (design §9); call after the budgets are filled in.
        /// </summary>
        private void FillMissingLessons()
        {
            foreach (var g in Registry.Groups)
            {
                foreach (var id in g.Members)
                {
                    var v = Registry.Find(id);
                    if (v != null && v.Lesson == LessonType.None && !_lessonsSaved)
                    {
                        v.Lesson = LessonTypes.Draw(v.Skill, g.Budget ?? VisitorBudget.Standard, v.AppearanceSeed, Tuning);
                    }
                }
            }
        }

        [Mogul.Simulation.Saving.NotSaved("Set during a load: whether the save had the lesson fields, so older visitors get theirs drawn.")]
        private bool _lessonsSaved;
    }
}

namespace Mogul.Simulation.Visitors
{
    /// <summary>Saving the lessons (game-play-ski-school-lessons design §9).</summary>
    public sealed partial class VisitorSystem
    {
        private Saving.LessonsSnapshot CaptureLessons()
        {
            var s = new Saving.LessonsSnapshot
            {
                KidsGroupPrice = LessonPrices[LessonType.KidsGroup], AdultGroupPrice = LessonPrices[LessonType.AdultGroup],
                PrivatePrice = LessonPrices[LessonType.Private], LessonDay = _lessonDay,
                PriceWarnedDay = LessonWarnings.PriceWarnedDay, FullWarnedDay = LessonWarnings.FullWarnedDay,
            };
            foreach (var session in _sessions)
            {
                var ss = new Saving.LessonSessionSnapshot
                {
                    SchoolId = session.SchoolId, Day = session.Day, Slot = session.Slot, Started = session.Started, Ended = session.Ended,
                };
                foreach (var g in session.Groups)
                {
                    ss.Groups.Add(new Saving.LessonGroupSnapshot
                    {
                        Instructor = g.Instructor, Type = g.Type.ToString(), Pupils = g.Pupils.ToArray(), LoopLift = g.LoopLift,
                        Hardest = g.Hardest.ToString(), Pace = g.Pace.ToString(), Started = g.Started, LeadNode = g.LeadNode, LeadEdge = g.LeadEdge,
                    });
                }

                s.Sessions.Add(ss);
            }

            foreach (var pair in _lessonFigures)
            {
                s.Figures.Add(new Saving.LessonFiguresSnapshot
                {
                    SchoolId = pair.Key, Pupils = pair.Value.Pupils, RefusedPrice = pair.Value.RefusedPrice, RefusedFull = pair.Value.RefusedFull,
                    IncomeTaler = pair.Value.IncomeTaler,
                });
            }

            foreach (var r in LessonWarnings.Records)
            {
                s.Records.Add(new Saving.LessonRecordSnapshot { Day = r.Day, SchoolId = r.SchoolId, Refusal = r.Refusal?.ToString() ?? "" });
            }

            return s;
        }

        /// <summary>Restores the lessons; null (a save before lessons) keeps the defaults: prices 45 / 55 / 160 and no sessions.</summary>
        private void RestoreLessons(Saving.LessonsSnapshot s)
        {
            _lessonsSaved = s != null;
            if (s == null)
            {
                return;
            }

            LessonPrices[LessonType.KidsGroup] = s.KidsGroupPrice;
            LessonPrices[LessonType.AdultGroup] = s.AdultGroupPrice;
            LessonPrices[LessonType.Private] = s.PrivatePrice;
            _lessonDay = s.LessonDay;
            foreach (var ss in s.Sessions ?? new List<Saving.LessonSessionSnapshot>())
            {
                var session = new LessonSession { SchoolId = ss.SchoolId, Day = ss.Day, Slot = (byte)ss.Slot, Started = ss.Started, Ended = ss.Ended };
                foreach (var gs in ss.Groups ?? new List<Saving.LessonGroupSnapshot>())
                {
                    var g = new LessonGroup
                    {
                        Instructor = gs.Instructor, Type = Enum.TryParse<LessonType>(gs.Type, out var type) ? type : LessonType.AdultGroup,
                        LoopLift = gs.LoopLift, Hardest = Enum.TryParse<PisteColour>(gs.Hardest, out var hardest) ? hardest : PisteColour.Green,
                        Pace = Enum.TryParse<VisitorSkill>(gs.Pace, out var pace) ? pace : VisitorSkill.Beginner, Started = gs.Started,
                        LeadNode = gs.LeadNode, LeadEdge = gs.LeadEdge,
                    };
                    foreach (var id in gs.Pupils ?? Array.Empty<int>())
                    {
                        if (Registry.Find(id) != null)
                        {
                            g.Pupils.Add(id);
                        }
                    }

                    session.Groups.Add(g);
                }

                _sessions.Add(session);
            }

            foreach (var f in s.Figures ?? new List<Saving.LessonFiguresSnapshot>())
            {
                _lessonFigures[f.SchoolId] = new LessonDayFigures
                {
                    Pupils = f.Pupils, RefusedPrice = f.RefusedPrice, RefusedFull = f.RefusedFull, IncomeTaler = f.IncomeTaler,
                };
            }

            foreach (var r in s.Records ?? new List<Saving.LessonRecordSnapshot>())
            {
                LessonRefusal? refusal = Enum.TryParse<LessonRefusal>(r.Refusal, out var reason) ? reason : null;
                LessonWarnings.Records.Add((r.Day, r.SchoolId, refusal));
            }

            // Warned days last: restoring the prices above re-armed the warnings.
            LessonWarnings.PriceWarnedDay = s.PriceWarnedDay;
            LessonWarnings.FullWarnedDay = s.FullWarnedDay;
        }
    }
}
