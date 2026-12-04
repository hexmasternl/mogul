using System.IO;
using System.Linq;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.Simulation.Slopes;
using Mogul.Tests.Saving;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Slopes
{
    /// <summary>Slopes and zones in saves (game-play-slope-creator task 4.1).</summary>
    public sealed class SlopeSaveTests
    {
        /// <summary>
        /// Two slopes in the save test world (T-bar from (1800, 300) to (1800, 600)): both start in one zone around the
        /// T-bar's top exit; the first ends in a zone around its base entrance, the second elsewhere.
        /// </summary>
        public static void AddTwoSlopes(GameSession session)
        {
            var first = session.BuildSlope(new SlopeRequest(new float2(1840f, 640f), 120f, new float2(1840f, 270f), 100f));
            Assert.That(first.Built, Is.True, string.Join(", ", first.Estimate.Plan.Issues.Select(i => i.Text)) + " " + first.Paid.Kind);
            var top = session.SlopeNetwork.FindZone(first.Slope.StartZoneId);
            var second = session.BuildSlope(new SlopeRequest(top.Centre, top.Diameter, new float2(1950f, 300f), 60f,
                new[] { new float2(1900f, 450f) }, 40f, top.Id));
            Assert.That(second.Built, Is.True, string.Join(", ", second.Estimate.Plan.Issues.Select(i => i.Text)));
        }

        [Test]
        public void TwoSlopesSharingAZoneSurviveSaveAndLoad()
        {
            var session = SaveTestWorld.Rich(out var baseField, out var cover);
            AddTwoSlopes(session);
            var liftId = session.Lifts.TowLifts[0].Id;
            var top = session.SlopeNetwork.FindZone(session.SlopeNetwork.Slopes[0].StartZoneId);
            Assert.That(top.ExitLifts, Is.EqualTo(new[] { liftId }), "The start zone holds the T-bar's exit.");

            var snapshot = SaveFormat.FromJson(SaveFormat.ToJson(session.Capture()));
            var restored = GameSession.Restore(snapshot, baseField, cover);
            var network = restored.SlopeNetwork;

            Assert.That(network.Zones.Count, Is.EqualTo(3));
            Assert.That(network.Slopes.Count, Is.EqualTo(2));
            var a = network.Slopes[0];
            var b = network.Slopes[1];
            Assert.That(a.StartZoneId, Is.EqualTo(b.StartZoneId), "Both slopes still share their start zone.");
            Assert.That(b.Width, Is.EqualTo(40f));
            Assert.That(b.ControlPoints.Count, Is.EqualTo(3));
            Assert.That(network.SlopesFromLift(liftId).Count, Is.EqualTo(2));
            Assert.That(network.SlopesToLift(liftId).Select(s => s.Id), Is.EqualTo(new[] { a.Id }));
            Assert.That(a.Colour, Is.EqualTo(session.SlopeNetwork.Slopes[0].Colour));
            Assert.That(a.Length, Is.EqualTo(session.SlopeNetwork.Slopes[0].Length).Within(0.01f));

            var more = restored.BuildSlope(new SlopeRequest(new float2(1500f, 1100f), 60f, new float2(1500f, 800f), 60f));
            Assert.That(more.Built, Is.True, string.Join(", ", more.Estimate.Plan.Issues.Select(i => i.Text)) + " " + more.Paid.Kind);
            Assert.That(more.Slope.Id, Is.EqualTo(3), "Ids continue after loading.");
        }

        [Test]
        public void AVersion8SaveLoadsWithNoSlopes()
        {
            var (header, snapshot) = SaveFormat.Decode(File.ReadAllBytes(Path.Combine(SaveMigrationTests.FixturesFolder, "v8.mgl")));
            Assert.That(header.FormatVersion, Is.EqualTo(8));
            var session = GameSession.Restore(snapshot, SaveTestWorld.BaseField(), SaveTestWorld.Cover());
            Assert.That(session.SlopeNetwork.Slopes, Is.Empty);
            Assert.That(session.SlopeNetwork.Zones, Is.Empty);
        }

        [Test]
        public void TheVersion9FixtureHasItsSlopes()
        {
            var (header, snapshot) = SaveFormat.Decode(File.ReadAllBytes(Path.Combine(SaveMigrationTests.FixturesFolder, "v9.mgl")));
            Assert.That(header.FormatVersion, Is.EqualTo(9));
            var session = GameSession.Restore(snapshot, SaveTestWorld.BaseField(), SaveTestWorld.Cover());
            Assert.That(session.SlopeNetwork.Slopes.Count, Is.EqualTo(2));
            Assert.That(session.SlopeNetwork.SlopesFromLift(session.Lifts.TowLifts[0].Id).Count, Is.EqualTo(2));
        }
    }
}
