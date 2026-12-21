using System;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Generation;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Terrain
{
    /// <summary>Each landform audit check on hand-made grids, once passing and once failing.</summary>
    public sealed class MapAuditLandformTests
    {
        private const float Spacing = 16f;

        private static BaseMapSettings StraightEdgeSettings() => new BaseMapSettings { Spacing = Spacing, ValleyEdgeWobble = 0f };

        /// <summary>A map whose height above the valley depends on metres above the valley edge (and optionally X).</summary>
        private static AuditSamples Build(Func<float, float, float> aboveValley, float size = MapAltitude.MapSize, BaseMapSettings settings = null)
        {
            settings ??= StraightEdgeSettings();
            var regions = new MapRegions(settings);
            var n = (int)(size / Spacing) + 1;
            var field = new HeightField(n, n, Spacing);
            for (var z = 0; z < n; z++)
            {
                for (var x = 0; x < n; x++)
                {
                    var px = x * Spacing;
                    var pz = z * Spacing;
                    field[x, z] = Mogul.Simulation.Terrain.MapProfile.Base.ValleyFloor + aboveValley(px, regions.DistanceAboveValleyEdge(px, pz));
                }
            }

            return new AuditSamples(field, regions);
        }

        /// <summary>Flat valley, 5° apron for 320 m, then mountain segments of (length, degrees) in order.</summary>
        private static Func<float, float, float> Profile(params (float length, float degrees)[] segments) => (_, d) =>
        {
            if (d <= 0f)
            {
                return 0f;
            }

            var apron = math.min(d, 320f);
            var h = apron * math.tan(math.radians(5f));
            var rest = d - 320f;
            foreach (var (length, degrees) in segments)
            {
                if (rest <= 0f)
                {
                    break;
                }

                var run = math.min(rest, length);
                h += run * math.tan(math.radians(degrees));
                rest -= run;
            }

            return h;
        };

        private static readonly Func<float, float, float> Gentle = Profile((5000f, 12f));

        [Test]
        public void MapSize()
        {
            Assert.IsTrue(MapAudit.CheckMapSize(Build(Gentle)).Passed);
            Assert.IsFalse(MapAudit.CheckMapSize(Build(Gentle, 2048f)).Passed);
        }

        [Test]
        public void ValleyReference()
        {
            Assert.IsTrue(MapAudit.CheckValleyReference(Build(Gentle)).Passed);
            Assert.IsFalse(MapAudit.CheckValleyReference(Build((x, d) => d <= 0f ? 30f : 30f + d * 0.1f)).Passed);
        }

        [Test]
        public void Summit()
        {
            // A cone on the mountain reaching exactly 2,800 m.
            Func<float, float, float> cone = (x, d) =>
                d <= 0f ? 0f : math.max(Gentle(x, d), 1600f - math.distance(new float2(x, d), new float2(2048f, 2800f)) * 0.9f);
            Assert.IsTrue(MapAudit.CheckSummit(Build(cone)).Passed);

            Func<float, float, float> low = (x, d) => cone(x, d) * 0.9f;
            Assert.IsFalse(MapAudit.CheckSummit(Build(low)).Passed, "summit 1,440 m above the valley is too low");

            Func<float, float, float> spikeInValley = (x, d) =>
                d <= 0f && math.distance(new float2(x, d), new float2(2048f, -200f)) < 20f ? 1600f : Gentle(x, d) * 0.5f;
            Assert.IsFalse(MapAudit.CheckSummit(Build(spikeInValley)).Passed, "the highest point must be on the mountain");
        }

        [Test]
        public void ValleyFlat()
        {
            Assert.IsTrue(MapAudit.CheckValleyFlat(Build(Gentle)).Passed);

            Func<float, float, float> bump = (x, d) =>
                d <= 0f ? math.max(0f, 12f - math.distance(new float2(x, d), new float2(2048f, -280f)) * 0.5f) : Gentle(x, d);
            Assert.IsFalse(MapAudit.CheckValleyFlat(Build(bump)).Passed, "a 25° mound in the valley");

            Assert.IsFalse(MapAudit.CheckValleyFlat(Build((x, d) => d <= 0f ? 20f : 20f + Gentle(x, d))).Passed, "valley off level");

            var shallow = StraightEdgeSettings();
            shallow.ValleyDepth = 250f;
            Assert.IsFalse(MapAudit.CheckValleyFlat(Build(Gentle, settings: shallow)).Passed, "valley smaller than 1.2 km²");
        }

        [Test]
        public void ValleyEmpty()
        {
            var samples = Build(Gentle);
            Assert.IsTrue(MapAudit.CheckValleyEmpty(samples, new[] { new float2(2000f, 2000f) }).Passed);
            Assert.IsFalse(MapAudit.CheckValleyEmpty(samples, new[] { new float2(2000f, 200f) }).Passed);
        }

        [Test]
        public void Apron()
        {
            Assert.IsTrue(MapAudit.CheckApron(Build(Gentle)).Passed);
            Assert.IsFalse(MapAudit.CheckApron(Build((x, d) => d <= 0f ? 0f : d * math.tan(math.radians(15f)))).Passed);

            // Gentle only in a 300 m wide strip: too narrow.
            Func<float, float, float> narrow = (x, d) =>
                d <= 0f ? 0f : d * math.tan(math.radians(math.abs(x - 2048f) < 150f ? 5f : 15f));
            Assert.IsFalse(MapAudit.CheckApron(Build(narrow)).Passed);
        }

        [Test]
        public void SteepnessMix()
        {
            var mixed = Profile((600f, 10f), (1100f, 22f), (700f, 38f), (150f, 60f), (5000f, 22f));
            var check = MapAudit.CheckSteepnessMix(Build(mixed));
            Assert.IsTrue(check.Passed, check.Detail);
            Assert.IsFalse(MapAudit.CheckSteepnessMix(Build(Profile((5000f, 22f)))).Passed);
        }

        [Test]
        public void SteeperUpHigh()
        {
            // 2,200 m is reached after 1,000 m − 28 m apron rise; gentle below, steep above.
            Assert.IsTrue(MapAudit.CheckSteeperUpHigh(Build(Profile((3000f, 18f), (5000f, 36f)))).Passed);
            Assert.IsFalse(MapAudit.CheckSteeperUpHigh(Build(Profile((1000f, 36f), (5000f, 10f)))).Passed);
        }

        [Test]
        public void CliffDrop()
        {
            var check = MapAudit.CheckCliffDrop(Build(Profile((1000f, 20f), (80f, 60f), (5000f, 20f))));
            Assert.IsTrue(check.Passed, check.Detail);
            Assert.IsFalse(MapAudit.CheckCliffDrop(Build(Profile((1000f, 20f), (32f, 60f), (5000f, 20f)))).Passed);
        }

        [Test]
        public void EasyCorridor()
        {
            var check = MapAudit.CheckEasyCorridor(Build(Profile((5000f, 20f))));
            Assert.IsTrue(check.Passed, check.Detail);
            Assert.IsFalse(MapAudit.CheckEasyCorridor(Build(Profile((5000f, 30f)))).Passed);
            Assert.IsFalse(MapAudit.CheckEasyCorridor(Build(Profile((800f, 20f), (200f, 35f), (5000f, 20f)))).Passed,
                "a steep band across the whole mountain blocks every route");
        }

        [Test]
        public void BuildableStartArea()
        {
            // Gentle ground with a 45° ridge (x 1900–2100 m, 300–500 m above the valley edge) in the start area.
            Func<float, float, float> ridge = (x, d) =>
            {
                var h = Gentle(x, d);
                if (x >= 1900f && x <= 2100f)
                {
                    h += math.max(0f, 100f - math.abs(d - 400f));
                }

                return h;
            };

            var gentle = MapAudit.CheckBuildableStartArea(Build(Gentle));
            Assert.IsTrue(gentle.Passed, gentle.Detail);
            Assert.AreEqual(0f, MapAudit.MeasureStartArea(Build(Gentle), MapAudit.StartArea).LargestPatch);

            var samples = Build(ridge);
            var measure = MapAudit.MeasureStartArea(samples, MapAudit.StartArea);
            Assert.Greater(measure.LargestPatch, 2500f, "the ridge is one large steep patch");
            Assert.Less(measure.LargestPatch, 80000f, "the patch stays near the ridge");
            Assert.Greater(measure.Share, 0.85f, "the rest of the start area is gentle");
            var check = MapAudit.CheckBuildableStartArea(samples);
            Assert.IsFalse(check.Passed, check.Detail);
            StringAssert.Contains("x 1", check.Detail, "the report says where the patch is");

            // A 33° face across the whole start area: no patch steeper than 35°, but too little buildable ground.
            Assert.IsFalse(MapAudit.CheckBuildableStartArea(Build(Profile((5000f, 33f)))).Passed);
        }

        [Test]
        public void ReportListsEveryCheck()
        {
            var report = MapAudit.RunLandform(Build(Gentle), Array.Empty<float2>());
            Assert.AreEqual(11, report.Checks.Count);
            StringAssert.Contains(MapAudit.EasyCorridor, report.ToString());
        }
    }
}
