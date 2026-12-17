using System.Linq;
using Mogul.Simulation.Grooming;
using Mogul.Simulation.Maintenance;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Tests.Maintenance;
using NUnit.Framework;
using static Mogul.Tests.Grooming.GroomingTestWorld;

namespace Mogul.Tests.Grooming
{
    /// <summary>Saving groomer drivers and the shortfall flags (game-play-mechanic-pool task 4.1).</summary>
    public sealed class DriverSaveTests
    {
        private static GameSession RoundTrip(GameSession session) =>
            GameSession.Restore(SaveFormat.FromJson(SaveFormat.ToJson(session.Capture())), MaintenanceTestWorld.ValleyAndSlope(), new MapCover());

        /// <summary>Two garages, 14 slopes, 3 mechanics at the first garage, the clock at 23:00 on 3 December.</summary>
        private static GameSession At2300()
        {
            var session = GroomerDriverTests.TwoGarages(14, out var a, out _);
            for (var i = 0; i < 3; i++)
            {
                new HireMechanicCommand(a.Id).Execute(session);
            }

            GroomerDriverTests.Step(session, At(12, 3, 23), 120);
            return session;
        }

        [Test]
        public void SavedAt2300_KeepsEveryDriver_TheFlags_AndTheCounts()
        {
            var session = At2300();
            Assert.AreEqual(3, session.Grooming.Drivers.Count);
            session.Grooming.Slopes.First().LastNightResult = GroomingNightResult.NoDriver; // as on a night it was skipped with a groomer parked
            var flagged = session.Grooming.Slopes.Where(g => g.LastNightResult == GroomingNightResult.NoDriver).Select(g => g.SlopeId).ToList();
            Assert.That(flagged, Is.Not.Empty);

            var loaded = RoundTrip(session);

            Assert.AreEqual(3, loaded.Grooming.Drivers.Count);
            foreach (var d in session.Grooming.Drivers)
            {
                var e = loaded.Grooming.DriverOf(d.GarageId, d.Index);
                Assert.IsNotNull(e);
                Assert.AreEqual(d.MechanicId, e.MechanicId);
                Assert.AreEqual(d.HomeGarageId, e.HomeGarageId);
                Assert.AreEqual(d.From, e.From);
                Assert.AreEqual(d.GroomerHome, e.GroomerHome);
                Assert.AreEqual(d.MechanicHome, e.MechanicHome);
                Assert.AreEqual(d.RideInSeconds, e.RideInSeconds, 1e-9);
                Assert.AreEqual(d.RideBackSeconds, e.RideBackSeconds, 1e-9);
                Assert.AreEqual(MechanicActivity.DrivingGroomer, loaded.Mechanics.Find(d.MechanicId).Activity);
            }

            CollectionAssert.AreEqual(flagged, loaded.Grooming.Slopes.Where(g => g.LastNightResult == GroomingNightResult.NoDriver).Select(g => g.SlopeId).ToList());
            Assert.AreEqual(4, loaded.Grooming.GroomersLastNight);
            Assert.AreEqual(3, loaded.Grooming.DriversLastNight);
            Assert.IsFalse(new DismissMechanicCommand(session.Grooming.Drivers[0].MechanicId).Execute(loaded), "still driving tonight");
        }

        [Test]
        public void SavedAt2300_FinishesTheNightLikeTheGameThatWasNotSaved()
        {
            var session = At2300();
            var loaded = RoundTrip(session);

            GroomerDriverTests.Step(session, At(12, 4, 8), 120);
            GroomerDriverTests.Step(loaded, At(12, 4, 8), 120);

            CollectionAssert.AreEqual(
                session.Grooming.Slopes.Select(g => (g.SlopeId, g.LastGroomedDay, g.LastNightResult == GroomingNightResult.NoDriver)).ToList(),
                loaded.Grooming.Slopes.Select(g => (g.SlopeId, g.LastGroomedDay, g.LastNightResult == GroomingNightResult.NoDriver)).ToList());
            Assert.IsTrue(loaded.Mechanics.All.All(m => m.Activity == MechanicActivity.Idle && m.Position.Equals(m.Home)), "home by 08:00");
        }

        [Test]
        public void AnOlderSave_LoadsWithNoDrivers_AndFlagsFalse()
        {
            var session = At2300();
            var snapshot = session.Capture();
            snapshot.Grooming.Run.Drivers = null; // as written before game-play-mechanic-pool
            snapshot.Grooming.GroomersLastNight = 0;
            snapshot.Grooming.DriversLastNight = 0;
            foreach (var s in snapshot.Grooming.Slopes)
            {
                s.MissedForLackOfDriver = false;
            }

            var json = SaveFormat.ToJson(snapshot).Replace("\"MissedForLackOfDriver\":false,", string.Empty).Replace(",\"MissedForLackOfDriver\":false", string.Empty);
            var loaded = GameSession.Restore(SaveFormat.FromJson(json), MaintenanceTestWorld.ValleyAndSlope(), new MapCover());

            Assert.AreEqual(0, loaded.Grooming.Drivers.Count);
            Assert.IsTrue(loaded.Grooming.Slopes.All(g => g.LastNightResult != GroomingNightResult.NoDriver));
            Assert.IsNotNull(loaded.Grooming.CurrentRun, "the run in progress goes on");
        }
    }
}
