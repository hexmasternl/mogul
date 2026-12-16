using System.Linq;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Visitors
{
    /// <summary>Saving lessons (game-play-ski-school-lessons task 6.1): mid-lesson round trip and older saves.</summary>
    public sealed class SkiSchoolLessonSaveTests
    {
        private static readonly long Day = VisitorSim.DayOf(2027, 1, 12);

        private static long At(double hour, long day = -1) => VisitorSystem.At(day < 0 ? Day : day, hour);

        private static readonly float2 GardenAt = VisitorSim.HotelAt + new float2(80f, 0f);

        private static (VisitorSystem, FixedVisitorWorld) World()
        {
            var network = ResortNetworkBuilder.Build(new[] { VisitorTestWorld.Lift(1, GardenAt.x, 235f, 335f) },
                new FakeSlopes().Zone(1, GardenAt.x, 343f).Zone(2, GardenAt.x, 222f).Slope(1, PisteColour.Green, 1, 2),
                new[] { VisitorTestWorld.Hotel(1, VisitorSim.HotelAt.x, VisitorSim.HotelAt.y), VisitorTestWorld.Lot(1, VisitorSim.LotAt.x, VisitorSim.LotAt.y) },
                p => p.y < 215f);
            var (system, world) = VisitorSim.HotelWorld(40, network);
            system.Tuning.ArrivalShare = 0f;
            system.Tuning.Catchment = 0f;
            system.Tuning.LiftHours.OpenHour = 9f;
            system.Tuning.LiftHours.EarlyQueueHour = 9f;
            system.Tuning.GoOutLatestHour = 9.2f;
            for (var i = 0; i < 3; i++)
            {
                system.Spawn(world, VisitorKind.StayGuest, world.AccommodationList[0], 4, 7, At(19.0, Day - 1));
            }

            var n = 0;
            foreach (var v in system.Registry.All)
            {
                v.SetSkillPoints(n++ % 3 == 0 ? 4 : 13); // one garden group and loop groups
                v.Lesson = n % 5 == 0 ? LessonType.Private : LessonType.AdultGroup;
                v.Rental = false;
            }

            world.SchoolList.Add(new LessonSchool(1, VisitorSim.HotelAt + new float2(40f, 0f), 4, "Ski school", GardenAt, 0f));
            return (system, world);
        }

        private static VisitorSystem SaveAndLoad(VisitorSystem system)
        {
            var s = new SaveSnapshot();
            system.CaptureInto(s);
            var loaded = new VisitorSystem(system.Tuning);
            loaded.RestoreFrom(SaveFormat.FromJson(SaveFormat.ToJson(s)));
            return loaded;
        }

        private static string Json(VisitorSystem system)
        {
            var s = new SaveSnapshot();
            system.CaptureInto(s);
            return SaveFormat.ToJson(s);
        }

        [Test]
        public void SaveMidLesson_TheSamePupilsFinishAtTheSameTime_WithTheSameSkill()
        {
            var (a, world) = World();
            a.LessonPrices[LessonType.Private] = 150;
            VisitorSim.Run(a, world, At(19.0, Day - 1), At(11.4), 10);
            Assert.IsTrue(a.Registry.All.Any(v => v.LessonPhase == LessonPhase.Loop), "a group is on its loop at the save");
            Assert.IsTrue(a.Registry.All.Any(v => v.LessonPhase == LessonPhase.Garden), "and one in the garden");

            var b = SaveAndLoad(a);
            Assert.AreEqual(Json(a), Json(b), "the save holds everything");
            Assert.AreEqual(150, b.LessonPrices[LessonType.Private]);

            var finishedA = new System.Collections.Generic.List<(long, int, int)>();
            var finishedB = new System.Collections.Generic.List<(long, int, int)>();
            long now = 0;
            a.LessonFinished += (id, gain) => finishedA.Add((now, id, gain));
            b.LessonFinished += (id, gain) => finishedB.Add((now, id, gain));
            for (var t = At(11.4); t < At(15.0); t += 10)
            {
                now = t + 10;
                a.Step(world, t, t + 10);
                b.Step(world, t, t + 10);
            }

            Assert.IsNotEmpty(finishedA);
            CollectionAssert.AreEqual(finishedA, finishedB);
            CollectionAssert.AreEqual(a.Registry.All.Select(v => v.SkillPoints), b.Registry.All.Select(v => v.SkillPoints));
            Assert.AreEqual(Json(a), Json(b), "and run on identically");
        }

        [Test]
        public void AnOlderSave_LoadsWithMiddleOfBandPoints_DefaultPrices_AndNoSessions()
        {
            var (a, world) = World();
            VisitorSim.Run(a, world, At(19.0, Day - 1), At(8.0), 10);
            var s = new SaveSnapshot();
            a.CaptureInto(s);
            s.Visitors.Lessons = null; // what a format 25 save holds
            foreach (var v in s.Visitors.Visitors)
            {
                v.SkillPoints = -1;
                v.Lesson = "";
                v.Skill = VisitorSkill.Intermediate.ToString();
            }

            var once = new VisitorSystem(a.Tuning);
            once.RestoreFrom(SaveFormat.FromJson(SaveFormat.ToJson(s)));
            once.FillMissingBudgets(_ => default);
            var twice = new VisitorSystem(a.Tuning);
            twice.RestoreFrom(SaveFormat.FromJson(SaveFormat.ToJson(s)));
            twice.FillMissingBudgets(_ => default);

            Assert.IsTrue(once.Registry.All.All(v => v.SkillPoints == 52 && v.Skill == VisitorSkill.Intermediate));
            Assert.AreEqual(55, once.LessonPrices[LessonType.AdultGroup]);
            Assert.IsEmpty(once.LessonSessions);
            Assert.AreEqual(0, once.Income.SkiSchoolSeason);
            CollectionAssert.AreEqual(once.Registry.All.Select(v => v.Lesson), twice.Registry.All.Select(v => v.Lesson), "deterministic");
            Assert.IsTrue(once.Registry.All.All(v => v.Lesson == LessonType.None), "Intermediates want no lessons");
        }
    }
}
