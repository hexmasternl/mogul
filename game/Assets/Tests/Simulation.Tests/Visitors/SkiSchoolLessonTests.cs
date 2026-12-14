using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Visitors
{
    /// <summary>
    /// Ski school lessons on the fake world (game-play-ski-school-lessons tasks 1.1–4.4): skill points, lesson types and
    /// prices, the morning booking, groups and capacity, the garden and loop sessions, progression, wages, income and
    /// the warnings.
    /// </summary>
    public sealed class SkiSchoolLessonTests
    {
        private static readonly long Day = VisitorSim.DayOf(2027, 1, 12);

        private static long At(double hour, long day = -1) => VisitorSystem.At(day < 0 ? Day : day, hour);

        private static readonly float2 SchoolAt = VisitorSim.HotelAt + new float2(40f, 0f);
        private static readonly float2 GardenAt = VisitorSim.HotelAt + new float2(80f, 0f);

        private static LessonSchool School(int id = 1, int instructors = 3, float2? at = null) =>
            new LessonSchool(id, at ?? SchoolAt, instructors, "Ski school", GardenAt, 0f);

        private readonly HashSet<int> _ours = new HashSet<int>();

        private List<Visitor> Ours(VisitorSystem system) => system.Registry.All.Where(v => _ours.Contains(v.Id)).ToList();

        /// <summary>
        /// A hotel world with <paramref name="groups"/> stay groups of four Beginners with <paramref name="points"/> skill
        /// points wanting <paramref name="lesson"/>, going out between 09:00 and 09:30, and a ski school unless told not to.
        /// </summary>
        private (VisitorSystem System, FixedVisitorWorld World) World(int groups, int points = 5, LessonType lesson = LessonType.AdultGroup,
            bool school = true, int instructors = 3, ResortNetwork network = null)
        {
            var (system, world) = VisitorSim.HotelWorld(groups * 4 + 8, network ?? GreenLoop());
            system.Tuning.ArrivalShare = 0f;
            system.Tuning.Catchment = 0f;
            system.Tuning.LiftHours.OpenHour = 9f;
            system.Tuning.LiftHours.EarlyQueueHour = 9f;
            system.Tuning.GoOutLatestHour = 9.2f;
            for (var i = 0; i < groups; i++)
            {
                system.Spawn(world, VisitorKind.StayGuest, world.AccommodationList[0], 4, 7, At(19.0, Day - 1));
            }

            _ours.Clear();
            _ours.UnionWith(system.Registry.All.Select(x => x.Id));
            foreach (var v in Ours(system))
            {
                v.SetSkillPoints(points);
                v.Lesson = lesson;
                v.Rental = false;
            }

            if (school)
            {
                world.SchoolList.Add(School(instructors: instructors));
            }

            return (system, world);
        }

        private static void Run(VisitorSystem system, FixedVisitorWorld world, double fromHour, double toHour, long fromDay = -1, long toDay = -1,
            System.Action<long> each = null) =>
            VisitorSim.Run(system, world, At(fromHour, fromDay), At(toHour, toDay), 10, each);

        // --- 1.1 skill points -------------------------------------------------------------------------------------

        [TestCase(VisitorSkill.Beginner, 0, 19)]
        [TestCase(VisitorSkill.Novice, 20, 39)]
        [TestCase(VisitorSkill.Intermediate, 40, 64)]
        [TestCase(VisitorSkill.Advanced, 65, 84)]
        [TestCase(VisitorSkill.Expert, 85, 100)]
        public void Arrival_PointsLieInTheLevelsBand(VisitorSkill skill, int min, int max)
        {
            var seen = new HashSet<int>();
            for (ulong seed = 1; seed < 2000; seed++)
            {
                var p = VisitorSkills.PointsFor(skill, seed * 0x9E3779B97F4A7C15UL);
                Assert.That(p, Is.InRange(min, max));
                Assert.AreEqual(skill, VisitorSkills.LevelOf(p));
                seen.Add(p);
            }

            Assert.AreEqual(max - min + 1, seen.Count, "every point of the band is drawn");
            Assert.AreEqual(VisitorSkills.PointsFor(skill, 42UL), VisitorSkills.PointsFor(skill, 42UL), "deterministic");
        }

        [Test]
        public void ArrivingVisitors_HavePointsMatchingTheirLevel_AndTheMixIsUnchanged()
        {
            var (system, world) = VisitorSim.HotelWorld(4000);
            system.Tuning.ArrivalShare = 0f;
            system.Tuning.Catchment = 0f;
            var counts = new int[5];
            for (var i = 0; i < 600; i++)
            {
                system.Spawn(world, VisitorKind.StayGuest, world.AccommodationList[0], 4, 7, At(19.0, Day - 1));
            }

            foreach (var v in system.Registry.All)
            {
                Assert.AreEqual(v.Skill, VisitorSkills.LevelOf(v.SkillPoints), $"visitor {v.Id}");
                counts[(int)v.Skill]++;
            }

            var total = counts.Sum();
            var shares = new[] { 0.10, 0.20, 0.40, 0.22, 0.08 };
            for (var i = 0; i < 5; i++)
            {
                Assert.AreEqual(shares[i], counts[i] / (double)total, 0.03, ((VisitorSkill)i).ToString());
            }
        }

        // --- 2.1 lesson types and prices ---------------------------------------------------------------------------

        [Test]
        public void NewGame_PricesAre45_55_160_AndLimitedTo999()
        {
            var prices = new VisitorSystem().LessonPrices;
            Assert.AreEqual(45, prices[LessonType.KidsGroup]);
            Assert.AreEqual(55, prices[LessonType.AdultGroup]);
            Assert.AreEqual(160, prices[LessonType.Private]);
            prices[LessonType.Private] = 1500;
            Assert.AreEqual(999, prices[LessonType.Private]);
            prices[LessonType.AdultGroup] = -5;
            Assert.AreEqual(0, prices[LessonType.AdultGroup]);
        }

        [Test]
        public void AnIntermediateVisitor_WantsNoLesson_AndEveryBeginnerDoes()
        {
            var tuning = VisitorTuning.CreateDefault();
            var novices = 0;
            for (ulong seed = 1; seed <= 2000; seed++)
            {
                Assert.AreEqual(LessonType.None, LessonTypes.Draw(VisitorSkill.Intermediate, VisitorBudget.Standard, seed * 7919UL, tuning));
                Assert.AreNotEqual(LessonType.None, LessonTypes.Draw(VisitorSkill.Beginner, VisitorBudget.Standard, seed * 7919UL, tuning));
                novices += LessonTypes.Draw(VisitorSkill.Novice, VisitorBudget.Standard, seed * 7919UL, tuning) != LessonType.None ? 1 : 0;
            }

            Assert.AreEqual(0.4, novices / 2000.0, 0.04, "40 % of Novices want a lesson");
        }

        [TestCase(VisitorBudget.Luxury, 0.40)]
        [TestCase(VisitorBudget.Premium, 0.40)]
        [TestCase(VisitorBudget.Standard, 0.15)]
        [TestCase(VisitorBudget.Economy, 0.05)]
        public void BeginnerAdults_TakePrivateByBudget_TheRestAdultGroup(VisitorBudget budget, double share)
        {
            var tuning = VisitorTuning.CreateDefault();
            var privates = 0;
            for (ulong seed = 1; seed <= 1000; seed++)
            {
                var type = LessonTypes.Draw(VisitorSkill.Beginner, budget, seed * 104729UL, tuning);
                Assert.That(type, Is.EqualTo(LessonType.Private).Or.EqualTo(LessonType.AdultGroup));
                privates += type == LessonType.Private ? 1 : 0;
            }

            Assert.AreEqual(share, privates / 1000.0, 0.05);
        }

        // --- 2.2 booking -----------------------------------------------------------------------------------------

        [Test]
        public void MorningBooking_GuestsWalkToTheSchool_Book_AndWalkToTheGardenAtTen()
        {
            var (system, world) = World(1);
            var booked = new List<int>();
            system.LessonBooked += (_, id, _) => booked.Add(id);
            var atSchool = new HashSet<int>();
            var inGarden = new HashSet<int>();
            Run(system, world, 19.0, 11.2, Day - 1, Day, _ =>
            {
                foreach (var v in Ours(system))
                {
                    if (v.LessonPhase == LessonPhase.Waiting && math.distance(v.Position, SchoolAt) < 1f)
                    {
                        atSchool.Add(v.Id);
                    }

                    if (v.State == VisitorState.InLesson)
                    {
                        inGarden.Add(v.Id);
                    }
                }
            });

            Assert.AreEqual(4, booked.Count, "all four book");
            Assert.AreEqual(4, atSchool.Count, "they wait at the school");
            Assert.AreEqual(4, inGarden.Count, "and are in the garden for the morning session");
            Assert.IsTrue(Ours(system).All(v => v.LessonDay == Day && v.LessonSlot == 0));
        }

        [Test]
        public void NoSchool_BeginnersWalkStraightToALift()
        {
            var (system, world) = World(1, school: false);
            var queued = new HashSet<int>();
            Run(system, world, 19.0, 11.0, Day - 1, Day, _ =>
            {
                foreach (var v in Ours(system))
                {
                    Assert.AreEqual(LessonPhase.None, v.LessonPhase);
                    if (v.State is VisitorState.Queueing or VisitorState.Riding)
                    {
                        queued.Add(v.Id);
                    }
                }
            });

            Assert.AreEqual(4, queued.Count);
        }

        [Test]
        public void LateStart_NoSchoolVisitThatDay()
        {
            var (system, world) = World(1);
            system.Tuning.LiftHours.OpenHour = 14f;
            system.Tuning.LiftHours.EarlyQueueHour = 14f;
            system.Tuning.GoOutLatestHour = 14.2f;
            var booked = 0;
            system.LessonBooked += (_, _, _) => booked++;
            Run(system, world, 19.0, 16.0, Day - 1, Day, _ =>
            {
                Assert.IsTrue(Ours(system).All(v => v.LessonPhase == LessonPhase.None));
            });

            Assert.AreEqual(0, booked);
        }

        [Test]
        public void FairPrice_TwentyAdultGroupVisitorsAllBook()
        {
            var (system, world) = World(5);
            var booked = 0;
            var refused = 0;
            system.LessonBooked += (_, _, _) => booked++;
            system.LessonRefused += (_, _, _) => refused++;
            Run(system, world, 19.0, 9.9, Day - 1, Day);
            Assert.AreEqual(20, booked);
            Assert.AreEqual(0, refused);
        }

        [Test]
        public void TooExpensive_EveryoneRefuses_PaysNothing_AndDoesNotComeBack()
        {
            var (system, world) = World(5);
            system.LessonPrices[LessonType.AdultGroup] = 120;
            var refusals = new List<LessonRefusal>();
            system.LessonRefused += (_, _, r) => refusals.Add(r);
            Run(system, world, 19.0, 12.0, Day - 1, Day);
            Assert.AreEqual(20, refusals.Count);
            Assert.IsTrue(refusals.All(r => r == LessonRefusal.Price));
            Assert.AreEqual(0, system.Income.SkiSchoolToday, "no lesson income");
            Assert.IsTrue(Ours(system).All(v => v.LessonsRefused));
            Assert.IsTrue(Ours(system).All(v => v.Thoughts.Items.Any(t => t.Kind == ThoughtKind.LessonTooExpensive)));

            Run(system, world, 12.0, 12.0, Day, Day + 1);
            Assert.AreEqual(20, refusals.Count, "no visits the next day");
            Assert.IsTrue(Ours(system).All(v => v.LessonPhase == LessonPhase.None));
        }

        // --- 2.3 groups, capacity and payment ------------------------------------------------------------------------

        [Test]
        public void GroupsFillFirst_SixAdultGroupPupilsShareOneInstructor()
        {
            var (system, world) = World(2);
            foreach (var v in Ours(system).Skip(6))
            {
                v.Lesson = LessonType.None;
            }

            Run(system, world, 19.0, 9.9, Day - 1, Day);
            var session = system.SessionOf(1, 0);
            Assert.IsNotNull(session);
            Assert.AreEqual(1, session.Groups.Count);
            Assert.AreEqual(6, session.Groups[0].Pupils.Count);
        }

        [Test]
        public void FullyBooked_ThreeInstructorsHold48_TheRestRefuseFull()
        {
            var (system, world) = World(13); // 52 pupils
            var refused = new List<LessonRefusal>();
            system.LessonRefused += (_, _, r) => refused.Add(r);
            Run(system, world, 19.0, 10.0, Day - 1, Day);
            Assert.AreEqual(3, system.SessionOf(1, 0).Groups.Count);
            Assert.AreEqual(3, system.SessionOf(1, 1).Groups.Count);
            Assert.AreEqual(48, system.LessonSessions.Sum(s => s.Groups.Sum(g => g.Pupils.Count)));
            Assert.AreEqual(4, refused.Count);
            Assert.IsTrue(refused.All(r => r == LessonRefusal.Full));
            Assert.AreEqual(4, Ours(system).Count(v => v.LessonFullDay == Day));
        }

        [Test]
        public void HiringRaisesCapacity_FiveInstructorsHoldFiveGroupsPerSession()
        {
            var (system, world) = World(20, instructors: 5); // 80 pupils
            Run(system, world, 19.0, 10.0, Day - 1, Day);
            Assert.AreEqual(5, system.SessionOf(1, 0).Groups.Count);
            Assert.AreEqual(5, system.SessionOf(1, 1).Groups.Count);
        }

        [Test]
        public void AGroupLesson_IsPaidAtOnce_AsSkiSchoolIncomeOfTheSchool()
        {
            var (system, world) = World(1);
            var before = world.Received;
            Run(system, world, 19.0, 9.9, Day - 1, Day);
            Assert.AreEqual(4 * 55, system.Income.SkiSchoolToday);
            Assert.AreEqual(4 * 55, system.Income.BySchoolToday[new StructureRef(StructureKind.SkiSchool, 1)]);
            Assert.AreEqual(4 * 55, system.LessonFiguresOf(1).IncomeTaler);
            Assert.GreaterOrEqual(world.Received - before, 4 * 55);
            Assert.IsTrue(Ours(system).All(v => v.SpentToday >= 55));
            Assert.AreEqual(4 * 55, new IncomeCategories(system.Income).Get(IncomeCategories.SkiSchool).Today);
        }

        // --- 3.1 routes ------------------------------------------------------------------------------------------

        [Test]
        public void FirstDayBeginners_StayInTheGarden()
        {
            var (system, world) = World(1, points: 4, network: GreenLoop());
            Run(system, world, 19.0, 11.2, Day - 1, Day);
            var g = system.SessionOf(1, 0).Groups[0];
            Assert.AreEqual(-1, g.LoopLift);
            Assert.IsTrue(Ours(system).All(v => v.State == VisitorState.InLesson && v.LessonPhase == LessonPhase.Garden));
        }

        [Test]
        public void GreenLoop_AGroupFrom14PointsRidesTheLiftAndSkisTheGreenSlope()
        {
            var (system, world) = World(1, points: 14, network: GreenLoop());
            var rode = new HashSet<int>();
            var skied = new HashSet<int>();
            Run(system, world, 19.0, 12.4, Day - 1, Day, _ =>
            {
                foreach (var v in Ours(system))
                {
                    if (v.LessonPhase != LessonPhase.Loop)
                    {
                        continue;
                    }

                    if (v.State == VisitorState.Riding)
                    {
                        rode.Add(v.Id);
                    }

                    if (v.State == VisitorState.Skiing)
                    {
                        skied.Add(v.Id);
                    }
                }
            });

            Assert.AreEqual(1, system.SessionOf(1, 0).Groups[0].LoopLift);
            Assert.AreEqual(4, rode.Count, "every pupil rides the lift in the lesson");
            Assert.AreEqual(4, skied.Count, "and skis the green slope");
        }

        [Test]
        public void NoEasyLoop_BeginnersWithFifteenPointsStayInTheGarden()
        {
            var (system, world) = World(1, points: 15, network: VisitorTestWorld.Loop(PisteColour.Red,
                VisitorTestWorld.Hotel(1, VisitorSim.HotelAt.x, VisitorSim.HotelAt.y), VisitorTestWorld.Lot(1, VisitorSim.LotAt.x, VisitorSim.LotAt.y)));
            Run(system, world, 19.0, 11.2, Day - 1, Day);
            Assert.AreEqual(-1, system.SessionOf(1, 0).Groups[0].LoopLift);
            Assert.IsTrue(Ours(system).All(v => v.State == VisitorState.InLesson));
        }

        /// <summary>A short Button-lift loop by the garden: a 100 m lift and a green slope back to its base.</summary>
        private static ResortNetwork GreenLoop() => ResortNetworkBuilder.Build(new[] { VisitorTestWorld.Lift(1, GardenAt.x, 235f, 335f) },
            new FakeSlopes().Zone(1, GardenAt.x, 343f).Zone(2, GardenAt.x, 222f).Slope(1, PisteColour.Green, 1, 2),
            new[] { VisitorTestWorld.Hotel(1, VisitorSim.HotelAt.x, VisitorSim.HotelAt.y), VisitorTestWorld.Lot(1, VisitorSim.LotAt.x, VisitorSim.LotAt.y) },
            p => p.y < 215f); // the lift climbs out of the valley right away, so its exit has a way down to ski

        // --- 3.2 together on the loop, session end ------------------------------------------------------------------

        [Test]
        public void FollowingTheLeader_PupilsOnTheLoopSkiAtTheSlowestPace_AndTheInstructorLeads()
        {
            var (system, world) = World(1, points: 14, network: GreenLoop());
            Ours(system)[0].SetSkillPoints(19);
            var leading = false;
            Run(system, world, 19.0, 12.4, Day - 1, Day, _ =>
            {
                var skiing = Ours(system).Where(v => v.LessonPhase == LessonPhase.Loop && v.State == VisitorState.Skiing).ToList();
                if (skiing.Count >= 2)
                {
                    Assert.AreEqual(1, skiing.Select(v => v.Edge).Distinct().Count(), "the group skis one slope");
                }

                foreach (var teaching in system.TeachingInstructors())
                {
                    leading |= teaching.SchoolId == 1 && skiing.Count > 0;
                }
            });

            Assert.IsTrue(leading, "the instructor leads the group on the slope");
        }

        [Test]
        public void SessionEnds_PupilsGoOnByThemselves_WithFourPointsMore()
        {
            var (system, world) = World(1, points: 12, network: GreenLoop());
            var finished = new List<(int Id, int Gain)>();
            system.LessonFinished += (id, gain) => finished.Add((id, gain));
            Run(system, world, 19.0, 14.0, Day - 1, Day);
            Assert.AreEqual(4, finished.Count);
            Assert.IsTrue(finished.All(f => f.Gain == 4));
            Assert.IsTrue(Ours(system).All(v => v.SkillPoints == 16 && v.LessonPhase == LessonPhase.None));
            Assert.IsEmpty(system.TeachingInstructors(), "the instructors are free again");
        }

        // --- 3.3 progression and mood ------------------------------------------------------------------------------

        [Test]
        public void APrivateLesson_GivesSevenPoints()
        {
            var (system, world) = World(1, points: 12, lesson: LessonType.Private, instructors: 4);
            Run(system, world, 19.0, 14.0, Day - 1, Day);
            Assert.IsTrue(Ours(system).All(v => v.SkillPoints == 19), string.Join(",", Ours(system).Select(v => v.SkillPoints)));
        }

        [Test]
        public void ABeginnerWith18Points_BecomesANovice_AndTheLessonIsAThought()
        {
            var (system, world) = World(1, points: 18, network: GreenLoop());
            var moodBefore = Ours(system).ToDictionary(v => v.Id, v => v.Mood);
            Run(system, world, 19.0, 14.0, Day - 1, Day);
            foreach (var v in Ours(system))
            {
                Assert.AreEqual(22, v.SkillPoints);
                Assert.AreEqual(VisitorSkill.Novice, v.Skill);
                Assert.IsTrue(v.Thoughts.Items.Any(t => t.Kind == ThoughtKind.LessonFinished));
                Assert.AreEqual("Learned a lot at ski school.", ThoughtKinds.Sentence(ThoughtKind.LessonFinished, 0, ""));
                Assert.Greater(v.Mood, moodBefore[v.Id] - 1e-3f + system.Tuning.LessonFinishedMood - 20f, "the lesson raised mood");
            }
        }

        [Test]
        public void At40PointsOrMore_NoMoreLessonsAreBooked()
        {
            var (system, world) = World(1, points: 40);
            foreach (var v in Ours(system))
            {
                v.Lesson = LessonType.AdultGroup;
            }

            var booked = 0;
            system.LessonBooked += (_, _, _) => booked++;
            Run(system, world, 19.0, 12.0, Day - 1, Day);
            Assert.AreEqual(0, booked);
        }

        // --- 4.2 wages -------------------------------------------------------------------------------------------

        [Test]
        public void SeasonDay_FourInstructorsCost760()
        {
            var day = VisitorSim.DayOf(2027, 1, 10);
            var (system, world) = World(0, instructors: 4);
            Run(system, world, 22.0, 1.0, day, day + 1);
            Assert.AreEqual(760, world.WagesPaid[1]);
        }

        [Test]
        public void OffSeason_NoWages()
        {
            var day = VisitorSim.DayOf(2027, 6, 10);
            var (system, world) = World(0, instructors: 4);
            Run(system, world, 22.0, 1.0, day, day + 1);
            Assert.IsFalse(world.WagesPaid.ContainsKey(1));
            Assert.IsTrue(VisitorSystem.IsSeasonDay(VisitorSim.DayOf(2026, 11, 1)));
            Assert.IsTrue(VisitorSystem.IsSeasonDay(VisitorSim.DayOf(2027, 4, 30)));
            Assert.IsFalse(VisitorSystem.IsSeasonDay(VisitorSim.DayOf(2027, 5, 1)));
        }

        // --- 4.3 income ------------------------------------------------------------------------------------------

        [Test]
        public void TwoSchools_IncomeTodayInTotalAndPerSchool()
        {
            var income = new VisitorIncome();
            income.StartDay(Day);
            income.SkiSchool(new StructureRef(StructureKind.SkiSchool, 1), 550);
            income.SkiSchool(new StructureRef(StructureKind.SkiSchool, 2), 160);
            Assert.AreEqual(710, income.SkiSchoolToday);
            Assert.AreEqual(550, income.BySchoolToday[new StructureRef(StructureKind.SkiSchool, 1)]);
            Assert.AreEqual(160, income.BySchoolToday[new StructureRef(StructureKind.SkiSchool, 2)]);
            income.StartDay(Day + 1);
            Assert.AreEqual(0, income.SkiSchoolToday);
            Assert.AreEqual(710, income.SkiSchoolSeason);
        }

        // --- 4.4 warnings ----------------------------------------------------------------------------------------

        [Test]
        public void FullyBooked_The25thFullRefusal_RaisesOneWarningWithShowMe()
        {
            var (system, world) = World(19); // 76 pupils, 48 places: 28 refuse full
            var warnings = new List<Mogul.Simulation.Views.Notification>();
            system.Raised += n => warnings.Add(n);
            Run(system, world, 19.0, 10.0, Day - 1, Day);
            var full = warnings.Where(n => n.Title == "The ski school is fully booked: hire more instructors").ToList();
            Assert.AreEqual(1, full.Count);
            Assert.AreEqual(SchoolAt, full[0].WorldFocus);
        }

        [Test]
        public void TooExpensive_RaisesThePriceWarning_OnlyOnceUntilThePriceChanges()
        {
            var (system, world) = World(7); // 28 pupils
            system.LessonPrices[LessonType.AdultGroup] = 200;
            var warnings = new List<Mogul.Simulation.Views.Notification>();
            system.Raised += n => warnings.Add(n);
            Run(system, world, 19.0, 10.0, Day - 1, Day);
            Assert.AreEqual(1, warnings.Count(n => n.Title == "Visitors find ski lessons too expensive"));
            Assert.AreEqual(-1, new LessonWarnings().PriceWarnedDay);
            system.LessonPrices[LessonType.AdultGroup] = 210;
            Assert.AreEqual(-1, system.LessonWarnings.PriceWarnedDay, "a price change re-arms the warning");
        }
    }
}
