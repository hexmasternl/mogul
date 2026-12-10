using System.IO;
using System.Linq;
using Mogul.Simulation.Grooming;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Simulation.Time;
using Mogul.Tests.Maintenance;
using Mogul.Tests.Saving;
using NUnit.Framework;
using static Mogul.Tests.Grooming.GroomingTestWorld;

namespace Mogul.Tests.Grooming
{
    /// <summary>slope-grooming "Grooming is saved" (task 6.1).</summary>
    public sealed class GroomingSaveTests
    {
        private static GameSession RoundTrip(GameSession session) =>
            GameSession.Restore(SaveFormat.FromJson(SaveFormat.ToJson(session.Capture())), MaintenanceTestWorld.ValleyAndSlope(), new MapCover());

        [Test]
        public void RoundTrip_KeepsTheSwitch_LastGroomed_MogulLevel_BuildDate_AndAWinchGroomer()
        {
            var session = NightRunStepTests.Resort(2, out var slopes);
            var garage = session.ServiceBuildings.All[0].Id;
            session.Research.Invent(GroomingRules.GroomingBasicsResearchId);
            session.Research.Invent(GroomingRules.WinchResearchId);
            Assert.That(session.ConvertToWinchGroomer(garage, 1), Is.EqualTo(WinchConversionResult.Converted));
            session.SetSlopeGrooming(slopes[0].Id, false);
            session.Grooming.Of(slopes[0].Id).LastGroomedDay = Day(12, 2);
            session.Calendar.Set(At(12, 8, 10));
            var level = session.Grooming.MogulLevel(slopes[0].Id);

            var loaded = RoundTrip(session);

            var g = loaded.Grooming.Of(slopes[0].Id);
            Assert.That(g.GroomingOn, Is.False);
            Assert.That(g.LastGroomedDay, Is.EqualTo(Day(12, 2)));
            Assert.That(g.BuiltOnDay, Is.EqualTo(Day(11, 28)));
            Assert.That(loaded.SlopeNetwork.FindSlope(slopes[0].Id).BuiltOnDay, Is.EqualTo(Day(11, 28)));
            Assert.That(loaded.Grooming.MogulLevel(slopes[0].Id), Is.EqualTo(level).And.EqualTo(1));
            Assert.That(loaded.Grooming.Of(slopes[1].Id).GroomingOn, Is.True);
            Assert.That(loaded.Grooming.GroomersAt(garage).Count(x => x.Kind == GroomerKind.Winch), Is.EqualTo(1));
        }

        [Test]
        public void ASaveDuringTheNight_KeepsTheRun_AndGroomsTheSameSlopes()
        {
            var session = NightRunStepTests.Resort(6, out _);
            session.Grooming.Step(At(12, 3, 18, 59), At(12, 3, 19));
            session.Calendar.Set(At(12, 3, 19, 10));
            var loaded = RoundTrip(session);

            Assert.That(loaded.Grooming.CurrentRun, Is.Not.Null);
            string Describe(NightGroomingRun r) => string.Join(";", r.Routes.Select(x => x.GarageId + "." + x.Index + ":" +
                string.Join(",", x.Legs.Select(l => l.SlopeId + "@" + l.GroomEndSeconds.ToString("R")))));
            Assert.That(Describe(loaded.Grooming.CurrentRun), Is.EqualTo(Describe(session.Grooming.CurrentRun)));

            session.Grooming.Step(At(12, 3, 19, 10), At(12, 4, 8));
            loaded.Grooming.Step(At(12, 3, 19, 10), At(12, 4, 8));
            CollectionAssert.AreEqual(session.Grooming.Slopes.Select(x => x.LastGroomedDay).ToArray(), loaded.Grooming.Slopes.Select(x => x.LastGroomedDay).ToArray());
        }

        [Test]
        public void AnOlderSave_LoadsWithGroomingOn_MogulLevel0_AndLastGroomedTheLoadedDate()
        {
            var file = Path.Combine(SaveMigrationTests.FixturesFolder, "v31.mgl");
            var (header, snapshot) = SaveFormat.Decode(File.ReadAllBytes(file));
            Assert.That(header.FormatVersion, Is.EqualTo(31));
            Assert.That(snapshot.Grooming, Is.Null, "no grooming data before format 32");
            Assert.That(snapshot.Slopes, Is.Not.Empty, "the fixture has slopes");

            var loaded = GameSession.Restore(snapshot, SaveTestWorld.BaseField(), SaveTestWorld.Cover());

            var today = GameCalendar.DayIndexAt(loaded.Calendar.GameSeconds);
            foreach (var slope in loaded.SlopeNetwork.Slopes)
            {
                var g = loaded.Grooming.Of(slope.Id);
                Assert.That(g.GroomingOn, Is.True);
                Assert.That(g.LastGroomedDay, Is.EqualTo(today));
                Assert.That(g.BuiltOnDay, Is.Null, "build date unknown");
                Assert.That(loaded.Grooming.MogulLevel(slope.Id), Is.EqualTo(0));
            }
        }
    }
}
