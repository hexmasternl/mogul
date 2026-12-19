using System.IO;
using System.Text;
using Mogul.Simulation.Terrain.Generation;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Terrain
{
    /// <summary>Diagnostics for the 2 m map (slow: about 2 minutes). Run explicitly while tuning.</summary>
    public sealed class FullResolutionDiagnostics
    {
        [Test]
        [Explicit("Generates the full 2 m map and writes Builds/TestResults/fullres-diagnostics.txt")]
        public void Diagnose()
        {
            var settings = GeneratorFixture.CoarseSettings();
            settings.Spacing = 2f;
            var map = BaseMapGenerator.Generate(settings);
            var field = map.Heights;
            var sb = new StringBuilder();
            sb.AppendLine(MapAudit.Run(map).ToString());

            sb.AppendLine("Corridor: points where the centre or an edge (±15 m) is steeper than 25°");
            for (var i = 1; i < map.Corridor.Count - 1; i++)
            {
                var p = map.Corridor[i];
                var along = math.normalize(map.Corridor[i + 1] - map.Corridor[i - 1]);
                var across = new float2(-along.y, along.x) * 15f;
                var c = field.SteepnessAt(p.x, p.y);
                var l = field.SteepnessAt(p.x + across.x, p.y + across.y);
                var r = field.SteepnessAt(p.x - across.x, p.y - across.y);
                if (math.max(c, math.max(l, r)) > 25f)
                {
                    sb.AppendLine($"  #{i} ({p.x:0},{p.y:0}) alt {field.AltitudeAt(p.x, p.y):0} centre {c:0.0}° left {l:0.0}° right {r:0.0}° road {map.RoadFootprint[Index(field, p)]:0.00}");
                }
            }

            var road = map.Cover.Road;
            var points = TrackCarver.Resample(road.Points, 10f);
            sb.AppendLine("Road: cross-fall over 3°");
            for (var i = 1; i < points.Count - 1; i++)
            {
                var along = math.normalize(points[i + 1] - points[i - 1]);
                var across = new float2(-along.y, along.x) * (road.Width * 0.5f);
                var a = field.AltitudeAt(points[i].x + across.x, points[i].y + across.y);
                var b = field.AltitudeAt(points[i].x - across.x, points[i].y - across.y);
                var deg = math.degrees(math.atan(math.abs(a - b) / road.Width));
                if (deg > 3f)
                {
                    var p = points[i];
                    var shack = float.MaxValue;
                    foreach (var s in map.Shacks)
                    {
                        shack = math.min(shack, math.distance(s.Position, p));
                    }

                    sb.AppendLine($"  #{i}/{points.Count} ({p.x:0},{p.y:0}) {deg:0.0}° alt L {a:0.0} C {field.AltitudeAt(p.x, p.y):0.0} R {b:0.0} roadFp L {map.RoadFootprint[Index(field, p + across)]:0.00} C {map.RoadFootprint[Index(field, p)]:0.00} R {map.RoadFootprint[Index(field, p - across)]:0.00} cliff {map.CliffMask[Index(field, p)]:0.00} nearest shack {shack:0} m");
                }
            }

            sb.AppendLine(string.Join("\n", map.Notes));
            sb.AppendLine(string.Join("\n", map.Warnings));
            var path = Path.Combine(ProjectPaths.Repository, "Builds", "TestResults", "fullres-diagnostics.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(path)); // a test-shard mirror has no Builds folder
            File.WriteAllText(path, sb.ToString());
        }

        private static int Index(Mogul.Simulation.Terrain.HeightField field, float2 p) =>
            math.clamp((int)math.round(p.y / field.Spacing), 0, field.SizeZ - 1) * field.SizeX +
            math.clamp((int)math.round(p.x / field.Spacing), 0, field.SizeX - 1);
    }
}
