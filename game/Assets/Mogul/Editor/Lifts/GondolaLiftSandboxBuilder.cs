using System.Collections.Generic;
using System.Linq;
using Mogul.Editor.Scenes;
using Mogul.Presentation.Lifts.Gondola;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Lifts.Gondola;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Terrain;
using Mogul.Tools.Dev;
using Unity.Mathematics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Mogul.Editor.Lifts
{
    /// <summary>
    /// Mogul ▸ Build gondola sandbox (game-play-gondola-lift task 3.3): finds two sites on the committed base map, a
    /// Gondola 8 of about 1,800 m and a Gondola 10 of about 2,600 m with a mid-station halfway, each a straight line
    /// uphill that the gondola line checker passes once Fill in towers has placed its towers, saves them as
    /// <see cref="GondolaLiftLineAsset"/>s and copies the Game scene to Scenes/Dev/GondolaSandbox.unity with a
    /// <see cref="GondolaLiftSandbox"/> and a dev free camera.
    /// </summary>
    public static class GondolaLiftSandboxBuilder
    {
        public const string ScenePath = "Assets/Mogul/Content/Scenes/Dev/GondolaSandbox.unity";
        public const string LineFolder = "Assets/Mogul/Content/Scenes/Dev/GondolaSandbox/";

        /// <summary>The sandbox lines: asset name, type, lengths to try (m), with a mid-station, starting cabin colour.</summary>
        public static readonly (string Name, string TypeId, float[] Lengths, bool Mid, int Colour)[] Lines =
        {
            ("TenMidLine", GondolaLiftCatalogue.Gondola10Id, new[] { 2600f, 2400f, 2200f, 2000f, 1800f }, true, 0),
            ("EightLine", GondolaLiftCatalogue.Gondola8Id, new[] { 1800f, 1600f, 1400f, 1200f }, false, 1),
        };

        public static string LinePath(string name) => $"{LineFolder}{name}.asset";

        /// <summary>Lines stay at least this far apart (m).</summary>
        public const float Separation = 120f;

        [MenuItem("Mogul/Build gondola sandbox")]
        public static void Build()
        {
            var map = AssetDatabase.LoadAssetAtPath<BaseMapDefinition>(ChairLiftSandboxBuilder.MapPath);
            var field = map.LoadHeightField();
            var terrain = new MapTowTerrain(field, map.BuildCover());
            var chosen = new List<GondolaLiftLine>();
            foreach (var (name, typeId, lengths, mid, _) in Lines)
            {
                GondolaLiftLine line = null;
                foreach (var length in lengths)
                {
                    line = FindLine(typeId, length, mid, field, terrain, chosen);
                    if (line != null)
                    {
                        break;
                    }
                }

                if (line == null)
                {
                    throw new System.InvalidOperationException($"No site for the {typeId} line.");
                }

                chosen.Add(line);
                Debug.Log($"[GondolaSandbox] {name}: {line.BaseGround} → {line.TopGround} ({line.HorizontalLength:0} m), {line.Towers.Count} towers, "
                          + (line.HasMidStation ? $"mid-station at {line.MidStationAlong:0} m" : "no mid-station"));
            }

            System.IO.Directory.CreateDirectory(LineFolder);
            var assets = new List<GondolaLiftLineAsset>();
            for (var i = 0; i < Lines.Length; i++)
            {
                var path = LinePath(Lines[i].Name);
                var asset = AssetDatabase.LoadAssetAtPath<GondolaLiftLineAsset>(path);
                if (asset == null)
                {
                    asset = ScriptableObject.CreateInstance<GondolaLiftLineAsset>();
                    AssetDatabase.CreateAsset(asset, path);
                }

                asset.Set(chosen[i], Lines[i].Colour);
                EditorUtility.SetDirty(asset);
                assets.Add(asset);
            }

            AssetDatabase.SaveAssets();
            BuildScene(assets.ToArray(), chosen[0]);
        }

        private static void BuildScene(GondolaLiftLineAsset[] lines, GondolaLiftLine focus)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            {
                AssetDatabase.DeleteAsset(ScenePath);
            }

            if (!AssetDatabase.CopyAsset(GameSceneSetup.ScenePath, ScenePath))
            {
                throw new System.InvalidOperationException("Could not copy " + GameSceneSetup.ScenePath);
            }

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var camera = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Camera>(true)).FirstOrDefault(c => c.CompareTag("MainCamera"));
            if (camera == null)
            {
                throw new System.InvalidOperationException("The Game scene has no main camera.");
            }

            if (!camera.TryGetComponent<DevFreeCamera>(out var free))
            {
                free = camera.gameObject.AddComponent<DevFreeCamera>();
            }

            var at = focus.HasMidStation ? focus.MidStationGround : math.lerp(focus.BaseGround, focus.TopGround, 0.5f);
            free.Focus = new Vector3(at.x, 0f, at.y);
            free.Distance = 700f;
            free.Yaw = focus.Frame.YawDegrees + 70f;
            free.Pitch = 30f;
            EditorUtility.SetDirty(free);

            var go = new GameObject("Gondola sandbox");
            var sandbox = go.AddComponent<GondolaLiftSandbox>();
            sandbox.Lines = lines;
            sandbox.Info = AssetDatabase.LoadAssetAtPath<GondolaLiftModelInfo>(GondolaLiftPrefabBuilder.InfoPath);
            EditorUtility.SetDirty(sandbox);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[GondolaSandbox] Built " + ScenePath);
        }

        /// <summary>
        /// Searches the map for a straight line of about <paramref name="length"/> m running uphill at 6–30° on average,
        /// clear of the lines already chosen, that the gondola line checker passes once Fill in towers has placed its
        /// towers (with a mid-station halfway when asked).
        /// </summary>
        public static GondolaLiftLine FindLine(string typeId, float length, bool mid, HeightField field, ITowTerrain terrain, IReadOnlyList<GondolaLiftLine> avoid)
        {
            var type = GondolaLiftCatalogue.Get(typeId);
            var size = new float2(field.WidthMetres, field.DepthMetres);
            const float margin = 100f;
            var candidates = new List<(float Score, float2 Base, float2 Top)>();
            for (var z = margin; z < size.y - margin; z += 40f)
            {
                for (var x = margin; x < size.x - margin; x += 40f)
                {
                    var b = new float2(x, z);
                    var gradient = new float2(
                        field.AltitudeAt(x + 30f, z) - field.AltitudeAt(x - 30f, z),
                        field.AltitudeAt(x, z + 30f) - field.AltitudeAt(x, z - 30f));
                    if (math.lengthsq(gradient) < 0.25f)
                    {
                        continue;
                    }

                    var uphill = math.atan2(gradient.x, gradient.y);
                    foreach (var turn in new[] { 0f, -15f, 15f, -30f, 30f })
                    {
                        var a = uphill + math.radians(turn);
                        var t = b + new float2(math.sin(a), math.cos(a)) * length;
                        if (math.any(t < margin) || math.any(t > size - margin))
                        {
                            continue;
                        }

                        var rise = field.AltitudeAt(t.x, t.y) - field.AltitudeAt(b.x, b.y);
                        var average = math.degrees(math.atan2(rise, length));
                        if (average < 6f || average > 30f
                            || terrain.SteepnessAt(b.x, b.y, 16f) > 10f || terrain.SteepnessAt(t.x, t.y, 16f) > 10f)
                        {
                            continue;
                        }

                        if (mid)
                        {
                            var m = math.lerp(b, t, 0.5f);
                            if (terrain.SteepnessAt(m.x, m.y, 16f) > 10f)
                            {
                                continue;
                            }
                        }

                        var score = avoid.Count == 0 ? math.abs(average - 15f) * 100f : -Distance(b, avoid[0]);
                        candidates.Add((score, b, t));
                    }
                }
            }

            var tried = 0;
            var midAlong = mid ? length * 0.5f : float.NaN;
            foreach (var (_, b, t) in candidates.OrderBy(c => c.Score))
            {
                if (avoid.Any(l => SegmentDistance(b, t, l.BaseGround, l.TopGround) < Separation))
                {
                    continue;
                }

                if (++tried > 400)
                {
                    break;
                }

                var towers = GondolaLineChecker.FillInTowers(type, b, t, midAlong, new List<float>(), terrain);
                if (towers == null)
                {
                    continue;
                }

                var plan = GondolaLineChecker.Check(type, b, t, midAlong, towers, terrain);
                if (plan.IsValid)
                {
                    return plan.Line();
                }
            }

            return null;
        }

        private static float Distance(float2 p, GondolaLiftLine line) => SegmentDistance(p, p, line.BaseGround, line.TopGround);

        private static float SegmentDistance(float2 a0, float2 a1, float2 b0, float2 b1)
        {
            var best = float.MaxValue;
            for (var i = 0; i <= 48; i++)
            {
                var p = math.lerp(a0, a1, i / 48f);
                var d = b1 - b0;
                var t = math.saturate(math.dot(p - b0, d) / math.max(math.lengthsq(d), 1e-6f));
                best = math.min(best, math.distance(p, b0 + d * t));
            }

            for (var i = 0; i <= 48; i++)
            {
                var p = math.lerp(b0, b1, i / 48f);
                var d = a1 - a0;
                var t = math.saturate(math.dot(p - a0, d) / math.max(math.lengthsq(d), 1e-6f));
                best = math.min(best, math.distance(p, a0 + d * t));
            }

            return best;
        }
    }
}
