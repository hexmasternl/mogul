using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace Mogul.Tests.Lifts
{
    /// <summary>
    /// Tow lifts task 7.2: 200 random base/top pairs on the committed map, within each type's length range, on
    /// mountain slopes of at most 25°, going uphill; how many does the solver reject as "too uneven" (cable
    /// clearance)? Writes Builds/TestResults/tow_rejection.txt. The assertion is the agreed limit (20%).
    /// </summary>
    public sealed class TowLineRejectionMeasurement
    {
        public const int Pairs = 200;
        public const float MaxSlopeDeg = 25f;
        public const float AgreedLimit = 0.20f;

        [Test]
        public void TooUnevenShare_OnTheBaseMap()
        {
            var map = MapTowTerrainTests.Map;
            var session = GameSession.FromMap(map.LoadHeightField(), map.BuildCover());
            var terrain = session.TowTerrain;
            var random = new Unity.Mathematics.Random(7202u);
            var counts = new Dictionary<TowLineIssueKind, int>();
            var tooUneven = 0;
            var rejected = 0;
            var tried = 0;
            var perType = TowLiftCatalogue.All.ToDictionary(t => t.Id, _ => (Lines: 0, Uneven: 0));
            for (var n = 0; n < Pairs;)
            {
                tried++;
                Assert.Less(tried, 200000, "not enough mountain slopes to sample");
                var type = TowLiftCatalogue.All[n % 2];
                var size = terrain.Size;
                var a = random.NextFloat2(new float2(60f), size - 60f);
                var length = random.NextFloat(type.MinLength, type.MaxLength);
                var angle = random.NextFloat(0f, 2f * math.PI);
                var b = a + new float2(math.sin(angle), math.cos(angle)) * length;
                if (math.any(b < 60f) || math.any(b > size - 60f))
                {
                    continue;
                }

                if (terrain.AltitudeAt(b.x, b.y) < terrain.AltitudeAt(a.x, a.y))
                {
                    (a, b) = (b, a); // lifts go uphill
                }

                // "On mountain slopes <= 25°": both ends and the ground along the line no steeper than 25°.
                var steep = false;
                for (var t = 0f; t <= 1.0001f && !steep; t += 0.05f)
                {
                    var p = math.lerp(a, b, t);
                    steep = terrain.SteepnessAt(p.x, p.y, 12f) > MaxSlopeDeg;
                }

                if (steep || terrain.AltitudeAt(b.x, b.y) - terrain.AltitudeAt(a.x, a.y) < 5f)
                {
                    continue;
                }

                n++;
                var plan = session.PlanTowLine(type, a, b);
                var uneven = plan.Issues.Any(i => i.Kind == TowLineIssueKind.CableClearance);
                tooUneven += uneven ? 1 : 0;
                rejected += plan.IsValid ? 0 : 1;
                var entry = perType[type.Id];
                perType[type.Id] = (entry.Lines + 1, entry.Uneven + (uneven ? 1 : 0));
                foreach (var kind in plan.Issues.Select(i => i.Kind).Distinct())
                {
                    counts[kind] = counts.TryGetValue(kind, out var c) ? c + 1 : 1;
                }
            }

            var share = (float)tooUneven / Pairs;
            var report = new StringBuilder();
            report.AppendLine($"Tow line rejection on the base map: {Pairs} random uphill pairs on slopes <= {MaxSlopeDeg}° (seed 7202, {tried} draws)");
            report.AppendLine($"  rejected as too uneven (CableClearance): {tooUneven} = {share:P1}");
            foreach (var (id, (lines, uneven)) in perType.Select(kv => (kv.Key, kv.Value)))
            {
                report.AppendLine($"    {TowLiftCatalogue.Get(id).DisplayName}: {uneven} of {lines} = {(float)uneven / lines:P1}");
            }

            report.AppendLine($"  rejected for any reason: {rejected} = {(float)rejected / Pairs:P1}");
            foreach (var kv in counts.OrderByDescending(kv => kv.Value))
            {
                report.AppendLine($"    {kv.Key}: {kv.Value}");
            }

            var dir = Path.Combine(Application.dataPath, "..", "..", "Builds", "TestResults");
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "tow_rejection.txt"), report.ToString());
            Debug.Log("[TowRejection] " + report);
            Assert.LessOrEqual(share, AgreedLimit, report.ToString());
        }
    }
}
