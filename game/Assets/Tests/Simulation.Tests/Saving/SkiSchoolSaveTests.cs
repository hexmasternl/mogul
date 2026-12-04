using System.IO;
using System.Linq;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Services.SkiSchool;
using Mogul.Simulation.Session;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Mogul.Tests.Saving
{
    /// <summary>Built ski facilities are saved (ski-school-build-tool spec; assets-ski-school task 2.3).</summary>
    public sealed class SkiSchoolSaveTests
    {
        [Test]
        public void SaveAndContinue_KeepsPositionsRotationsAndInstructors_AndAnIdenticalSecondSave()
        {
            var session = SaveTestWorld.RichWithSkiSchool(out var baseField, out var cover);
            Assert.AreEqual(5, session.SkiSchools.All[0].Instructors);
            var first = session.Capture();
            SaveTestWorld.AddPresentation(first);
            var file = SaveFormat.Encode(SaveTestWorld.Header(session), first, SaveFormat.Deflate);

            var (header, decoded) = SaveFormat.Decode(file);
            var restored = GameSession.Restore(decoded, baseField, cover);

            Assert.AreEqual(1, restored.SkiGardens.Count);
            Assert.AreEqual(session.SkiGardens.All[0].Id, restored.SkiGardens.All[0].Id);
            Assert.AreEqual(session.SkiGardens.All[0].Centre, restored.SkiGardens.All[0].Centre);
            Assert.AreEqual(session.SkiGardens.All[0].YawDegrees, restored.SkiGardens.All[0].YawDegrees);
            Assert.AreEqual(1, restored.SkiSchools.Count);
            var a = session.SkiSchools.All[0];
            var b = restored.SkiSchools.All[0];
            Assert.AreEqual(a.Id, b.Id);
            Assert.AreEqual(a.Centre, b.Centre);
            Assert.AreEqual(a.YawDegrees, b.YawDegrees);
            Assert.AreEqual(a.FloorAltitude, b.FloorAltitude);
            Assert.AreEqual(5, b.Instructors);
            Assert.AreEqual(session.BuildingFootprints().Count, restored.BuildingFootprints().Count, "the overlap set is back");

            var second = restored.Capture();
            SaveTestWorld.CopyPresentation(decoded, second);
            CollectionAssert.AreEqual(file, SaveFormat.Encode(header, second, header.Codec), "saving the continued game gives the same file");
        }

        [Test]
        public void Restore_RaisesSkiGardenBuiltAndSkiSchoolBuilt()
        {
            var session = SaveTestWorld.RichWithSkiSchool(out var baseField, out var cover);
            var fresh = GameSession.FromMap(baseField.Clone(), cover);
            var gardens = 0;
            BuiltSkiSchool school = null;
            fresh.SkiGardenBuilt += _ => gardens++;
            fresh.SkiSchoolBuilt += s => school = s;
            fresh.RestoreFrom(SaveFormat.FromJson(SaveFormat.ToJson(session.Capture())));
            Assert.AreEqual(1, gardens);
            Assert.IsNotNull(school);
            Assert.AreEqual(5, school.Instructors, "the count is restored before the event");
        }

        [Test]
        public void IdsContinue_AfterAContinue()
        {
            var session = SaveTestWorld.RichWithSkiSchool(out var baseField, out var cover);
            var restored = GameSession.Restore(SaveFormat.FromJson(SaveFormat.ToJson(session.Capture())), baseField, cover);
            var more = new BuildSkiGardenCommand(SaveTestWorld.SkiGardenSpot + new Unity.Mathematics.float2(60f, 0f), 0f).Execute(restored);
            Assert.IsTrue(more.Built, more.Placement.Issue.ToString());
            Assert.Greater(more.Garden.Id, restored.SkiGardens.All[0].Id);
        }

        [TestCase("v1.mgl", 1)]
        [TestCase("v2.mgl", 2)]
        public void AnOlderSave_LoadsWithNoGardensOrSchools(string fixture, int version)
        {
            var (header, snapshot) = SaveFormat.Decode(File.ReadAllBytes(Path.Combine(SaveMigrationTests.FixturesFolder, fixture)));
            Assert.AreEqual(version, header.FormatVersion);
            Assert.IsNotNull(snapshot.SkiGardens);
            Assert.IsNotNull(snapshot.SkiSchools);
            var session = GameSession.Restore(snapshot, SaveTestWorld.BaseField(), SaveTestWorld.Cover());
            Assert.AreEqual(0, session.SkiGardens.Count);
            Assert.AreEqual(0, session.SkiSchools.Count);
            Assert.AreEqual(1, session.Apartments.Count, "the rest of the game still loads");
        }

        [Test]
        public void TheVersion2To3Step_AddsEmptyGardenAndSchoolLists()
        {
            var body = Migrations.Run(JObject.Parse("{\"Apartments\":[],\"ServiceBuildings\":[]}"), 2);
            Assert.AreEqual(JTokenType.Array, body["SkiGardens"]?.Type);
            Assert.AreEqual(JTokenType.Array, body["SkiSchools"]?.Type);
            Assert.AreEqual(0, ((JArray)body["SkiGardens"]).Count);
            Assert.AreEqual(0, ((JArray)body["SkiSchools"]).Count);
        }

        [Test]
        public void TheVersion3Fixture_HasTheGardenAndTheSchool()
        {
            var (header, snapshot) = SaveFormat.Decode(File.ReadAllBytes(Path.Combine(SaveMigrationTests.FixturesFolder, "v3.mgl")));
            Assert.AreEqual(3, header.FormatVersion);
            var session = GameSession.Restore(snapshot, SaveTestWorld.BaseField(), SaveTestWorld.Cover());
            Assert.AreEqual(1, session.SkiGardens.Count);
            Assert.AreEqual(new[] { 5 }, session.SkiSchools.All.Select(s => s.Instructors).ToArray());
            Assert.AreEqual(2, session.ServiceBuildings.Count);
        }
    }
}
