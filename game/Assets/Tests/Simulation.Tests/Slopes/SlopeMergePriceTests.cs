using System.Linq;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Session;
using Mogul.Simulation.Slopes;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Tests.Terrain;
using Mogul.Tools.Terrain;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Slopes
{
    /// <summary>The price and warnings of a merged slope (game-play-slope-merging task 2.3).</summary>
    public sealed class SlopeMergePriceTests
    {
        [Test]
        public void OverlapNotCharged_NoTreesOrSmoothingInsideTheHostsOutline()
        {
            // A bumpy 15° hill with trees every 20 m on the host's line and on the new slope's way down to it.
            var field = TerrainFlattenTests.Field((x, z) => 1400f + (z - 200f) * math.tan(math.radians(15f)) + 0.8f * math.sin(x / 6f) * math.sin(z / 7f), 601, 2f);
            var cover = new MapCover();
            for (var z = 420f; z <= 980f; z += 20f)
            {
                cover.Trees.Add(new TreePlacement { Position = new float2(600f, z), Scale = 1f });
            }

            for (var t = 0.05f; t < 1f; t += 0.05f)
            {
                cover.Trees.Add(new TreePlacement { Position = math.lerp(new float2(300f, 1000f), new float2(600f, 700f), t), Scale = 1f });
            }

            var session = GameSession.FromMap(field, cover);
            session.InPlayArea = _ => true;
            // The host is added straight to the network, so the trees on its strip still stand.
            var network = session.SlopeNetwork;
            var top = network.AddZone(new float2(600f, 1000f), 60f);
            var bottom = network.AddZone(new float2(600f, 400f), 60f);
            var host = new Slope(network.NextSlopeId, top.Id, bottom.Id, new[] { top.Centre, bottom.Centre }, 30f, field);
            network.AddSlope(host);

            var unmerged = session.EstimateSlope(SlopeMergeTests.IntoHost(host));
            Assert.That(unmerged.Merge, Is.Not.Null);
            var merged = session.EstimateSlope(SlopeMerging.Cut(unmerged.Plan.Request, unmerged.Plan, unmerged.Merge));

            Assert.That(merged.Quote.TotalTaler, Is.LessThan(unmerged.Quote.TotalTaler));
            Assert.That(unmerged.Trees.Any(t => host.Outline.Contains(cover.Trees[t].Position)), Is.True, "Unmerged, the overlap is charged.");
            Assert.That(merged.Trees.Any(t => host.Outline.Contains(cover.Trees[t].Position)), Is.False, "Merged, no tree inside the host's strip.");
            Assert.That(merged.Trees.Length, Is.GreaterThan(0), "Trees on the merged slope's own way are still cleared.");

            var smoothing = merged.Smoothing;
            var region = smoothing.Region;
            for (var z = region.YMin; z < region.YMin + region.Height; z++)
            {
                for (var x = region.XMin; x < region.XMin + region.Width; x++)
                {
                    var p = new float2(x * field.Spacing, z * field.Spacing);
                    if (host.Outline.Contains(p))
                    {
                        Assert.That(smoothing.DeltaAt(x, z), Is.EqualTo(0f), $"No smoothing inside the host's strip at {p}.");
                    }
                }
            }
        }

        [Test]
        public void ShortenedPreview_PriceAndLengthDrop_NoDeadEndWarning()
        {
            // A T-bar whose queue lies in the host's end zone at (880, 300).
            var session = GameSession.FromMap(FlattenCheckTests.Slope(15f), new MapCover());
            session.InPlayArea = _ => true;
            var lift = new BuildTowLiftCommand(TowLiftCatalogue.TBarId, new float2(900f, 300f), new float2(900f, 700f)).Execute(session);
            Assert.That(lift.Built, Is.True, string.Join(", ", lift.Plan.Issues));
            var built = session.BuildSlope(new SlopeRequest(new float2(600f, 1000f), 60f, new float2(880f, 300f), 60f));
            Assert.That(built.Built, Is.True, string.Join(", ", built.Estimate.Plan.Issues.Select(i => i.Text)));
            var host = built.Slope;
            Assert.That(session.SlopeNetwork.FindZone(host.EndZoneId).EntranceLifts, Is.Not.Empty);

            var option = new DrawSlopeOption(() => session, null, null, null, null);
            option.Tap(new float2(300f, 1000f), 4f);
            option.Tap(new float2(880f, 300f), 4f);
            var middle = option.Plan.Profile.PointAt(option.Plan.Length * 0.5f);
            Assert.That(option.TryGrab(middle, 6f), Is.True);
            option.Drag(new float2(720f, 700f));
            option.Release(new float2(720f, 700f));
            var before = option.Estimate;
            Assert.That(before.Plan.Has(SlopeWarningKind.DeadEnd), Is.False);
            Assert.That(option.MergeCandidate, Is.Not.Null);

            Assert.That(option.Merge(), Is.True);

            Assert.That(option.JoinsSlopeId, Is.EqualTo(host.Id));
            Assert.That(option.Estimate.Plan.Length, Is.LessThan(before.Plan.Length));
            Assert.That(option.Estimate.Quote.TotalTaler, Is.LessThan(before.Quote.TotalTaler));
            Assert.That(option.Estimate.Plan.Has(SlopeWarningKind.DeadEnd), Is.False, "The way on reaches the T-bar.");
            Assert.That(session.WayOnReachesLift(option.Request()), Is.True);
        }
    }
}
