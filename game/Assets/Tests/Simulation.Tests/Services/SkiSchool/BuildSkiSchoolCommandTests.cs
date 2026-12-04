using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Services.SkiSchool;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain.Generation;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Services
{
    /// <summary>Building ski gardens and ski schools through the session (assets-ski-school task 2.1).</summary>
    public sealed class BuildSkiSchoolCommandTests
    {
        public static readonly float2 GardenSpot = new float2(300f, 300f);
        public static readonly float2 SchoolSpot = new float2(300f, 200f);

        /// <summary>A 600 m map rising 15 % along Z; trees 0–5 inside a garden at <see cref="GardenSpot"/>, tree 6 outside, tree 7 inside a school at <see cref="SchoolSpot"/>.</summary>
        public static GameSession Session(float gradient = 0.15f)
        {
            var field = ServiceBuildingPlacementTests.Field((x, z) => 1200f + z * gradient);
            var cover = new MapCover();
            var trees = new List<float2>
            {
                GardenSpot, GardenSpot + new float2(5f, 10f), GardenSpot + new float2(-5f, -10f),
                GardenSpot + new float2(9f, 19f), GardenSpot + new float2(-9f, 19f), GardenSpot + new float2(0f, -19f),
                GardenSpot + new float2(11f, 0f),
                SchoolSpot + new float2(2f, 1f),
            };
            foreach (var p in trees)
            {
                cover.Trees.Add(new TreePlacement { Position = p, Scale = 1f });
            }

            return GameSession.FromMap(field, cover);
        }

        [Test]
        public void AValidGarden_IsAdded_ItsTreesRemoved_TreesClearedThenSkiGardenBuilt()
        {
            var session = Session();
            var events = new List<string>();
            int[] cleared = null;
            session.TreesCleared += t =>
            {
                cleared = t;
                events.Add("trees");
            };
            session.SkiGardenBuilt += _ => events.Add("garden");

            var result = new BuildSkiGardenCommand(GardenSpot, 0f).Execute(session);

            Assert.IsTrue(result.Built, result.Placement.Issue.ToString());
            Assert.AreEqual(1, session.SkiGardens.Count);
            var garden = session.SkiGardens.All[0];
            Assert.AreSame(result.Garden, garden);
            Assert.AreEqual(GardenSpot, garden.Centre);
            Assert.AreEqual(0f, garden.YawDegrees);
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 4, 5 }, cleared, "the 6 trees inside, and no others");
            CollectionAssert.AreEquivalent(new[] { 0, 1, 2, 3, 4, 5 }, session.RemovedTrees.ToArray());
            CollectionAssert.AreEqual(new[] { "trees", "garden" }, events);
        }

        [Test]
        public void AnInvalidGarden_ChangesNothing()
        {
            var session = Session(0.4f);
            var raised = 0;
            session.TreesCleared += _ => raised++;
            session.SkiGardenBuilt += _ => raised++;
            var result = new BuildSkiGardenCommand(GardenSpot, 0f).Execute(session);
            Assert.IsFalse(result.Built);
            Assert.AreEqual(SkiPlacementIssue.TooSteep, result.Placement.Issue);
            Assert.AreEqual(0, session.SkiGardens.Count);
            Assert.AreEqual(0, session.RemovedTrees.Count());
            Assert.AreEqual(0, raised);
        }

        [Test]
        public void ASchool_IsRefused_WhileNoGardenExists()
        {
            var session = Session(0.05f);
            var raised = 0;
            session.SkiSchoolBuilt += _ => raised++;
            Assert.AreEqual(SkiPlacementIssue.NoSkiGarden, session.CheckSkiSchool(SchoolSpot, 0f).Issue);
            var result = new BuildSkiSchoolCommand(SchoolSpot, 0f).Execute(session);
            Assert.IsFalse(result.Built);
            Assert.AreEqual(SkiPlacementIssue.NoSkiGarden, result.Placement.Issue);
            Assert.AreEqual(0, session.SkiSchools.Count);
            Assert.AreEqual(0, raised);
        }

        [Test]
        public void AValidSchool_AfterAGarden_IsAdded_With3Instructors_TreesClearedThenSkiSchoolBuilt()
        {
            var session = Session(0.05f);
            Assert.IsTrue(new BuildSkiGardenCommand(GardenSpot, 0f).Execute(session).Built);
            var events = new List<string>();
            session.TreesCleared += t => events.Add("trees " + string.Join(",", t));
            session.SkiSchoolBuilt += _ => events.Add("school");

            var result = new BuildSkiSchoolCommand(SchoolSpot, 30f).Execute(session);

            Assert.IsTrue(result.Built, result.Placement.Issue.ToString());
            var school = session.SkiSchools.All.Single();
            Assert.AreSame(result.School, school);
            Assert.AreEqual(SchoolSpot, school.Centre);
            Assert.AreEqual(30f, school.YawDegrees);
            Assert.AreEqual(3, school.Instructors);
            Assert.AreEqual(result.Placement.FloorAltitude, school.FloorAltitude);
            CollectionAssert.AreEqual(new[] { "trees 7", "school" }, events);
        }

        [Test]
        public void ASchoolOnTheGarden_IsSpaceTaken_AndChangesNothing()
        {
            var session = Session(0.05f);
            Assert.IsTrue(new BuildSkiGardenCommand(GardenSpot, 0f).Execute(session).Built);
            var result = new BuildSkiSchoolCommand(GardenSpot + new float2(0f, 15f), 0f).Execute(session);
            Assert.IsFalse(result.Built);
            Assert.AreEqual(SkiPlacementIssue.SpaceTaken, result.Placement.Issue);
            Assert.AreEqual(0, session.SkiSchools.Count);
        }
    }
}
