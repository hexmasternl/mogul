using System.IO;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Generation;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace Mogul.Tests.Terrain
{
    /// <summary>Spec base-terrain, "Generated once and committed": same seed and settings, same map.</summary>
    public sealed class GeneratorDeterminismTests
    {
        [Test]
        public void SameSeedGivesTheSameHeights()
        {
            var first = GeneratorFixture.Coarse;
            var second = BaseMapGenerator.Generate(GeneratorFixture.CoarseSettings());
            Assert.AreEqual(first.Heights.Heights.Length, second.Heights.Heights.Length);
            for (var i = 0; i < first.Heights.Heights.Length; i++)
            {
                Assert.AreEqual(first.Heights.Heights[i], second.Heights.Heights[i], 0.01f, $"sample {i}");
            }

            CollectionAssert.AreEqual(first.Corridor, second.Corridor);
        }

        [Test]
        public void AnotherSeedGivesDifferentHeights()
        {
            var first = GeneratorFixture.Coarse;
            var other = BaseMapGenerator.Generate(GeneratorFixture.CoarseSettings(seed: 7));
            var differing = 0;
            for (var i = 0; i < first.Heights.Heights.Length; i++)
            {
                if (math.abs(first.Heights.Heights[i] - other.Heights.Heights[i]) > 1f)
                {
                    differing++;
                }
            }

            Assert.Greater(differing, first.Heights.Heights.Length / 10, "a different seed changes a large part of the mountain");
        }

        [Test]
        public void GridCoversTheWholeMap()
        {
            var field = GeneratorFixture.Coarse.Heights;
            Assert.AreEqual(MapAltitude.MapSize, field.WidthMetres);
            Assert.AreEqual(MapAltitude.MapSize, field.DepthMetres);
            Assert.AreEqual(BaseMapSettings.GeneratorVersion, field.GeneratorVersion);
        }

        /// <summary>Writes a shaded relief of the 8 m map for eyeballing while tuning. Run explicitly.</summary>
        [Test]
        [Explicit("Writes Builds/TestResults/terrain-preview.png")]
        public void WritePreview()
        {
            var map = GeneratorFixture.Coarse;
            var path = Path.Combine(ProjectPaths.Repository, "Builds", "TestResults", "terrain-preview.png");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, TerrainPreview.Render(map, map.Heights.SizeX - 1).EncodeToPNG());
            var report = MapAudit.Run(map).ToString();
            File.WriteAllText(Path.ChangeExtension(path, ".txt"), report + string.Join("\n", map.Warnings) + "\n" + string.Join("\n", map.Notes));
            TestContext.WriteLine(report);
        }
    }

    /// <summary>Shaded relief: altitude tint, rock where steep, regions and the corridor outlined.</summary>
    internal static class TerrainPreview
    {
        public static Texture2D Render(GeneratedMap map, int pixels)
        {
            var field = map.Heights;
            var texture = new Texture2D(pixels, pixels, TextureFormat.RGB24, false);
            var scale = field.WidthMetres / pixels;
            var light = math.normalize(new float3(-1f, 1.4f, -0.6f));
            for (var py = 0; py < pixels; py++)
            {
                for (var px = 0; px < pixels; px++)
                {
                    var x = (px + 0.5f) * scale;
                    var z = (py + 0.5f) * scale;
                    var h = field.AltitudeAt(x, z);
                    var gx = (field.AltitudeAt(x + 4f, z) - field.AltitudeAt(x - 4f, z)) / 8f;
                    var gz = (field.AltitudeAt(x, z + 4f) - field.AltitudeAt(x, z - 4f)) / 8f;
                    var n = math.normalize(new float3(-gx, 1f, -gz));
                    var shade = 0.35f + 0.65f * math.saturate(math.dot(n, light));
                    var steep = field.SteepnessAt(x, z);
                    float3 c;
                    if (steep > 45f)
                    {
                        c = new float3(0.45f, 0.35f, 0.3f);
                    }
                    else if (steep > 30f)
                    {
                        c = new float3(0.7f, 0.68f, 0.7f);
                    }
                    else if (h < Mogul.Simulation.Terrain.MapProfile.Base.Treeline)
                    {
                        c = new float3(0.55f, 0.75f, 0.55f);
                    }
                    else
                    {
                        c = new float3(0.95f, 0.97f, 1f);
                    }

                    var region = map.Regions.Classify(x, z);
                    if (region == MapRegion.Valley)
                    {
                        c = new float3(0.95f, 0.9f, 0.7f);
                    }
                    else if (region == MapRegion.Apron)
                    {
                        c = new float3(0.85f, 0.95f, 0.75f);
                    }

                    // contour every 100 m
                    if (math.frac(h / 100f) < 0.04f)
                    {
                        c *= 0.7f;
                    }

                    c *= shade;
                    texture.SetPixel(px, py, new Color(c.x, c.y, c.z));
                }
            }

            var treeColours = new[] { new Color(0.1f, 0.35f, 0.15f), new Color(0.2f, 0.45f, 0.1f), new Color(0.55f, 0.45f, 0.15f) };
            foreach (var tree in map.Trees)
            {
                texture.SetPixel((int)(tree.Position.x / scale), (int)(tree.Position.y / scale), treeColours[(int)tree.Species]);
            }

            foreach (var rock in map.Rocks)
            {
                texture.SetPixel((int)(rock.Position.x / scale), (int)(rock.Position.y / scale), rock.Kind == RockKind.Boulder ? new Color(0.25f, 0.25f, 0.28f) : Color.black);
            }

            foreach (var p in map.Corridor)
            {
                texture.SetPixel((int)(p.x / scale), (int)(p.y / scale), Color.blue);
            }

            foreach (var track in map.Tracks)
            {
                var colour = track.Kind == TrackKind.Road ? Color.red : new Color(1f, 0.55f, 0f);
                foreach (var p in track.Points)
                {
                    texture.SetPixel((int)(p.x / scale), (int)(p.y / scale), colour);
                }
            }

            void Mark(float2 p, Color colour)
            {
                for (var dy = -2; dy <= 2; dy++)
                {
                    for (var dx = -2; dx <= 2; dx++)
                    {
                        texture.SetPixel((int)(p.x / scale) + dx, (int)(p.y / scale) + dy, colour);
                    }
                }
            }

            foreach (var shack in map.Shacks)
            {
                Mark(shack.Position, Color.magenta);
            }

            foreach (var v in map.Viewpoints)
            {
                Mark(v, Color.cyan);
            }

            texture.Apply();
            return texture;
        }
    }
}
