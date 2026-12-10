using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Session;
using Mogul.Simulation.Slopes;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Tests.Maintenance;
using NUnit.Framework;
using Unity.Mathematics;
using static Mogul.Tests.Grooming.GroomingTestWorld;

namespace Mogul.Tests.Grooming
{
    /// <summary>slope-grooming "Last groomed date" and the run through the night (task 2.3).</summary>
    public sealed class NightRunStepTests
    {
        /// <summary>A valley with a garage, <paramref name="mechanics"/> mechanics there and <paramref name="slopes"/> 900 m × 60 m slopes on the hill, clock at 3 December 18:00.</summary>
        public static GameSession Resort(int slopes, out List<Slope> built, bool garage = true, int mechanics = 2)
        {
            var session = GameSession.FromMap(MaintenanceTestWorld.ValleyAndSlope(), new MapCover());
            session.InPlayArea = _ => true;
            session.Calendar.Set(At(11, 28, 10));
            built = new List<Slope>();
            for (var i = 0; i < slopes; i++)
            {
                built.Add(BuildSlope(session, 300f + i * 120f, 1500f, 600f, 60f));
            }

            if (garage)
            {
                var g = MaintenanceTestWorld.Garage(session, new float2(1200f, 150f));
                for (var i = 0; i < mechanics; i++)
                {
                    new Mogul.Simulation.Maintenance.HireMechanicCommand(g.Id).Execute(session); // drivers for its 2 groomers
                }
            }

            session.Calendar.Set(At(12, 3, 18));
            return session;
        }

        private static void Run(GameSession session, long to, long step)
        {
            var t = session.Calendar.GameSeconds;
            while (t < to)
            {
                var next = System.Math.Min(to, t + step);
                session.Grooming.Step(t, next);
                t = next;
            }

            session.Calendar.Set(to);
        }

        [Test]
        public void SlopeFinishedAfterMidnight_HasTheEveningsDateAsLastGroomed()
        {
            var session = Resort(10, out var slopes);
            Run(session, At(12, 3, 19), 60);
            var run = session.Grooming.CurrentRun;
            Assert.That(run, Is.Not.Null, "planned at 19:00");
            var late = run.Routes.SelectMany(r => r.Legs).Where(l => l.GroomEndSeconds > At(12, 4, 0)).ToList();
            Assert.That(late, Is.Not.Empty, "some slope ends after midnight");

            Run(session, At(12, 4, 8), 60);

            Assert.That(session.Grooming.CurrentRun, Is.Null, "the run ends at 08:00");
            foreach (var leg in late)
            {
                Assert.That(session.Grooming.Of(leg.SlopeId).LastGroomedDay, Is.EqualTo(Day(12, 3)));
            }

            Assert.That(run.Routes.All(r => r.HomeAtSeconds <= At(12, 4, 8)), Is.True);
        }

        [Test]
        public void SlopeIsGroomedWhenItsLegEnds_NotBefore()
        {
            var session = Resort(1, out var slopes);
            Run(session, At(12, 3, 19), 60);
            var leg = session.Grooming.CurrentRun.Routes.SelectMany(r => r.Legs).Single();
            Run(session, (long)leg.GroomEndSeconds - 1, 30);
            Assert.That(session.Grooming.Of(slopes[0].Id).EverGroomed, Is.False);
            Run(session, (long)leg.GroomEndSeconds + 1, 30);
            Assert.That(session.Grooming.Of(slopes[0].Id).EverGroomed, Is.True);
            Assert.That(session.Grooming.Of(slopes[0].Id).LastGroomedDay, Is.EqualTo(Day(12, 3)));
        }

        [TestCase(6L)]
        [TestCase(600L)]
        [TestCase(3960L)]
        public void Results_AreTheSame_AtEveryStepSize(long step)
        {
            var reference = Resort(14, out _);
            Run(reference, At(12, 6, 9), 60);
            var session = Resort(14, out _);
            Run(session, At(12, 6, 9), step);

            CollectionAssert.AreEqual(reference.Grooming.Slopes.Select(g => g.LastGroomedDay).ToArray(),
                session.Grooming.Slopes.Select(g => g.LastGroomedDay).ToArray());
        }

        [Test]
        public void SessionAdvance_GroomsThroughTheFastForwardedNight()
        {
            var session = Resort(2, out var slopes);
            session.Calendar.Set(At(12, 3, 18, 59));
            while (session.Calendar.GameSeconds < At(12, 4, 8))
            {
                session.Advance(session.Clock.StepSeconds);
            }

            Assert.That(slopes.All(s => session.Grooming.Of(s.Id).LastGroomedDay == Day(12, 3)), Is.True);
        }

        [Test]
        public void NoGarage_NightPasses_NothingIsGroomed()
        {
            var session = Resort(2, out var slopes, garage: false);
            Run(session, At(12, 4, 8), 600);
            Assert.That(slopes.All(s => session.Grooming.Of(s.Id).LastGroomedDay == Day(11, 28)), Is.True);
        }
    }
}
