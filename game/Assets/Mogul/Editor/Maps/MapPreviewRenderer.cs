using System.IO;
using Mogul.Presentation.Terrain;
using Mogul.Presentation.Weather;
using Mogul.Simulation.Terrain;
using Unity.Mathematics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Mogul.Editor.Maps
{
    /// <summary>
    /// Renders a catalogue map's card picture (game-play-map-selection 2.4, design §3) to <c>Preview.png</c> in its folder:
    /// the committed tiles, trees and backdrop in a temporary scene, seen from the map's start view, pulled back so the
    /// mountain above the start area shows, under the Game scene's sun and sky colours. Like the build thumbnails it is a
    /// real camera render, supersampled and averaged down. Without a graphics device (batch mode with -nographics) it
    /// draws a shaded relief of the height field instead, so a preview always exists.
    /// </summary>
    public static class MapPreviewRenderer
    {
        public const int Width = 640;
        public const int Height = 360;
        private const int Supersample = 2;

        /// <summary>The Game camera's field of view; the preview stands this many times further back than the start view.</summary>
        private const float FieldOfView = 50f;
        private const float PullBack = 3f;
        private const float FocusAhead = 600f;
        private const float Pitch = 14f;

        /// <summary>The <c>sky</c> token at the horizon and the Game scene's zenith.</summary>
        private static readonly Color Horizon = new Color32(0x9c, 0xc8, 0xee, 0xff);
        private static readonly Color Zenith = new Color32(0x4a, 0x8a, 0xcc, 0xff);

        /// <summary>Renders <paramref name="entry"/>'s preview, imports it as a UI picture and sets it on the entry. Returns how it was made.</summary>
        public static string RenderInto(MapEntry entry, string folder)
        {
            var path = BaseMapWriter.PreviewPathIn(folder);
            var how = Render(entry, path);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            if (AssetImporter.GetAtPath(path) is TextureImporter importer)
            {
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = true;
                importer.alphaSource = TextureImporterAlphaSource.None;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Bilinear;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.maxTextureSize = 1024;
                importer.textureCompression = TextureImporterCompression.Compressed;
                importer.SaveAndReimport();
            }

            entry.Preview = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            return how;
        }

        /// <summary>Writes the picture to <paramref name="path"/>; "rendered" or "relief (no graphics device)".</summary>
        public static string Render(MapEntry entry, string path)
        {
            var pixels = SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null ? null : RenderScene(entry);
            var how = pixels != null ? "rendered" : "relief (no graphics device)";
            pixels ??= Relief(entry);
            var texture = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            texture.SetPixels32(pixels);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            return how;
        }

        /// <summary>
        /// The camera pose of the preview: the start view's heading, its focus moved <see cref="FocusAhead"/> metres on
        /// up the hill, pulled <see cref="PullBack"/> times further back and flatter, so the card shows the start area in
        /// front and the mountain above it.
        /// </summary>
        public static (Vector3 Position, Quaternion Rotation) Pose(MapEntry entry, HeightField field)
        {
            var view = entry.StartView;
            var profile = entry.Profile;
            var heading = math.radians(view.Heading);
            var at = view.Focus + new float2(math.sin(heading), math.cos(heading)) * FocusAhead;
            var focus = new Vector3(at.x, profile.ToWorldY(field.AltitudeAt(at.x, at.y)), at.y);
            var rotation = Quaternion.Euler(Pitch, view.Heading, 0f);
            return (focus - rotation * Vector3.forward * view.Distance * PullBack, rotation);
        }

        private static Color32[] RenderScene(MapEntry entry)
        {
            var map = entry.Map;
            var scene = EditorSceneManager.NewPreviewScene();
            var async = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false; // a variant still compiling would render with the wrong material
            try
            {
                for (var tz = 0; tz < BaseMapDefinition.TilesPerSide; tz++)
                {
                    for (var tx = 0; tx < BaseMapDefinition.TilesPerSide; tx++)
                    {
                        var go = UnityEngine.Terrain.CreateTerrainGameObject(map.Tiles[tz * BaseMapDefinition.TilesPerSide + tx]);
                        SceneManager.MoveGameObjectToScene(go, scene);
                        go.transform.position = map.TileOrigin(tx, tz);
                        var terrain = go.GetComponent<UnityEngine.Terrain>();
                        terrain.materialTemplate = map.TerrainMaterial;
                        terrain.drawInstanced = true;
                        terrain.treeDistance = 5000f;
                        terrain.treeBillboardDistance = 5000f;
                        terrain.heightmapPixelError = 2f;
                        terrain.basemapDistance = 3000f;
                    }
                }

                if (map.Backdrop != null)
                {
                    var backdrop = new GameObject("Backdrop", typeof(MeshFilter), typeof(MeshRenderer));
                    SceneManager.MoveGameObjectToScene(backdrop, scene);
                    backdrop.GetComponent<MeshFilter>().sharedMesh = map.Backdrop;
                    backdrop.GetComponent<MeshRenderer>().sharedMaterial = map.BackdropMaterial;
                }

                var sun = new GameObject("Preview Sun").AddComponent<Light>();
                SceneManager.MoveGameObjectToScene(sun.gameObject, scene);
                sun.type = LightType.Directional;
                sun.color = new Color(1f, 0.94f, 0.84f);
                sun.intensity = 1.05f;
                sun.shadows = LightShadows.Soft;
                sun.transform.rotation = Quaternion.Euler(25f, 45f, 0f);
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(0.45f, 0.52f, 0.62f);
                RenderSettings.ambientEquatorColor = new Color(0.42f, 0.45f, 0.5f);
                RenderSettings.ambientGroundColor = new Color(0.3f, 0.3f, 0.32f);
                SnowGlobals.SetMask(map.SnowMask, MapAltitude.MapSize);
                SnowGlobals.SetNewSnow(30f); // a winter's day: fresh snow over the valley meadows

                var camera = new GameObject("Preview Camera").AddComponent<Camera>();
                SceneManager.MoveGameObjectToScene(camera.gameObject, scene);
                camera.scene = scene;
                camera.enabled = false;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Horizon;
                camera.fieldOfView = FieldOfView;
                camera.nearClipPlane = 1f;
                camera.farClipPlane = 15000f;
                camera.allowMSAA = false;
                camera.allowHDR = false;
                var (position, rotation) = Pose(entry, map.LoadHeightField());
                camera.transform.SetPositionAndRotation(position, rotation);

                var w = Width * Supersample;
                var h = Height * Supersample;
                var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                var previous = RenderTexture.active;
                Color32[] big;
                try
                {
                    camera.targetTexture = rt;
                    camera.aspect = Width / (float)Height;
                    camera.Render(); // twice: the first render after a material change can miss a shader variant
                    camera.Render();
                    RenderTexture.active = rt;
                    var read = new Texture2D(w, h, TextureFormat.RGBA32, false);
                    read.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                    read.Apply();
                    big = read.GetPixels32();
                    Object.DestroyImmediate(read);
                }
                finally
                {
                    camera.targetTexture = null;
                    RenderTexture.active = previous;
                    RenderTexture.ReleaseTemporary(rt);
                }

                var image = Downsample(big, w, Supersample);
                return LooksEmpty(image) ? null : SkyGradient(image);
            }
            finally
            {
                SnowGlobals.Clear();
                ShaderUtil.allowAsyncCompilation = async;
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        /// <summary>True when nothing but the clear colour came out (the terrain did not draw).</summary>
        private static bool LooksEmpty(Color32[] image)
        {
            Color32 sky = Horizon;
            var other = 0;
            foreach (var c in image)
            {
                if (math.abs(c.r - sky.r) + math.abs(c.g - sky.g) + math.abs(c.b - sky.b) > 6)
                {
                    other++;
                }
            }

            return other < image.Length / 20;
        }

        /// <summary>Replaces the flat clear colour above the mountains with the sky gradient, horizon to zenith.</summary>
        private static Color32[] SkyGradient(Color32[] image)
        {
            Color32 sky = Horizon;
            for (var y = 0; y < Height; y++)
            {
                Color32 c = Color.Lerp(Horizon, Zenith, math.saturate((y - Height * 0.45f) / (Height * 0.55f)));
                for (var x = 0; x < Width; x++)
                {
                    var p = image[y * Width + x];
                    if (p.r == sky.r && p.g == sky.g && p.b == sky.b)
                    {
                        image[y * Width + x] = c;
                    }
                }
            }

            return image;
        }

        private static Color32[] Downsample(Color32[] pixels, int width, int factor)
        {
            var result = new Color32[Width * Height];
            var n = factor * factor;
            for (var y = 0; y < Height; y++)
            {
                for (var x = 0; x < Width; x++)
                {
                    int r = 0, g = 0, b = 0;
                    for (var dy = 0; dy < factor; dy++)
                    {
                        for (var dx = 0; dx < factor; dx++)
                        {
                            var c = pixels[(y * factor + dy) * width + x * factor + dx];
                            r += c.r;
                            g += c.g;
                            b += c.b;
                        }
                    }

                    result[y * Width + x] = new Color32((byte)(r / n), (byte)(g / n), (byte)(b / n), 255);
                }
            }

            return result;
        }

        /// <summary>
        /// The fallback picture: a shaded relief of the height field (snow white above the valley, rock grey on steep
        /// ground, forest green from the committed trees), cropped to the map's lower two thirds around the start area.
        /// </summary>
        public static Color32[] Relief(MapEntry entry)
        {
            var map = entry.Map;
            var field = map.LoadHeightField();
            var profile = entry.Profile;
            var size = field.WidthMetres;
            var scale = size / Width; // the whole map's width, 16:9 of it from the south edge up
            var light = math.normalize(new float3(-1f, 1.4f, -0.6f));
            var forest = new bool[Width * Height];
            foreach (var tree in map.BuildCover().Trees)
            {
                var px = (int)(tree.Position.x / scale);
                var py = (int)(tree.Position.y / scale);
                if (px >= 0 && py >= 0 && px < Width && py < Height)
                {
                    forest[py * Width + px] = true;
                }
            }

            var result = new Color32[Width * Height];
            for (var py = 0; py < Height; py++)
            {
                for (var px = 0; px < Width; px++)
                {
                    var x = (px + 0.5f) * scale;
                    var z = (py + 0.5f) * scale;
                    var gx = (field.AltitudeAt(x + scale, z) - field.AltitudeAt(x - scale, z)) / (2f * scale);
                    var gz = (field.AltitudeAt(x, z + scale) - field.AltitudeAt(x, z - scale)) / (2f * scale);
                    var n = math.normalize(new float3(-gx, 1f, -gz));
                    var shade = 0.45f + 0.55f * math.saturate(math.dot(n, light));
                    var steep = math.degrees(math.atan(math.length(new float2(gx, gz))));
                    var altitude = field.AltitudeAt(x, z);
                    var c = steep > 40f ? new Color(0.48f, 0.46f, 0.45f)
                        : forest[py * Width + px] ? new Color(0.22f, 0.36f, 0.26f)
                        : altitude < profile.ValleyFloor + 5f ? new Color(0.93f, 0.94f, 0.92f)
                        : Color.white;
                    result[py * Width + px] = c * shade;
                }
            }

            return result;
        }
    }
}
