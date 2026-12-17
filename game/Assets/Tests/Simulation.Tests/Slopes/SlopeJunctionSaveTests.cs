using System.IO;
using System.Linq;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.Simulation.Slopes;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Tests.Saving;
using Mogul.Tests.Terrain;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Slopes
{
    /// <summary>Junction zones survive saving and loading (game-play-slope-merging task 3.3, format 43).</summary>
    public sealed class SlopeJunctionSaveTests
    {
        [Test]
        public void RoundTrip_MergedSlopesStillEndInTheirJunctionZones_WithTheSameColoursAndGroomingDates()
        {
            var baseField = FlattenCheckTests.Slope(15f);
            var cover = new MapCover();
            var session = GameSession.FromMap(baseField.Clone(), cover);
            session.InPlayArea = _ => true;
            var hostResult = session.BuildSlope(new SlopeRequest(new float2(600f, 1000f), 60f, new float2(600f, 400f), 60f));
            Assert.That(hostResult.Built, Is.True);
            var host = hostResult.Slope;
            var merged = new System.Collections.Generic.List<Slope>();
            foreach (var start in new[] { new float2(300f, 1000f), new float2(900f, 1000f) })
            {
                var option = SlopeMergeEditTests.Drawn(session, start, new float2(600f, 700f));
                Assert.That(option.Merge(), Is.True);
                Assert.That(option.Confirm(), Is.True);
                merged.Add(option.LastResult.Slope);
            }

            session.Grooming.Of(merged[0].Id).LastGroomedDay -= 2;

            var snapshot = SaveFormat.FromJson(SaveFormat.ToJson(session.Capture()));
            var restored = GameSession.Restore(snapshot, baseField, cover);
            var network = restored.SlopeNetwork;

            foreach (var before in merged)
            {
                var after = network.FindSlope(before.Id);
                Assert.That(after, Is.Not.Null);
                var zone = network.FindZone(after.EndZoneId);
                Assert.That(zone.IsJunction, Is.True, "still ends in its junction zone");
                Assert.That(zone.HostSlopeId, Is.EqualTo(host.Id), "on slope " + host.Id);
                Assert.That(zone.HostDistance, Is.EqualTo(session.SlopeNetwork.FindZone(before.EndZoneId).HostDistance).Within(1e-4f));
                Assert.That(after.Colour, Is.EqualTo(before.Colour));
                Assert.That(after.SteepnessColour, Is.EqualTo(before.SteepnessColour));
                Assert.That(restored.Grooming.Of(after.Id).LastGroomedDay, Is.EqualTo(session.Grooming.Of(before.Id).LastGroomedDay));
            }

            Assert.That(network.SlopesMergedInto(host.Id).Select(s => s.Id), Is.EqualTo(merged.Select(s => s.Id)));
            Assert.That(network.FindSlope(host.Id).Colour, Is.EqualTo(host.Colour));
        }

        [Test]
        public void ASaveWithoutTheFields_LoadsWithNoJunctionZones()
        {
            var file = Path.Combine(SaveMigrationTests.FixturesFolder, "v42.mgl");
            var (header, snapshot) = SaveFormat.Decode(File.ReadAllBytes(file));
            Assert.That(header.FormatVersion, Is.EqualTo(42));
            var session = GameSession.Restore(snapshot, SaveTestWorld.BaseField(), SaveTestWorld.Cover());

            Assert.That(session.SlopeNetwork.Zones, Is.Not.Empty);
            Assert.That(session.SlopeNetwork.Zones.Any(z => z.IsJunction), Is.False);
            foreach (var slope in session.SlopeNetwork.Slopes)
            {
                Assert.That(slope.Colour, Is.EqualTo(slope.SteepnessColour));
            }
        }
    }
}
