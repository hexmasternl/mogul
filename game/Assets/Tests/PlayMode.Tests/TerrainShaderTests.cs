using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Mogul.Tests
{
    /// <summary>
    /// The Mogul terrain shader (Shader Graph, Terrain Lit target) draws four layers on an instanced terrain.
    /// Renders a test terrain whose quadrants each use one layer and checks the colours come through.
    /// </summary>
    public sealed class TerrainShaderTests
    {
        private const int Pixels = 256;
        private const float Size = 100f;

        private static readonly Color[] LayerColours =
        {
            new Color(0.9f, 0.1f, 0.1f), // snow slot: red
            new Color(0.1f, 0.9f, 0.1f), // rock slot: green
            new Color(0.1f, 0.1f, 0.9f), // meadow slot: blue
            new Color(0.9f, 0.9f, 0.1f), // packed slot: yellow
        };

        private readonly System.Collections.Generic.List<Object> _created = new System.Collections.Generic.List<Object>();

        [TearDown]
        public void TearDown()
        {
            Shader.SetGlobalVector("_MogulSnowMaskBounds", Vector4.zero);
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
        public IEnumerator FourLayers_RenderOnAnInstancedTerrain()
        {
            var shader = Shader.Find("Mogul/Terrain");
            Assert.IsNotNull(shader, "Mogul/Terrain shader is in the project");
            Assert.IsTrue(shader.isSupported, "Mogul/Terrain compiles for this platform");

            // A mask with no standing snow, so the layers show through the snow overlay.
            var mask = Track(new Texture2D(1, 1, TextureFormat.RGBA32, false, true));
            mask.SetPixel(0, 0, new Color(1f, 0f, 0f, 1f));
            mask.Apply();
            Shader.SetGlobalTexture("_MogulSnowMask", mask);
            Shader.SetGlobalVector("_MogulSnowMaskBounds", new Vector4(0f, 0f, Size, Size));
            Shader.SetGlobalFloat("_MogulNewSnowCm", 0f);

            var terrain = BuildTerrain(shader);
            Assert.IsTrue(terrain.drawInstanced);
            yield return null;

            var pixels = Render(out var texture);
            var path = Path.Combine(Application.dataPath, "..", "..", "Builds", "TestResults", "terrain-shader-spike.png");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, texture.EncodeToPNG());

            for (var layer = 0; layer < 4; layer++)
            {
                var c = pixels[QuadrantCentre(layer)];
                var expected = LayerColours[layer];
                Assert.Greater(c.r + c.g + c.b, 0.15f, $"layer {layer} is lit, not black: {c}");
                for (var channel = 0; channel < 3; channel++)
                {
                    if (expected[channel] > 0.5f)
                    {
                        for (var other = 0; other < 3; other++)
                        {
                            if (expected[other] < 0.5f)
                            {
                                Assert.Greater(c[channel], c[other] * 1.5f, $"layer {layer}: channel {channel} dominates {other} in {c}");
                            }
                        }
                    }
                }
            }
        }

        /// <summary>Layer i fills quadrant i: 0 south-west, 1 south-east, 2 north-west, 3 north-east.</summary>
        private static int QuadrantCentre(int layer)
        {
            var x = (layer % 2) * Pixels / 2 + Pixels / 4;
            var y = (layer / 2) * Pixels / 2 + Pixels / 4;
            return y * Pixels + x;
        }

        private Terrain BuildTerrain(Shader shader)
        {
            var data = Track(new TerrainData { heightmapResolution = 33 });
            data.size = new Vector3(Size, 10f, Size);
            var layers = new TerrainLayer[4];
            for (var i = 0; i < 4; i++)
            {
                var tex = Track(new Texture2D(4, 4, TextureFormat.RGBA32, false));
                var fill = new Color[16];
                for (var k = 0; k < fill.Length; k++)
                {
                    fill[k] = LayerColours[i];
                }

                tex.SetPixels(fill);
                tex.Apply();
                layers[i] = Track(new TerrainLayer { diffuseTexture = tex, tileSize = new Vector2(10f, 10f) });
            }

            data.terrainLayers = layers;
            data.alphamapResolution = 32;
            var alphas = new float[32, 32, 4];
            for (var z = 0; z < 32; z++)
            {
                for (var x = 0; x < 32; x++)
                {
                    alphas[z, x, (z >= 16 ? 2 : 0) + (x >= 16 ? 1 : 0)] = 1f;
                }
            }

            data.SetAlphamaps(0, 0, alphas);

            var go = Track(Terrain.CreateTerrainGameObject(data));
            var terrain = go.GetComponent<Terrain>();
            terrain.materialTemplate = Track(new Material(shader));
            terrain.drawInstanced = true;

            var light = Track(new GameObject("Test Sun")).AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(60f, -30f, 0f);
            light.intensity = 1f;
            return terrain;
        }

        private Color[] Render(out Texture2D texture)
        {
            var rt = Track(new RenderTexture(Pixels, Pixels, 24, RenderTextureFormat.ARGB32));
            var cam = Track(new GameObject("Test Camera")).AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = Size / 2f;
            cam.transform.SetPositionAndRotation(new Vector3(Size / 2f, 50f, Size / 2f), Quaternion.Euler(90f, 0f, 0f));
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.targetTexture = rt;
            cam.Render();

            var previous = RenderTexture.active;
            RenderTexture.active = rt;
            texture = Track(new Texture2D(Pixels, Pixels, TextureFormat.RGBA32, false));
            texture.ReadPixels(new Rect(0, 0, Pixels, Pixels), 0, 0);
            texture.Apply();
            RenderTexture.active = previous;
            return texture.GetPixels();
        }
    }
}
