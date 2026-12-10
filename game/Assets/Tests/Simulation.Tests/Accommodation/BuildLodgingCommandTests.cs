using System;
using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Accommodation.Lodging;
using Mogul.Simulation.Session;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Terrain.Generation;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Accommodation
{
    /// <summary>Building lodging through the session (game-play-chalets-guesthouses-hostels task 2.3).</summary>
    public sealed class BuildLodgingCommandTests
    {
        private static readonly float2 Centre = new float2(60f, 60f);
        private const string SmallChalet = "chalet.small";

        private sealed class Regions : IMapRegions
        {
            private readonly Func<float, float, MapRegion> _classify;

            public Regions(Func<float, float, MapRegion> classify) => _classify = classify;

            public MapRegion Classify(float x, float z) => _classify(x, z);
        }

        /// <summary>Flat ground with 4 trees inside a Small chalet at <see cref="Centre"/> (0–3) and one just outside (4).</summary>
        internal static GameSession Session(float slopeDegrees = 0f)
        {
            var field = ApartmentPlacementTests.Field((x, z) => 1500f + x * math.tan(math.radians(slopeDegrees)), 121);
            var cover = new MapCover();
            var h = LodgingCatalogue.Get(SmallChalet).FootprintM * 0.5f;
            foreach (var p in new[]
                     {
                         Centre, Centre + new float2(2f, 2f), Centre + new float2(-h.x + 0.3f, h.y - 0.3f), Centre + new float2(h.x - 0.3f, -h.y + 0.3f),
                         Centre + new float2(h.x + 0.2f, 0f),
                     })
            {
                cover.Trees.Add(new TreePlacement { Position = p, Scale = 1f });
            }

            return GameSession.FromMap(field, cover);
        }

        [Test]
        public void Build_ChargesThePriceIncludingTrees_RemovesTheTrees_RecordsTheDate()
        {
            var session = Session();
            var before = session.BalanceTaler;
            var events = new List<string>();
            int[] cleared = null;
            session.TreesCleared += t =>
            {
                events.Add("trees");
                cleared = t;
            };
            session.LodgingBuilt += _ => events.Add("lodging");

            var result = new BuildLodgingCommand(SmallChalet, Centre, 0f).Execute(session);

            Assert.IsTrue(result.Built, result.Placement.Issue.ToString());
            Assert.AreEqual(1, session.Lodging.Count);
            var built = session.Lodging.All[0];
            Assert.AreSame(result.Lodging, built);
            Assert.AreEqual(SmallChalet, built.DesignId);
            Assert.AreEqual(Centre, built.Centre);
            Assert.AreEqual(1500f, built.FloorAltitude, 1e-3f);
            Assert.AreEqual(result.Placement.Poles.Length, built.Poles.Length);
            CollectionAssert.AreEqual(new[] { "trees", "lodging" }, events);
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3 }, cleared);
            CollectionAssert.AreEquivalent(new[] { 0, 1, 2, 3 }, session.RemovedTrees.ToArray(), "the tree outside still stands");

            var expected = session.Prices.Rounding.Round(700_000 + 4 * session.Prices.PerTreeTaler);
            Assert.AreEqual(expected, result.Quote.TotalTaler);
            Assert.AreEqual(before - expected, session.BalanceTaler);
            Assert.IsNotNull(session.BuildDates.Of(new StructureRef(StructureKind.Lodging, built.Id)));
        }

        [Test]
        public void Build_BooksTheRunningCostPerHour()
        {
            var session = Session();
            Assert.AreEqual(0.0, session.RunningCostPerHourTaler(), 1e-9, "nothing else costs money on this map");
            var chalet = new BuildLodgingCommand(SmallChalet, Centre, 0f).Execute(session).Lodging;
            Assert.IsNotNull(chalet);
            Assert.AreEqual(30.0, session.RunningCostPerHourTaler(), 1e-9);
            Assert.AreEqual(30.0, session.RunningCostPerHourTaler(new StructureRef(StructureKind.Lodging, chalet.Id)), 1e-9);

            session.Step();
            while (session.Calendar.GameSeconds % 3600 != 0)
            {
                session.Step();
            }

            var afterFirst = session.BalanceTaler;
            var hourStart = session.Calendar.GameSeconds;
            while (session.Calendar.GameSeconds - hourStart < 3600)
            {
                session.Step();
            }

            Assert.AreEqual(afterFirst - 30, session.BalanceTaler, "one full hour's booking");
        }

        [Test]
        public void Facts_NameTheTypeAndSize()
        {
            var session = Session();
            var hostel = new BuildLodgingCommand("hostel.small", Centre, 0f).Execute(session).Lodging;
            var facts = session.Facts.For(new StructureRef(StructureKind.Lodging, hostel.Id));
            Assert.AreEqual("Small hostel", facts.TypeName);
            Assert.AreEqual("Small hostel " + hostel.Id, facts.Name);
            Assert.AreEqual(25.0, facts.RunningCostPerHourTaler, 1e-9);
        }

        [Test]
        public void InvalidBuild_ChangesNothing()
        {
            var session = Session(20f);
            var before = session.BalanceTaler;
            var events = 0;
            session.TreesCleared += _ => events++;
            session.LodgingBuilt += _ => events++;

            var result = new BuildLodgingCommand(SmallChalet, Centre, 0f).Execute(session);

            Assert.IsFalse(result.Built);
            Assert.AreEqual(PlacementIssue.TooSteep, result.Placement.Issue);
            Assert.AreEqual(0, session.Lodging.Count);
            Assert.AreEqual(0, events);
            Assert.IsEmpty(session.RemovedTrees);
            Assert.AreEqual(before, session.BalanceTaler);
        }

        [Test]
        public void HostelOutsideTheValley_IsRefused()
        {
            var session = Session();
            session.Regions = new Regions((x, z) => MapRegion.Mountain);
            var result = new BuildLodgingCommand("hostel.small", Centre, 0f).Execute(session);
            Assert.IsFalse(result.Built);
            Assert.AreEqual(PlacementIssue.OutsideValley, result.Placement.Issue);
            Assert.IsTrue(new BuildLodgingCommand(SmallChalet, Centre, 0f).Execute(session).Built, "a chalet may stand on the mountain");
        }

        [Test]
        public void Unaffordable_ChangesNothing()
        {
            var session = Session();
            session.BalanceTaler = 100_000;
            var result = new BuildLodgingCommand(SmallChalet, Centre, 0f).Execute(session);
            Assert.IsFalse(result.Built);
            Assert.AreEqual(0, session.Lodging.Count);
            Assert.IsEmpty(session.RemovedTrees);
            Assert.AreEqual(100_000, session.BalanceTaler);
        }

        [Test]
        public void CheckAlone_RemovesNoTree()
        {
            var session = Session();
            var r = session.CheckLodging(LodgingCatalogue.Get(SmallChalet), Centre, 0f);
            Assert.IsTrue(r.IsValid);
            Assert.AreEqual(4, r.Trees.Length);
            Assert.IsEmpty(session.RemovedTrees);
        }
    }
}
