using System.IO;
using Mogul.Editor.Import;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace Mogul.Editor.Maps
{
    /// <summary>
    /// Creates the shared terrain assets if they are missing: the four terrain layers (snow, rock, meadow,
    /// packed) with small tileable textures, the Mogul/Terrain material and the backdrop material.
    /// The textures are generated from periodic noise, so they tile without seams.
    /// </summary>
    public static class TerrainAssetFactory
    {
        public const string LayerFolder = "Assets/Mogul/Content/Terrain/Layers/";
        public const string TerrainMaterialPath = ModelImport.MaterialsFolder + "MogulTerrain.mat";
        public const string BackdropMaterialPath = ModelImport.MaterialsFolder + "MogulBackdrop.mat";

        private static readonly (string Name, Color A, Color B, float Wavelength, float TileMetres)[] Layers =
        {
            ("Snow", Hex("ffffff"), Hex("dfe7f0"), 0.35f, 8f),
            ("Rock", Hex("6e6a68"), Hex("4a4746"), 0.2f, 12f),
            ("Meadow", Hex("7b7a52"), Hex("6b5a44"), 0.25f, 6f),
            ("Packed", Hex("c9c5bb"), Hex("a39b8c"), 0.3f, 4f),
        };

        public static TerrainLayer[] EnsureLayers()
        {
            Directory.CreateDirectory(LayerFolder);
            var result = new TerrainLayer[Layers.Length];
            for (var i = 0; i < Layers.Length; i++)
            {
                var (name, a, b, wavelength, tile) = Layers[i];
                var layerPath = LayerFolder + name + ".terrainlayer";
                var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(layerPath);
                if (layer == null)
                {
                    var texturePath = LayerFolder + name + ".png";
                    File.WriteAllBytes(texturePath, LayerTexture(a, b, wavelength, i).EncodeToPNG());
                    AssetDatabase.ImportAsset(texturePath);
                    layer = new TerrainLayer
                    {
                        diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath),
                        tileSize = new Vector2(tile, tile),
                        smoothness = name == "Snow" ? 0.35f : 0.05f,
                    };
                    AssetDatabase.CreateAsset(layer, layerPath);
                }

                result[i] = layer;
            }

            return result;
        }

        public static Material EnsureTerrainMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(TerrainMaterialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Mogul/Terrain")) { name = "MogulTerrain" };
                material.enableInstancing = true;
                AssetDatabase.CreateAsset(material, TerrainMaterialPath);
            }

            return material;
        }

        /// <summary>The distant ridges: Mogul/SnowLit over dark rock, fully snowed (upward faces white, steep faces rock).</summary>
        public static Material EnsureBackdropMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(BackdropMaterialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Mogul/SnowLit")) { name = "MogulBackdrop" };
                material.SetColor("_BaseColor", Hex("5b5f66"));
                material.SetFloat("_BaseSnow", 1f);
                material.enableInstancing = true;
                AssetDatabase.CreateAsset(material, BackdropMaterialPath);
            }

            return material;
        }

        private static Texture2D LayerTexture(Color a, Color b, float wavelength, int seed)
        {
            const int size = 256;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var period = new float2(1f / wavelength);
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var p = new float2(x, y) / size / wavelength;
                    var n = 0.6f * noise.pnoise(p + seed * 7.3f, period) + 0.3f * noise.pnoise(p * 2f + seed, period * 2f)
                            + 0.1f * noise.pnoise(p * 4f - seed, period * 4f);
                    texture.SetPixel(x, y, Color.Lerp(a, b, math.saturate(n * 0.9f + 0.5f)));
                }
            }

            texture.Apply();
            return texture;
        }

        private static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var c);
            return c;
        }
    }
}
