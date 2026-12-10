using System.IO;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Lifts.Detachable;
using Mogul.Simulation.Lifts.Gondola;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Saving
{
    /// <summary>Gondolas are saved in format 19 (gondola task 7.1, design §7).</summary>
    public sealed class GondolaSaveTests
    {
        private static GameSession Fresh()
        {
            var session = GameSession.FromMap(SaveTestWorld.BaseField().Clone(), SaveTestWorld.Cover());
            session.InPlayArea = _ => true;
            return session;
        }

        /// <summary>A 1,100 m gondola of <paramref name="typeId"/> at x 2700 with a mid-station 550 m along.</summary>
        public static GondolaLift AddWithMidStation(GameSession session, string typeId)
        {
            session.DebugInvent(GondolaLiftCatalogue.ResearchId); // a built gondola was unlocked (a load grants the node anyway)
            var line = new GondolaLiftLine(typeId, new float2(2700f, 300f), new float2(2700f, 1400f),
                new[] { new ChairTower(200f, 16), new ChairTower(400f, 18), new ChairTower(700f, 16), new ChairTower(900f, 20) }, 550f);
            return session.Lifts.AddGondolaLift(GondolaCablePath.Build(line, session.Field),
                new[] { new Mogul.Simulation.Lifts.OrientedRect(new float2(2700f, 290f), new float2(0f, 1f), 20f, 6f) });
        }

        [Test]
        public void AGondola10WithAMidStation_LoadsIdentically()
        {
            var session = Fresh();
            var gondola = AddWithMidStation(session, GondolaLiftCatalogue.Gondola10Id);
            Assert.AreEqual(LiftSpeedChangeKind.Set, new SetLiftSpeedCommand(gondola.Id, 4.5f).Execute(session).Kind);
            Assert.IsTrue(gondola.SetCabinColour(3));
            for (var i = 0; i < 600; i++)
            {
                session.Step();
            }

            var boarded = 0;
            for (var c = 0; c < gondola.CabinCount && boarded == 0; c++)
            {
                for (var destination = 0; destination < 3 && boarded == 0; destination++)
                {
                    if (gondola.Board(c, 7, destination))
                    {
                        boarded = gondola.Board(c, -1, destination) ? 2 : 1;
                    }
                }
            }

            Assert.AreEqual(2, boarded, "two riders in a cabin at a station");
            session.Maintenance.SetCondition(gondola.Id, 81.5);
            var json = SaveFormat.ToJson(session.Capture());

            var restored = Fresh();
            restored.RestoreFrom(SaveFormat.FromJson(json));

            Assert.AreEqual(1, restored.Lifts.GondolaLifts.Count);
            var back = restored.Lifts.GondolaLifts[0];
            Assert.AreEqual(gondola.Id, back.Id);
            Assert.AreEqual(GondolaLiftCatalogue.Gondola10Id, back.Type.Id);
            Assert.IsTrue(back.HasMidStation);
            Assert.AreEqual(550f, back.Line.MidStationAlong);
            Assert.AreEqual(4.5f, back.State.TargetSpeed);
            Assert.AreEqual(3, back.CabinColour);
            Assert.AreEqual(gondola.CabinCount, back.CabinCount);
            for (var i = 0; i < gondola.CabinCount; i++)
            {
                Assert.AreEqual(gondola.CabinX(i), back.CabinX(i), 1e-9, "cabin " + i);
                Assert.AreEqual(gondola.RidersOn(i), back.RidersOn(i), "riders of cabin " + i);
            }

            Assert.AreEqual(2, back.TotalRiders);
            Assert.AreEqual(81.5, restored.Maintenance.ConditionOf(back.Id).Percent, 1e-9);
            Assert.AreEqual(gondola.Occupied.Count, back.Occupied.Count);
            Assert.AreEqual(json, SaveFormat.ToJson(restored.Capture()), "the restored game saves the same");

            for (var i = 0; i < 50; i++)
            {
                session.Step();
                restored.Step();
            }

            Assert.AreEqual(gondola.CabinX(0), back.CabinX(0), 1e-6, "and runs on the same");
        }

        [Test]
        public void ASaveFromBeforeGondolas_LoadsWithNone()
        {
            var file = Path.Combine(SaveMigrationTests.FixturesFolder, "v18.mgl");
            var (header, snapshot) = SaveFormat.Decode(File.ReadAllBytes(file));
            Assert.AreEqual(18, header.FormatVersion);
            Assert.IsNotNull(snapshot.GondolaLifts);
            Assert.AreEqual(0, snapshot.GondolaLifts.Count);
            var session = GameSession.Restore(snapshot, SaveTestWorld.BaseField(), SaveTestWorld.Cover());
            Assert.AreEqual(0, session.Lifts.GondolaLifts.Count);
        }
    }
}
