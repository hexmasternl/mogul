using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Mogul.Tests
{
    /// <summary>
    /// Mogul/Terrain's snow overlay (MogulSnow.hlsl): valley patches grow with new snow and rock steeper
    /// than the bare limit stays bare. West half: flat valley ground. East half: a 56° ramp whose mask B
    /// channel encodes steepness (70° by default, so rock at any new snow).
    /// </summary>
    public sealed class TerrainSnowShaderTests
    {
        private const int Pixels = 256;
        private const float Size = 100f;
        private const int MaskSize = 64;

        private static readonly Color Ground = new Color(0.45f, 0.3f, 0.15f);

        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            Shader.SetGlobalVector("_MogulSnowMaskBounds", Vector4.zero);
            Shader.SetGlobalFloat("_MogulNewSnowCm", 0f);
            foreach (var o in _created)
            {
                Object.Destroy(o);
            }

            _created.Clear();
        }

        private T Track<T>(T o) where T : Object
        {
            _created.Add(o);
            return o;
        }

        [UnityTest]
        public IEnumerator NewSnow_GrowsValleyPatches_AndLeavesSteepRockBare()
        {
            var shader = Shader.Find("Mogul/Terrain");
            Assert.IsNotNull(shader);
            Assert.IsTrue(shader.isSupported, "Mogul/Terrain compiles with the snow function");
            BuildTerrain(shader);
            SetMask();
            yield return null;

            var (valley0, rock0) = SnowShares(0f, "terrain-snow-0cm.png");
            var (valley3, _) = SnowShares(3f, "terrain-snow-3cm.png");
            var (valley10, rock10) = SnowShares(10f, "terrain-snow-10cm.png");

            Assert.That(valley0, Is.InRange(0.3f, 0.6f), "standing valley patches");
            Assert.Greater(valley3, valley0 + 0.05f, "3 cm grows the patches");
            Assert.Less(valley3, 0.95f, "3 cm is still partial");
            Assert.GreaterOrEqual(valley10, 0.95f, "10 cm whitens the valley");
            Assert.LessOrEqual(rock0, 0.02f, "rock is bare at the start");
            Assert.LessOrEqual(rock10, 0.02f, "rock steeper than 40° stays bare at 10 cm");
        }

        /// <summary>
        /// The shader's rock factor matches <see cref="Mogul.Simulation.Snow.SnowCoverage.Rock"/> at 0, 5, 10 and 20 cm
        /// (game-snow-cover-steep-ground task 1.4). The east half's mask encodes a steepness rising from 38° in the
        /// south to 60° in the north, on mountain ground (G = 1), so each mask row shows snow exactly where the C#
        /// formula says it does.
        /// </summary>
        [UnityTest]
        public IEnumerator RockFactor_MatchesTheSimulationFormula_AsNewSnowFalls()
        {
            var shader = Shader.Find("Mogul/Terrain");
            Assert.IsNotNull(shader);
            BuildTerrain(shader);
            SetMask(SteepnessForRow);
            yield return null;

            foreach (var cm in new[] { 0f, 5f, 10f, 20f })
            {
                Shader.SetGlobalFloat("_MogulNewSnowCm", cm);
                var pixels = Render($"terrain-rock-{cm:0}cm.png");
                int compared = 0, wrong = 0;
                for (var y = 2; y < Pixels - 2; y++)
                {
                    var row = (int)((y + 0.5f) / Pixels * MaskSize);
                    var coverage = 1f - Mogul.Simulation.Snow.SnowCoverage.Rock(EncodedSteepness(row), cm);
                    if (coverage > 0.1f && coverage < 0.9f)
                    {
                        continue; // the 1° soft edge
                    }

                    for (var x = Pixels / 2 + 8; x < Pixels - 4; x++)
                    {
                        compared++;
                        var snow = pixels[y * Pixels + x].b > 0.45f;
                        wrong += snow != coverage >= 0.9f ? 1 : 0;
                    }
                }

                Assert.That(compared, Is.GreaterThan(1000), $"{cm} cm compared pixels");
                Assert.That(wrong / (float)compared, Is.LessThanOrEqualTo(0.02f), $"{cm} cm: shader and SnowCoverage.Rock disagree");
            }
        }

        private static float SteepnessForRow(int row) => 38f + 22f * (row + 0.5f) / MaskSize;

        /// <summary>The steepness the shader sees for a mask row: through the 8-bit B channel.</summary>
        private static float EncodedSteepness(int row)
        {
            var b = Mathf.Round(Mogul.Simulation.Snow.SnowCoverage.EncodeSteepness(SteepnessForRow(row)) * 255f) / 255f;
            return Mogul.Simulation.Snow.SnowCoverage.DecodeSteepness(b);
        }

        private void BuildTerrain(Shader shader)
        {
            var data = Track(new TerrainData { heightmapResolution = 129 });
            data.size = new Vector3(Size, 100f, Size);
            var heights = new float[129, 129];
            for (var z = 0; z < 129; z++)
            {
                for (var x = 0; x < 129; x++)
                {
                    var wx = x / 128f * Size;
                    heights[z, x] = Mathf.Max(0f, wx - 50f) * 1.5f / 100f;
                }
            }

            data.SetHeights(0, 0, heights);
            var tex = Track(new Texture2D(4, 4, TextureFormat.RGBA32, false));
            var fill = new Color[16];
            for (var i = 0; i < fill.Length; i++)
            {
                fill[i] = Ground;
            }

            tex.SetPixels(fill);
            tex.Apply();
            data.terrainLayers = new[] { Track(new TerrainLayer { diffuseTexture = tex, tileSize = new Vector2(10f, 10f) }) };

            var terrain = Track(Terrain.CreateTerrainGameObject(data)).GetComponent<Terrain>();
            terrain.materialTemplate = Track(new Material(shader));
            terrain.drawInstanced = true;

            var light = Track(new GameObject("Test Sun")).AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(60f, -30f, 0f);
        }

        /// <param name="eastSteepness">Steepness per mask row on the east half; by default 70° (B = 1, always rock).</param>
        private void SetMask(System.Func<int, float> eastSteepness = null)
        {
            var mask = Track(new Texture2D(MaskSize, MaskSize, TextureFormat.RGBA32, false, true) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp });
            var random = new System.Random(7);
            var colours = new Color32[MaskSize * MaskSize];
            for (var z = 0; z < MaskSize; z++)
            {
                var b = eastSteepness == null ? (byte)255 : (byte)Mathf.Round(Mogul.Simulation.Snow.SnowCoverage.EncodeSteepness(eastSteepness(z)) * 255f);
                for (var x = 0; x < MaskSize; x++)
                {
                    var east = x >= MaskSize / 2;
                    colours[z * MaskSize + x] = new Color32((byte)random.Next(256), east ? (byte)255 : (byte)115, east ? b : (byte)0, 255);
                }
            }

            mask.SetPixels32(colours);
            mask.Apply();
            Shader.SetGlobalTexture("_MogulSnowMask", mask);
            Shader.SetGlobalVector("_MogulSnowMaskBounds", new Vector4(0f, 0f, Size, Size));
            Shader.SetGlobalVector("_MogulSnowColour", new Color(1f, 1f, 1f, 1f));
            Shader.SetGlobalVector("_MogulSnowShadeColour", new Color(0.612f, 0.784f, 0.933f, 1f));
        }

        /// <summary>Share of snow-coloured pixels in the valley (west, away from the seam) and on the rock ramp (east).</summary>
        private (float valley, float rock) SnowShares(float newSnowCm, string file)
        {
            Shader.SetGlobalFloat("_MogulNewSnowCm", newSnowCm);
            var pixels = Render(file);
            int valley = 0, valleySnow = 0, rock = 0, rockSnow = 0;
            for (var y = 4; y < Pixels - 4; y++)
            {
                for (var x = 4; x < Pixels - 4; x++)
                {
                    var c = pixels[y * Pixels + x];
                    var snow = c.b > 0.45f;
                    if (x < Pixels / 2 - 8)
                    {
                        valley++;
                        valleySnow += snow ? 1 : 0;
                    }
                    else if (x > Pixels / 2 + 8)
                    {
                        rock++;
                        rockSnow += snow ? 1 : 0;
                    }
                }
            }

            return ((float)valleySnow / valley, (float)rockSnow / rock);
        }

        private Color[] Render(string file)
        {
            var rt = Track(new RenderTexture(Pixels, Pixels, 24, RenderTextureFormat.ARGB32));
            var cam = Track(new GameObject("Test Camera")).AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = Size / 2f;
            cam.transform.SetPositionAndRotation(new Vector3(Size / 2f, 200f, Size / 2f), Quaternion.Euler(90f, 0f, 0f));
            cam.farClipPlane = 500f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.targetTexture = rt;
            cam.Render();

            var previous = RenderTexture.active;
            RenderTexture.active = rt;
            var texture = Track(new Texture2D(Pixels, Pixels, TextureFormat.RGBA32, false));
            texture.ReadPixels(new Rect(0, 0, Pixels, Pixels), 0, 0);
            texture.Apply();
            RenderTexture.active = previous;
            var path = Path.Combine(Application.dataPath, "..", "..", "Builds", "TestResults", file);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.Destroy(cam.gameObject);
            return texture.GetPixels();
        }
    }
}
