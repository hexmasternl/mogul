using System.Linq;
using Mogul.Simulation.Session;
using Mogul.Simulation.Slopes;
using Mogul.Tests.Terrain;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Slopes
{
    /// <summary>The slope network and its queries (game-play-slope-creator task 2.1).</summary>
    public sealed class SlopeNetworkTests
    {
        [Test]
        public void TwoSlopesShareOneStartZone()
        {
            var field = FlattenCheckTests.Slope(15f);
            var session = GameSession.FromMap(field, new Mogul.Simulation.Terrain.Generation.MapCover());
            var network = session.SlopeNetwork;
            var top = network.AddZone(new float2(600f, 1000f), 60f);
            var left = network.AddZone(new float2(400f, 500f), 60f);
            var right = network.AddZone(new float2(800f, 500f), 60f);
            network.AddSlope(new Slope(network.NextSlopeId, top.Id, left.Id, new[] { top.Centre, left.Centre }, 30f, field));
            network.AddSlope(new Slope(network.NextSlopeId, top.Id, right.Id, new[] { top.Centre, right.Centre }, 30f, field));

            Assert.That(network.Zones.Count, Is.EqualTo(3));
            Assert.That(network.SlopesFrom(top.Id).Select(s => s.EndZoneId), Is.EquivalentTo(new[] { left.Id, right.Id }));
            Assert.That(network.SlopesInto(left.Id).Count, Is.EqualTo(1));
            Assert.That(network.ZoneAt(new float2(610f, 990f)), Is.SameAs(top));
            Assert.That(network.ZoneAt(new float2(600f, 800f)), Is.Null);
            Assert.That(network.Slopes.Select(s => s.Id).Distinct().Count(), Is.EqualTo(2), "Slope ids are unique.");
        }

        [Test]
        public void SlopesFromALiftTopAndIntoItsQueue()
        {
            var field = FlattenCheckTests.Slope(15f);
            var network = new SlopeNetwork();
            var top = network.AddZone(new float2(600f, 1000f), 60f);
            var bottom = network.AddZone(new float2(600f, 400f), 60f);
            network.AddSlope(new Slope(1, top.Id, bottom.Id, new[] { top.Centre, bottom.Centre }, 30f, field));
            network.AddSlope(new Slope(2, top.Id, bottom.Id, new[] { top.Centre, new float2(500f, 700f), bottom.Centre }, 30f, field));
            network.Connect(new[] { new LiftEnds(7, "T-bar 1", new float2(610f, 1010f), new float2(590f, 390f)) });

            Assert.That(network.SlopesFromLift(7).Select(s => s.Id), Is.EquivalentTo(new[] { 1, 2 }));
            Assert.That(network.SlopesToLift(7).Count, Is.EqualTo(2));
            Assert.That(network.LiftsEnterableAt(bottom.Id), Is.EqualTo(new[] { 7 }));
            Assert.That(network.LiftsEnterableAt(top.Id), Is.Empty);
            Assert.That(network.SlopesFromLift(8), Is.Empty);
        }

        [Test]
        public void SectionsOfABuiltSlopeComeFromItsZones()
        {
            var field = FlattenCheckTests.Slope(15f);
            var network = new SlopeNetwork();
            var top = network.AddZone(new float2(600f, 1000f), 60f);
            var bottom = network.AddZone(new float2(600f, 400f), 80f);
            var slope = new Slope(1, top.Id, bottom.Id, new[] { top.Centre, bottom.Centre }, 30f, field);
            network.AddSlope(slope);

            var sections = network.SectionsOf(slope);

            Assert.That(sections.OfficialStart, Is.EqualTo(30f).Within(0.5f));
            Assert.That(sections.OfficialEnd, Is.EqualTo(slope.Length - 40f).Within(0.5f));
            Assert.That(sections.EndLength, Is.EqualTo(50f).Within(0.01f));
        }

        [Test]
        public void SectionsAreTheSameAfterSaveAndLoad()
        {
            var session = Mogul.Tests.Saving.SaveTestWorld.Rich(out var baseField, out var cover);
            SlopeSaveTests.AddTwoSlopes(session);
            var snapshot = Mogul.Simulation.Saving.SaveFormat.FromJson(Mogul.Simulation.Saving.SaveFormat.ToJson(session.Capture()));
            var restored = GameSession.Restore(snapshot, baseField, cover);

            for (var i = 0; i < session.SlopeNetwork.Slopes.Count; i++)
            {
                var before = session.SlopeNetwork.SectionsOf(session.SlopeNetwork.Slopes[i]);
                var after = restored.SlopeNetwork.SectionsOf(restored.SlopeNetwork.Slopes[i]);
                Assert.That(after.OfficialStart, Is.EqualTo(before.OfficialStart).Within(0.01f));
                Assert.That(after.OfficialEnd, Is.EqualTo(before.OfficialEnd).Within(0.01f));
                Assert.That(after.EndLength, Is.EqualTo(before.EndLength).Within(0.01f));
            }
        }
    }
}
