using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Editing;
using Unity.Mathematics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Mogul.Editor.Scenes
{
    /// <summary>
    /// The terrain editor's look check (game-play-terrain-editor task 3.3). It renders three shots near the start
    /// view, each in colour and in greyscale:
    /// - the following mask on a slope
    /// - a pinned preview in the forest, with the trees that would go highlighted
    /// - an invalid mask (dashed and hatched)
    /// The greyscale copies check that valid and invalid read without colour. Mogul ▸ Terrain editor ▸ Capture look
    /// check; -executeMethod Mogul.Editor.Scenes.TerrainEditorGallery.CaptureFromCommandLine (needs graphics).
    /// </summary>
    public static class TerrainEditorGallery
    {
        /// <summary>This editor tool stages base-map content, so it uses the base map's profile (game-play-map-selection 1.2).</summary>
        private static readonly Mogul.Simulation.Terrain.MapProfile BaseProfile = Mogul.Simulation.Terrain.MapProfile.Base;

        public const string ReviewFolder = "../art/blender/terrain-editor/";
        private const int Width = 1600;
        private const int Height = 900;

        [MenuItem("Mogul/Terrain editor/Capture look check")]
        public static void Capture()
        {
            var scene = EditorSceneManager.OpenScene(GameSceneSetup.ScenePath, OpenSceneMode.Single);
            var loader = Object.FindAnyObjectByType<BaseMapLoader>();
            var camera = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).First(c => c.name == "Main Camera");
            loader.Load();
            var field = loader.Heights;
            var cover = loader.Map.BuildCover();
            var trees = TreeGridIndex.FromCover(cover);
            var limits = FlattenLimits.Default;
            var marker = Lifts.TowLiftPrefabBuilder.EnsureMarkerMaterial();
            var graded = GameSceneSetup.EnsureGradedMaterial();
            loader.Trees.HighlightMarker = marker;
            var root = new GameObject("Look check");
            var mask = FlattenMaskView.Create(root.transform, marker);
            var preview = FlattenPreview.Create(root.transform, graded);
            var focus = new float2(1980f, 1000f); // the default start view's focus
            var report = new List<string>();
            try
            {
                // 1. The following mask on a slope: a 24 m square where the ground is 12–22° steep.
                var slope = Find(focus, p => math.abs(field.SteepnessAt(p.x, p.y) - 17f) < 5f && TerrainFlatten.Plan(field, p, 24f, limits).DeepestChange <= limits.MaxDepth);
                mask.Show(slope, 24f, limits.BandMin, true, field, BaseProfile);
                preview.Hide();
                loader.HighlightCover(null, null);
                report.Add(Shot(camera, loader, field, slope, 90f, "mask-on-slope") + $" at {slope}, {field.SteepnessAt(slope.x, slope.y):0} deg");

                // 2. A pinned 32 m preview in the forest: the trees and rocks that would go are highlighted.
                var forest = Find(focus, p =>
                {
                    var plan = TerrainFlatten.Plan(field, p, 32f, limits);
                    return plan.DeepestChange <= limits.MaxDepth && Affected(plan, trees).Count >= 8;
                });
                var pinned = TerrainFlatten.Plan(field, forest, 32f, limits);
                var gone = Affected(pinned, trees);
                var rocks = Enumerable.Range(0, cover.Rocks.Count).Where(i => pinned.Affects(cover.Rocks[i].Position)).ToArray();
                mask.Show(pinned.Centre, pinned.Side, pinned.Band, true, field, BaseProfile);
                preview.Show(pinned, BaseProfile);
                loader.HighlightCover(gone, rocks);
                report.Add(Shot(camera, loader, field, forest, 110f, "pinned-in-forest") + $" at {forest}, {gone.Count} trees and {rocks.Length} rocks highlighted");

                // 3. An invalid mask: a 48 m square on ground so steep it would move more than 8 m.
                var steep = Find(focus, p => TerrainFlatten.Plan(field, p, 48f, limits).DeepestChange > limits.MaxDepth + 2f);
                var invalid = TerrainFlatten.Plan(field, steep, 48f, limits);
                mask.Show(invalid.Centre, invalid.Side, invalid.Band, false, field, BaseProfile);
                preview.Show(invalid, BaseProfile);
                loader.HighlightCover(null, null);
                report.Add(Shot(camera, loader, field, steep, 150f, "invalid-mask") + $" at {steep}, deepest change {invalid.DeepestChange:0.0} m");

                File.WriteAllLines(Path.Combine(ReviewFolder, "look-check.txt"), report);
                Debug.Log("[TerrainEditorGallery]\n" + string.Join("\n", report));
            }
            finally
            {
                EditorSceneManager.OpenScene(GameSceneSetup.ScenePath, OpenSceneMode.Single); // throw the loaded map away
            }
        }

        public static void CaptureFromCommandLine()
        {
            Capture();
            EditorApplication.Exit(0);
        }

        private static List<int> Affected(FlattenPlan plan, TreeGridIndex trees)
        {
            plan.Bounds(out var min, out var max);
            var candidates = new List<int>();
            trees.Query(min, max, candidates);
            return candidates.Where(i => plan.Affects(trees.Position(i))).OrderBy(i => i).ToList();
        }

        /// <summary>The nearest spot to <paramref name="near"/> (rings 20 m apart) that <paramref name="wanted"/> accepts.</summary>
        private static float2 Find(float2 near, System.Func<float2, bool> wanted)
        {
            for (var r = 0f; r < 1500f; r += 20f)
            {
                var steps = math.max(1, (int)(2f * math.PI * r / 20f));
                for (var a = 0; a < steps; a++)
                {
                    var p = near + r * new float2(math.cos(2f * math.PI * a / steps), math.sin(2f * math.PI * a / steps));
                    if (p.x > 100f && p.y > 100f && p.x < MapAltitude.MapSize - 100f && p.y < MapAltitude.MapSize - 100f && wanted(p))
                    {
                        return p;
                    }
                }
            }

            throw new System.InvalidOperationException("no spot found for the look check");
        }

        /// <summary>Renders the camera looking north at <paramref name="target"/> from <paramref name="distance"/> m, 40° down; colour and greyscale.</summary>
        private static string Shot(Camera camera, BaseMapLoader loader, HeightField field, float2 target, float distance, string name)
        {
            const float pitch = 40f;
            var ground = new Vector3(target.x, BaseProfile.ToWorldY(field.AltitudeAt(target.x, target.y)), target.y);
            var rotation = Quaternion.Euler(pitch, 0f, 0f);
            camera.transform.SetPositionAndRotation(ground - rotation * Vector3.forward * distance, rotation);
            camera.fieldOfView = 40f;
            var rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            try
            {
                camera.targetTexture = rt;
                loader.Trees.Submit(camera);
                camera.Render();
                RenderTexture.active = rt;
                var image = new Texture2D(Width, Height, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                image.Apply();
                Directory.CreateDirectory(ReviewFolder);
                File.WriteAllBytes(Path.Combine(ReviewFolder, name + ".png"), image.EncodeToPNG());
                var pixels = image.GetPixels32();
                for (var i = 0; i < pixels.Length; i++)
                {
                    var c = pixels[i];
                    var y = (byte)math.clamp(math.round(0.299f * c.r + 0.587f * c.g + 0.114f * c.b), 0f, 255f);
                    pixels[i] = new Color32(y, y, y, 255);
                }

                image.SetPixels32(pixels);
                image.Apply();
                File.WriteAllBytes(Path.Combine(ReviewFolder, name + "-grey.png"), image.EncodeToPNG());
                Object.DestroyImmediate(image);
                return name + ".png";
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = null;
                Object.DestroyImmediate(rt);
            }
        }
    }
}
