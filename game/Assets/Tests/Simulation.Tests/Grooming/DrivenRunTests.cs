using System.Linq;
using Mogul.Simulation.Maintenance;
using NUnit.Framework;
using static Mogul.Tests.Grooming.GroomingTestWorld;

namespace Mogul.Tests.Grooming
{
    /// <summary>slope-grooming "Night grooming run" with drivers (game-play-mechanic-pool task 2.2).</summary>
    public sealed class DrivenRunTests
    {
        [Test]
        public void NotEnoughDrivers_AtMostThreeGroomersGroom_AndOneStaysParked()
        {
            var session = GroomerDriverTests.TwoGarages(14, out var a, out var b);
            for (var i = 0; i < 3; i++)
            {
                new HireMechanicCommand().Execute(session);
            }

            GroomerDriverTests.Step(session, At(12, 3, 19, 1));

            var run = session.Grooming.CurrentRun;
            Assert.AreEqual(4, session.Grooming.Fleet().Count);
            Assert.AreEqual(3, run.Routes.Count, "only driven groomers take part");
            Assert.AreEqual(3, run.Routes.Count(r => r.Legs.Count > 0));
            foreach (var route in run.Routes)
            {
                Assert.IsNotNull(session.Grooming.DriverOf(route.GarageId, route.Index), "every route has a driver");
            }
        }

        [Test]
        public void NoMechanics_NoSlopeIsGroomed()
        {
            var session = NightRunStepTests.Resort(3, out var slopes, mechanics: 0);
            var before = slopes.Select(s => session.Grooming.Of(s.Id).LastGroomedDay).ToList();

            GroomerDriverTests.Step(session, At(12, 4, 8));

            Assert.IsTrue(slopes.All(s => !session.Grooming.Of(s.Id).EverGroomed));
            CollectionAssert.AreEqual(before, slopes.Select(s => session.Grooming.Of(s.Id).LastGroomedDay).ToList());
        }

        [Test]
        public void DriverFromAnotherGarage_StartsTheGroomerAfterTheRideIn()
        {
            var session = GroomerDriverTests.TwoGarages(14, out var a, out var b);
            for (var i = 0; i < 3; i++)
            {
                new HireMechanicCommand(a.Id).Execute(session);
            }

            GroomerDriverTests.Step(session, At(12, 3, 19, 1));

            var run = session.Grooming.CurrentRun;
            var away = session.Grooming.Drivers.Single(d => d.AtAnotherGarage);
            var route = run.RouteOf(away.GarageId, away.Index);
            Assert.AreEqual(run.StartSeconds + away.RideInSeconds, route.Groomer.ReadyAtSeconds, 1e-6);
            Assert.AreEqual(run.EndSeconds - away.RideBackSeconds, route.Groomer.HomeBySeconds, 1e-6);
            Assert.That(route.Legs, Is.Not.Empty);
            Assert.GreaterOrEqual(route.Legs[0].DepartSeconds, run.StartSeconds + away.RideInSeconds - 1e-6);
            Assert.LessOrEqual(route.HomeAtSeconds, run.EndSeconds - away.RideBackSeconds + 1e-6);
        }

        [Test]
        public void DrivenRun_IsTheSame_WhateverTheGameSpeed()
        {
            var slow = GroomerDriverTests.TwoGarages(14, out var a1, out _);
            var fast = GroomerDriverTests.TwoGarages(14, out var a2, out _);
            for (var i = 0; i < 3; i++)
            {
                new HireMechanicCommand(a1.Id).Execute(slow);
                new HireMechanicCommand(a2.Id).Execute(fast);
            }

            GroomerDriverTests.Step(slow, At(12, 4, 8), 6);
            GroomerDriverTests.Step(fast, At(12, 4, 8), 3960);

            var groomedSlow = slow.Grooming.Slopes.Select(g => (g.SlopeId, g.EverGroomed, g.GroomedAtSeconds)).ToList();
            var groomedFast = fast.Grooming.Slopes.Select(g => (g.SlopeId, g.EverGroomed, g.GroomedAtSeconds)).ToList();
            CollectionAssert.AreEqual(groomedSlow, groomedFast);
            Assert.IsTrue(groomedSlow.Any(g => g.EverGroomed));
            Assert.AreEqual(slow.Grooming.DriversLastNight, fast.Grooming.DriversLastNight);
        }
    }
}
