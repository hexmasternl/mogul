using System.Linq;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Lifts.Detachable;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Resort;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Services;
using Mogul.Simulation.Services.SkiSchool;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Tests.Lifts;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Saving
{
    /// <summary>
    /// A rich game for the save tests (game-save-game design §2): every lift type, an apartment, cleared trees and
    /// rocks, a flatten, a renamed resort and an advanced clock, on a 10° slope.
    /// </summary>
    public static class SaveTestWorld
    {
        public static readonly float2 FlattenSpot = new float2(400f, 1600f);

        public static HeightField BaseField() => ChairLiftTestLines.Slope(10f);

        public static MapCover Cover()
        {
            var cover = new MapCover();
            for (var i = 0; i < 12; i++)
            {
                cover.Trees.Add(new TreePlacement { Position = new float2(1800f + (i % 2 == 0 ? 2f : -2f), 320f + i * 20f), Scale = 1f }); // in the tow corridor
            }

            cover.Trees.Add(new TreePlacement { Position = FlattenSpot + new float2(3f, 4f), Scale = 1f });
            cover.Trees.Add(new TreePlacement { Position = new float2(2200f, 2200f), Scale = 1f });
            cover.Rocks.Add(new RockPlacement { Position = FlattenSpot + new float2(-5f, 6f), Scale = 1f });
            cover.Rocks.Add(new RockPlacement { Position = new float2(2250f, 2250f), Scale = 1f });
            return cover;
        }

        /// <summary>The rich session on a fresh copy of <see cref="BaseField"/>; <paramref name="baseField"/> is the unedited map.</summary>
        public static GameSession Rich(out HeightField baseField, out MapCover cover, int steps = 437)
        {
            baseField = BaseField();
            cover = Cover();
            var session = GameSession.FromMap(baseField.Clone(), cover);
            session.InPlayArea = _ => true;
            session.SetResort(ResortIdentity.NewGame(new string[0]));
            Assert.AreEqual(ResortRenameResult.Renamed, session.Rename("Alpenrose", new string[0]));

            session.DebugInvent(Mogul.Simulation.Research.ResearchCatalogue.TripleChairLiftId); // the save carries an invented node (game-play-research-panel)
            session.DebugInvent("research.lifts.detachable-quad"); // the Detachable Quad below is added directly; a load grants its node anyway (game-play-tbar-start-lift design §4)
            var tow = new BuildTowLiftCommand(TowLiftCatalogue.TBarId, new float2(1800f, 300f), new float2(1800f, 600f)).Execute(session);
            Assert.IsTrue(tow.Built, "the T-bar is built: " + string.Join(", ", tow.Plan.Issues));
            Assert.Greater(tow.Plan.ClearedTrees.Length, 0, "it clears trees");

            var chairLine = new ChairLiftLine(ChairLiftCatalogue.DoubleId, new float2(600f, 200f), new float2(600f, 700f),
                new[] { new ChairTower(170f, 10), new ChairTower(340f, 10) });
            session.Lifts.AddChairLift(ChairCablePath.Build(chairLine, session.Field));
            var detachLine = new DetachableLiftLine(DetachableLiftCatalogue.QuadId, new float2(1000f, 200f), new float2(1000f, 1000f),
                new[] { new ChairTower(260f, 12), new ChairTower(530f, 12) });
            session.Lifts.AddDetachableLift(DetachableCablePath.Build(detachLine, session.Field)).SetCovers(true);

            var flatten = session.Flatten(session.PlanFlatten(FlattenSpot, 24f));
            Assert.IsTrue(flatten.Applied, "the flatten is applied: " + string.Join(", ", flatten.Issues));

            var design = ApartmentCatalogue.All.First();
            var apartment = new BuildApartmentCommand(design.Id, new float2(1400f, 1800f), 15f).Execute(session);
            Assert.IsTrue(apartment.Built, "the apartment is built: " + apartment.Placement.Issue);

            session.Lifts.TowLifts[0].SetTargetSpeed(2.5f);
            session.Lifts.ChairLifts[0].Stop();
            session.PassPrices.Set(Mogul.Simulation.Economy.PassPrices.SevenDayId, 230);
            session.BalanceTaler = 987_654;
            for (var i = 0; i < steps; i++)
            {
                session.Step();
                session.Clock.Advance(session.Clock.StepSeconds);
            }

            session.Clock.Advance(0.037);
            var lift = session.Lifts.TowLifts[0];
            for (var i = 0; i < lift.CarrierCount; i += 3)
            {
                lift.SetRidden(i, true);
            }

            return session;
        }

        /// <summary>Where <see cref="RichWithServices"/> flattens ground for the Maintenance garage.</summary>
        public static readonly float2 GarageSpot = new float2(2000f, 1200f);

        /// <summary>
        /// <see cref="Rich"/> plus a Maintenance garage on a 36 m flatten at <see cref="GarageSpot"/> and a Rescue station
        /// on the flatten at <see cref="FlattenSpot"/> (format version 2; the slope itself is too steep for them).
        /// </summary>
        public static GameSession RichWithServices(out HeightField baseField, out MapCover cover)
        {
            var session = Rich(out baseField, out cover);
            var flatten = session.Flatten(session.PlanFlatten(GarageSpot, 36f));
            Assert.IsTrue(flatten.Applied, "the garage's flatten is applied: " + string.Join(", ", flatten.Issues));
            var garage = new BuildServiceBuildingCommand(ServiceBuildingCatalogue.MaintenanceGarageId, GarageSpot, 0f).Execute(session);
            Assert.IsTrue(garage.Built, "the garage is built: " + garage.Placement.Issue);
            var rescue = new BuildServiceBuildingCommand(ServiceBuildingCatalogue.RescueStationId, FlattenSpot, 0f).Execute(session);
            Assert.IsTrue(rescue.Built, "the rescue station is built: " + rescue.Placement.Issue);
            return session;
        }

        /// <summary>Where <see cref="RichWithSkiSchool"/> builds its ski garden (on the 10° slope itself).</summary>
        public static readonly float2 SkiGardenSpot = new float2(2300f, 1700f);

        /// <summary>Where <see cref="RichWithSkiSchool"/> flattens ground for its ski school.</summary>
        public static readonly float2 SkiSchoolSpot = new float2(2300f, 1400f);

        /// <summary>
        /// <see cref="RichWithServices"/> plus a ski garden at <see cref="SkiGardenSpot"/> and a ski school with 5
        /// instructors on a 24 m flatten at <see cref="SkiSchoolSpot"/> (format version 3).
        /// </summary>
        public static GameSession RichWithSkiSchool(out HeightField baseField, out MapCover cover)
        {
            var session = RichWithServices(out baseField, out cover);
            var garden = new BuildSkiGardenCommand(SkiGardenSpot, 15f).Execute(session);
            Assert.IsTrue(garden.Built, "the ski garden is built: " + garden.Placement.Issue);
            var flatten = session.Flatten(session.PlanFlatten(SkiSchoolSpot, 24f));
            Assert.IsTrue(flatten.Applied, "the school's flatten is applied: " + string.Join(", ", flatten.Issues));
            var school = new BuildSkiSchoolCommand(SkiSchoolSpot, 0f).Execute(session);
            Assert.IsTrue(school.Built, "the ski school is built: " + school.Placement.Issue);
            Assert.IsTrue(new HireInstructorCommand(school.School.Id).Execute(session));
            Assert.IsTrue(new HireInstructorCommand(school.School.Id).Execute(session));
            return session;
        }

        /// <summary>The Presentation-side parts a save also carries.</summary>
        public static void AddPresentation(SaveSnapshot s)
        {
            s.Map = new MapRef { Id = "test-slope", HeightsCrc = 0x1234abcd };
            s.Snow = new SnowSnapshot { NewSnowCm = 12.5f };
            s.View = new ViewSnapshot { HasView = true, Focus = new Vec2 { X = 1980f, Y = 1000f }, Heading = 15f, Pitch = 25f, Distance = 450f };
        }

        public static void CopyPresentation(SaveSnapshot from, SaveSnapshot to)
        {
            to.Map = from.Map;
            to.Snow = from.Snow;
            to.View = from.View;
        }

        public static SaveHeader Header(GameSession session) => new SaveHeader
        {
            Name = session.Resort.Name,
            Slug = session.Resort.Slug,
            GameVersion = "0.0.0-test",
            SavedAtUtc = "2026-12-04T10:00:00Z",
            GameTime = session.Clock.SimulatedSeconds,
            MapId = "test-slope",
            Mode = session.Mode.ToString(),
            ScenarioName = session.Setup.Scenario?.Name ?? "",
        };
    }
}
