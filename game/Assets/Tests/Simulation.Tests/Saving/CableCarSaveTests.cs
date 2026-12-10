using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mogul.Simulation.Lifts;
using Mogul.Simulation.Lifts.CableCar;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Saving
{
    /// <summary>Cable cars are saved in format 20 (cable car task 3.4, design §10).</summary>
    public sealed class CableCarSaveTests
    {
        private static GameSession Fresh()
        {
            var session = GameSession.FromMap(SaveTestWorld.BaseField().Clone(), SaveTestWorld.Cover());
            session.InPlayArea = _ => true;
            return session;
        }

        /// <summary>A 1,300 m cable car of <paramref name="typeId"/> at x 2000 with one 40 m tower, added as built.</summary>
        public static CableCar AddCableCar(GameSession session, string typeId)
        {
            session.DebugInvent(CableCarCatalogue.ResearchId); // a built cable car was unlocked (a load grants the node anyway)
            var line = new CableCarLine(typeId, new float2(2000f, 300f), new float2(2000f, 1600f), new[] { new CableCarTower(650f, 40) });
            var frame = line.Frame;
            return session.Lifts.AddCableCar(CableCarPath.Build(line, session.TowTerrain),
                new[] { CableCarLine.BaseFootprint(frame), CableCarLine.TopFootprint(frame, line.HorizontalLength) });
        }

        [Test]
        public void SixHundredMetresIntoATripWith70Riders_LoadsAndRunsOnIdentically()
        {
            var session = Fresh();
            var car = AddCableCar(session, CableCarCatalogue.CableCar100Id);
            car.SetTargetSpeed(10f);

            // 70 visitors riding cabin A.
            var home = new VisitorHome(VisitorHomeKind.Hotel, 1, new float2(2000f, 200f), 100, 0.0, "Hotel");
            var riders = new List<int>();
            var group = session.Visitors.Spawn(session.VisitorWorld, VisitorKind.StayGuest, home, 70, 3, session.Calendar.GameSeconds);
            foreach (var id in group.Members)
            {
                var v = session.Visitors.Registry.Find(id);
                v.State = VisitorState.Riding;
                v.LiftId = car.Id;
                v.Carrier = 0;
                riders.Add(id);
            }

            Assert.IsTrue(car.SetRiders(0, 70));
            CableCarSystem.Step(car, 120.0);
            var dt = 1.0 / 30.0;
            while (car.CabinDistance(0) < 600.0)
            {
                CableCarSystem.Step(car, dt);
            }

            Assert.AreEqual(CableCarPhase.Travel, car.State.Phase);
            var json = SaveFormat.ToJson(session.Capture());

            var restored = Fresh();
            restored.RestoreFrom(SaveFormat.FromJson(json));
            Assert.AreEqual(1, restored.Lifts.CableCars.Count);
            var back = restored.Lifts.CableCars[0];
            Assert.AreEqual(car.Id, back.Id);
            Assert.AreEqual(CableCarCatalogue.CableCar100Id, back.Type.Id);
            CollectionAssert.AreEqual(car.Line.Towers, back.Line.Towers);
            Assert.AreEqual(car.Line.Base, back.Line.Base);
            Assert.AreEqual(car.Line.Top, back.Line.Top);
            Assert.AreEqual(10f, back.TargetSpeed);
            Assert.AreEqual(car.State.TripSpeed, back.State.TripSpeed);
            Assert.AreEqual(CableCarPhase.Travel, back.State.Phase);
            Assert.AreEqual(car.CabinDistance(0), back.CabinDistance(0), 1e-9, "600 m into the trip");
            Assert.AreEqual(70, back.RidersOn(0));
            Assert.AreEqual(0, back.RidersOn(1));
            var onBoard = restored.Visitors.Registry.All.Where(v => v.State == VisitorState.Riding && v.LiftId == back.Id && v.Carrier == 0)
                .Select(v => v.Id).OrderBy(i => i).ToList();
            CollectionAssert.AreEqual(riders.OrderBy(i => i).ToList(), onBoard, "the same 70 visitors are on board");
            Assert.AreEqual(car.Occupied.Count, back.Occupied.Count);
            Assert.AreEqual(json, SaveFormat.ToJson(restored.Capture()), "the restored game saves the same");

            for (var i = 0; i < 300; i++)
            {
                CableCarSystem.Step(car, dt);
                CableCarSystem.Step(back, dt);
            }

            Assert.AreEqual(car.CabinDistance(0), back.CabinDistance(0), 1e-9, "and runs on the same");
        }

        [Test]
        public void ASaveFromBeforeCableCars_LoadsWithNone()
        {
            var file = Path.Combine(SaveMigrationTests.FixturesFolder, "v19.mgl");
            var (header, snapshot) = SaveFormat.Decode(File.ReadAllBytes(file));
            Assert.AreEqual(19, header.FormatVersion);
            Assert.IsNotNull(snapshot.CableCars);
            Assert.AreEqual(0, snapshot.CableCars.Count);
            var session = GameSession.Restore(snapshot, SaveTestWorld.BaseField(), SaveTestWorld.Cover());
            Assert.AreEqual(0, session.Lifts.CableCars.Count);
        }
    }
}
