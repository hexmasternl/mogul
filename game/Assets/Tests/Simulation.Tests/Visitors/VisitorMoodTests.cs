using System.Linq;
using Mogul.Simulation.Accommodation.Lodging;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Visitors;
using Mogul.Simulation.Visitors.Appearance;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Visitors
{
    /// <summary>
    /// visitor-arrivals names and budgets, visitor-mood mood, patience, thoughts and spending
    /// (game-play-visitor-inspect 1.1, 1.2, 2.1, 2.2, 2.3).
    /// </summary>
    public sealed class VisitorMoodTests
    {
        private static readonly long Day = VisitorSim.DayOf(2027, 1, 12);

        private static long At(double hour) => VisitorSystem.At(Day, hour);

        // --- 1.1 identity ------------------------------------------------------------------------------------------

        [Test]
        public void TheSameSeed_AlwaysGivesTheSameName()
        {
            for (ulong seed = 1; seed < 200; seed++)
            {
                Assert.AreEqual(VisitorNames.NameOf(VisitorSex.Female, seed * 7919), VisitorNames.NameOf(VisitorSex.Female, seed * 7919));
            }
        }

        [Test]
        public void Names_ComeFromTheListOfTheSex_AndEndInAnInitial()
        {
            for (ulong seed = 1; seed < 300; seed++)
            {
                var female = VisitorNames.NameOf(VisitorSex.Female, seed * 104729);
                var male = VisitorNames.NameOf(VisitorSex.Male, seed * 104729);
                StringAssert.EndsWith(".", female);
                Assert.Contains(female.Split(' ')[0], VisitorNames.Female);
                Assert.Contains(male.Split(' ')[0], VisitorNames.Male);
                Assert.AreEqual(' ', female[female.Length - 3]);
                Assert.That(VisitorNames.Initials, Does.Contain(female[female.Length - 2].ToString()));
            }

            Assert.AreEqual(40, VisitorNames.Female.Length);
            Assert.AreEqual(40, VisitorNames.Male.Length);
        }

        [Test]
        public void Patience_IsTwentyToNinety_SoloAddsTen_AndTheAcceptedWaitFollows()
        {
            for (ulong seed = 1; seed < 500; seed++)
            {
                var p = VisitorNames.PatienceOf(seed * 6700417);
                Assert.That(p, Is.InRange(20, 90));
                Assert.That(VisitorNames.WithSoloBonus(p), Is.EqualTo(p + 10));
            }

            Assert.AreEqual(100, VisitorNames.WithSoloBonus(95));
            var tuning = VisitorTuning.CreateDefault();
            Assert.AreEqual(20f, tuning.AcceptedWaitMinutes(100), 1e-4f);
            Assert.AreEqual(5f, tuning.AcceptedWaitMinutes(0), 1e-4f);
        }

        [Test]
        public void TheSameSave_GeneratesTheSamePatienceAndNames()
        {
            string Run()
            {
                var (system, world) = VisitorSim.HotelWorld(capacity: 200);
                system.Step(world, VisitorSystem.At(Day, 5.9), VisitorSystem.At(Day, 6.1));
                return string.Join(",", system.Registry.All.Select(v => v.Name + v.Patience));
            }

            var first = Run();
            Assert.IsNotEmpty(first);
            Assert.AreEqual(first, Run());
        }

        // --- 1.2 budget --------------------------------------------------------------------------------------------

        [Test]
        public void LuxuriousHotelGroups_ArePremiumOrLuxury_AndDayVisitorsStandard()
        {
            var (system, world) = VisitorSim.HotelWorld(capacity: 200);
            world.AccommodationList[0] = new VisitorHome(VisitorHomeKind.Hotel, 1, VisitorSim.HotelAt, 200, 75.0, "Hotel 1", BudgetMix.Luxurious);
            system.Step(world, VisitorSystem.At(Day, 5.9), VisitorSystem.At(Day, 6.1));
            var stay = 0;
            foreach (var g in system.Registry.Groups)
            {
                if (g.Kind == VisitorKind.StayGuest)
                {
                    stay++;
                    Assert.IsTrue(g.Budget == VisitorBudget.Premium || g.Budget == VisitorBudget.Luxury, g.Budget.ToString());
                }
                else
                {
                    Assert.AreEqual(VisitorBudget.Standard, g.Budget);
                }
            }

            Assert.Greater(stay, 0);
        }

        // --- 2.1 mood and thoughts ---------------------------------------------------------------------------------

        [Test]
        public void MoodStarts_AtSixtyFiveForGuests_SixtyForDayVisitors_AndTheBands()
        {
            var (system, world) = VisitorSim.HotelWorld();
            var stay = system.Spawn(world, VisitorKind.StayGuest, world.AccommodationList[0], 2, 3, At(10));
            var day = system.Spawn(world, VisitorKind.DayVisitor, world.ParkingLotList[0], 1, 1, At(10));
            Assert.AreEqual(VisitorMood.StayStart + 3f, system.Registry.Find(stay.Members[0]).Mood, "65 on arrival, and the arrival at a fair price adds 3");
            var visitor = system.Registry.Find(day.Members[0]);
            Assert.AreEqual(60f, visitor.Mood);
            Assert.AreEqual(VisitorMoodBand.Happy, visitor.MoodBand);
            Assert.AreEqual(VisitorMoodBand.Delighted, VisitorMood.BandOf(80));
            Assert.AreEqual(VisitorMoodBand.Happy, VisitorMood.BandOf(79.9f));
            Assert.AreEqual(VisitorMoodBand.Ok, VisitorMood.BandOf(40));
            Assert.AreEqual(VisitorMoodBand.Unhappy, VisitorMood.BandOf(39.9f));
            Assert.AreEqual(VisitorMoodBand.Unhappy, VisitorMood.BandOf(20));
            Assert.AreEqual(VisitorMoodBand.Miserable, VisitorMood.BandOf(19.9f));
        }

        [Test]
        public void TheNight_MovesAStayGuestHalfwayBackTowardsSixtyFive()
        {
            Assert.AreEqual(45f, VisitorMood.Overnight(25f));
            Assert.AreEqual(75f, VisitorMood.Overnight(85f));
            var (system, world) = VisitorSim.HotelWorld();
            var stay = system.Spawn(world, VisitorKind.StayGuest, world.AccommodationList[0], 1, 3, At(10));
            var v = system.Registry.Find(stay.Members[0]);
            VisitorSim.Run(system, world, At(10), At(20.9), 60);
            v.Mood = 25f;
            VisitorSim.Run(system, world, At(20.9), At(21.1), 6);
            Assert.AreEqual(45f, v.Mood, 0.01f);
        }

        [Test]
        public void ASixthThought_DropsTheOldest_AndLapsOnOneSlopeGiveOne()
        {
            var thoughts = new VisitorThoughts();
            for (var i = 0; i < 6; i++)
            {
                thoughts.Add(new Thought(1000 + i * 7200, ThoughtKind.GoodRun, ThoughtSubjectKind.Slope, i, 0, true));
            }

            Assert.AreEqual(5, thoughts.Count);
            Assert.AreEqual(1, thoughts[0].SubjectId, "slope 0 is gone");

            var laps = new VisitorThoughts();
            laps.Add(new Thought(0, ThoughtKind.GoodRun, ThoughtSubjectKind.Slope, 3, 0, true));
            laps.Add(new Thought(1200, ThoughtKind.GoodRun, ThoughtSubjectKind.Slope, 3, 0, true));
            laps.Add(new Thought(2400, ThoughtKind.GoodRun, ThoughtSubjectKind.Slope, 3, 0, true));
            Assert.AreEqual(1, laps.Count);
            Assert.AreEqual(2400, laps[0].Time);
        }

        [Test]
        public void AThought_ReadsTheCurrentName_OfItsLift()
        {
            var (system, world) = VisitorSim.HotelWorld();
            system.Step(world, At(9.9), At(10.0)); // reads the network
            var thought = new Thought(At(10.7), ThoughtKind.LongWait, ThoughtSubjectKind.Lift, 1, 18, false);
            Assert.AreEqual("Waited 18 minutes at Lift 1.", system.Text(thought));
            var renamed = new FixedVisitorWorld
            {
                Network = ResortNetworkBuilder.Build(new[] { new NetworkLift(1, "Talbahn", new float2(1000f, 290f), new float2(1000f, 908f), 900f, 3f) },
                    VisitorTestWorld.LoopZones().Slope(1, PisteColour.Blue, 1, 2), new[] { VisitorTestWorld.Hotel(1, 1000f, 200f) }, VisitorTestWorld.InValley),
            };
            renamed.AccommodationList.AddRange(world.AccommodationList);
            system.Step(renamed, At(10.0), At(10.1));
            Assert.AreEqual("Waited 18 minutes at Talbahn.", system.Text(thought));
        }

        // --- 2.2 events --------------------------------------------------------------------------------------------

        private static (VisitorSystem System, FixedVisitorWorld World, Visitor V) Queued(VisitorKind kind = VisitorKind.StayGuest)
        {
            var (system, world) = VisitorSim.HotelWorld();
            var group = kind == VisitorKind.StayGuest
                ? system.Spawn(world, kind, world.AccommodationList[0], 1, 3, At(10))
                : system.Spawn(world, kind, world.ParkingLotList[0], 1, 1, At(10));
            var v = system.Registry.Find(group.Members[0]);
            v.Skill = VisitorSkill.Intermediate;
            system.DropAt(world, v.Id, world.Network.LiftBase(1), At(10));
            Assert.AreEqual(VisitorState.Queueing, v.State);
            return (system, world, v);
        }

        private static void RunUntilBoarded(VisitorSystem system, IVisitorWorld world, Visitor v, long from)
        {
            var t = from;
            for (var i = 0; i < 3000 && v.State == VisitorState.Queueing; i++)
            {
                system.Step(world, t, t + 6, 0.1);
                t += 6;
            }

            Assert.AreNotEqual(VisitorState.Queueing, v.State, "boarded");
        }

        [Test]
        public void ALongWait_LowersMood_AndWritesWhatTheyWaited()
        {
            var (system, world, v) = Queued();
            v.Patience = 33; // accepts 9.95 minutes
            v.QueuedAt = system.MotionSeconds - 18 * 60;
            var before = v.Mood;
            RunUntilBoarded(system, world, v, At(10));
            Assert.Less(v.Mood, before);
            var thought = v.Thoughts.NewestFirst().First(t => t.Kind == ThoughtKind.LongWait);
            Assert.AreEqual("Waited 18 minutes at Lift 1.", system.Text(thought));
            Assert.IsFalse(thought.Positive);
        }

        [Test]
        public void AShortWait_RaisesMoodOnce_AndARideWithoutEventsChangesNothing()
        {
            var (system, world, v) = Queued();
            RunUntilBoarded(system, world, v, At(10));
            var after = v.Mood;
            Assert.Greater(after, 65f);
            Assert.AreEqual(ThoughtKind.ShortWait, v.Thoughts.NewestFirst().First().Kind);
            var t = At(10) + 600;
            for (var i = 0; i < 30 && v.State == VisitorState.Riding; i++)
            {
                system.Step(world, t, t + 6, 0.1);
                t += 6;
            }

            Assert.AreEqual(after, v.Mood, "no event while riding");
        }

        [Test]
        public void GoodRuns_AndStuck_ChangeMoodByTheTuning()
        {
            var (system, world, v) = Queued();
            var tuning = system.Tuning;
            var start = v.Mood;
            system.Think(v, At(11), ThoughtKind.GoodRun, ThoughtSubjectKind.Slope, 1, 0, true, tuning.GoodRunMood);
            Assert.AreEqual(start + 3f, v.Mood);
            system.Think(v, At(11), ThoughtKind.Stuck, ThoughtSubjectKind.StuckPlace, 5, 0, false, -tuning.StuckMood);
            Assert.AreEqual(start + 3f - 15f, v.Mood);
            system.Think(v, At(12), ThoughtKind.Stuck, ThoughtSubjectKind.StuckPlace, 6, 0, false, -100f);
            Assert.AreEqual(0f, v.Mood, "clamped");
        }

        [Test]
        public void TooDifficult_ReadsAsAComplaintAboutTheSlope_AndCountsUnderPistes()
        {
            Assert.AreEqual("Wiese is too difficult for me.", ThoughtKinds.Sentence(ThoughtKind.TooDifficult, 0, "Wiese"));
            Assert.AreEqual("Wiese is too difficult", ThoughtKinds.Summary(ThoughtKind.TooDifficult, "Wiese"));
            Assert.IsTrue(ReviewTopics.TryTopicOf(ThoughtKind.TooDifficult, out var topic));
            Assert.AreEqual(ReviewTopic.Pistes, topic);
            var tuning = VisitorTuning.CreateDefault();
            Assert.AreEqual(8f, tuning.TooDifficultMood);
            Assert.AreEqual(0.5f, tuning.TooDifficultPace);
        }

        [Test]
        public void AnIntermediate_FinishingARedRun_RaisesMood_AndAnEasyOneLowersIt()
        {
            var network = VisitorTestWorld.Loop(PisteColour.Red, VisitorTestWorld.Hotel(1, 1000f, 200f));
            var (system, world) = VisitorSim.HotelWorld(network: network);
            var group = system.Spawn(world, VisitorKind.StayGuest, world.AccommodationList[0], 1, 3, At(10));
            var v = system.Registry.Find(group.Members[0]);
            v.Skill = VisitorSkill.Intermediate;
            system.DropAt(world, v.Id, world.Network.Zone(1), At(10));
            var t = At(10);
            for (var i = 0; i < 4000 && !v.Thoughts.Items.Any(x => x.Kind == ThoughtKind.GoodRun); i++)
            {
                system.Step(world, t, t + 6, 0.1);
                t += 6;
            }

            Assert.IsTrue(v.Thoughts.Items.Any(x => x.Kind == ThoughtKind.GoodRun), "a good run");
            Assert.Greater(v.Mood, 68f, "the arrival gave 68, the run adds 3");

            var green = VisitorTestWorld.Loop(PisteColour.Green, VisitorTestWorld.Hotel(1, 1000f, 200f));
            var (system2, world2) = VisitorSim.HotelWorld(network: green);
            var group2 = system2.Spawn(world2, VisitorKind.StayGuest, world2.AccommodationList[0], 1, 3, At(10));
            var easy = system2.Registry.Find(group2.Members[0]);
            easy.Skill = VisitorSkill.Intermediate;
            system2.DropAt(world2, easy.Id, world2.Network.Zone(1), At(10));
            var easyBefore = easy.Mood;
            t = At(10);
            for (var i = 0; i < 4000 && !easy.Thoughts.Items.Any(x => x.Kind == ThoughtKind.EasyRun); i++)
            {
                system2.Step(world2, t, t + 6, 0.1);
                t += 6;
            }

            Assert.IsTrue(easy.Thoughts.Items.Any(x => x.Kind == ThoughtKind.EasyRun), "an easy run");
            Assert.Less(easy.Mood, easyBefore);
        }

        [Test]
        public void ArrivingAtAHotel_PricedAtItsValue_IsNice_AndMoodDoesNotMoveReputation()
        {
            var (system, world) = VisitorSim.HotelWorld();
            var group = system.Spawn(world, VisitorKind.StayGuest, world.AccommodationList[0], 2, 3, At(10));
            foreach (var id in group.Members)
            {
                var v = system.Registry.Find(id);
                Assert.AreEqual(ThoughtKind.ArrivalNice, v.Thoughts.NewestFirst().First().Kind);
                Assert.AreEqual(68f, v.Mood);
                Assert.AreEqual("Nice place, Hotel 1.", system.Text(v.Thoughts.NewestFirst().First()));
            }

            Assert.AreEqual(50f, world.Reputation, "the world's reputation is not read from mood");
        }

        // --- 2.3 spending ------------------------------------------------------------------------------------------

        [Test]
        public void AGroupOfTwoPayingForNights_ShowsHalfEach_AndTodayStartsOverAtNight()
        {
            var (system, world) = VisitorSim.HotelWorld();
            var group = system.Spawn(world, VisitorKind.StayGuest, world.AccommodationList[0], 2, 4, At(10));
            var nights = (long)group.NightlyPriceTaler * 2 * 4;
            foreach (var id in group.Members)
            {
                var v = system.Registry.Find(id);
                Assert.AreEqual(nights / 2 + v.PassesPaidTaler, v.SpentStay);
                Assert.AreEqual(v.SpentStay, v.SpentToday);
            }

            VisitorSim.Run(system, world, At(10), At(21.1), 60);
            foreach (var id in group.Members)
            {
                var v = system.Registry.Find(id);
                Assert.AreEqual(0, v.SpentToday);
                Assert.Greater(v.SpentStay, 0);
            }
        }

        [Test]
        public void ADayReplayed_GivesTheSameMoodsAndThoughts()
        {
            string Run()
            {
                var (system, world) = VisitorSim.HotelWorld(capacity: 80);
                system.Step(world, At(5.9), At(6.1));
                VisitorSim.Run(system, world, At(6.1), At(21.5), 12);
                return string.Join(";", system.Registry.All.Select(v => v.Id + ":" + v.Mood + ":" + string.Join(",", v.Thoughts.Items.Select(t => t.Time + "/" + t.Kind + "/" + t.SubjectId + "/" + t.Value))));
            }

            var first = Run();
            Assert.IsNotEmpty(first);
            Assert.AreEqual(first, Run());
        }
    }
}
