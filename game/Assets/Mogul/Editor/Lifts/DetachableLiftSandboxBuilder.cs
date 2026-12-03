using System.Collections.Generic;
using System.Linq;
using Mogul.Editor.Scenes;
using Mogul.Presentation.Lifts.Detachable;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Lifts.Detachable;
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
    /// Mogul ▸ Build detachable lift sandbox (detachable task 6.1): finds three sites on the committed base map (a
    /// Quad of ~1,000 m, a covered Six of ~1,500 m across a dip with a compression tower, an Eight of ~3,000 m, or the
    /// longest the map allows down to 2,400 m), each with flat terminal sites, lays out their towers with
    /// <see cref="DetachableLineDesigner"/>, saves them as <see cref="DetachableLiftLineAsset"/>s and copies the Game
    /// scene to Scenes/Dev/DetachableLiftSandbox.unity with a <see cref="DetachableLiftSandbox"/> and a dev free camera.
    /// </summary>
    public static class DetachableLiftSandboxBuilder
    {
        public const string ScenePath = "Assets/Mogul/Content/Scenes/Dev/DetachableLiftSandbox.unity";
        public const string LineFolder = "Assets/Mogul/Content/Scenes/Dev/DetachableLiftSandbox/";

        /// <summary>The sandbox lines: asset name, type, lengths to try (m), covered, needs a compression tower.</summary>
        public static readonly (string Name, string TypeId, float[] Lengths, bool Covered, bool Compression)[] Lines =
        {
            ("EightLine", DetachableLiftCatalogue.EightId, new[] { 3000f, 2800f, 2600f, 2400f }, false, false),
            ("SixLine", DetachableLiftCatalogue.SixId, new[] { 1500f, 1400f, 1600f }, true, true),
            ("QuadLine", DetachableLiftCatalogue.QuadId, new[] { 1000f, 900f, 1100f }, false, false),
        };

        public static string LinePath(string name) => $"{LineFolder}{name}.asset";

        /// <summary>Lines stay at least this far apart (m).</summary>
        public const float Separation = 80f;

        [MenuItem("Mogul/Build detachable lift sandbox")]
        public static void Build()
        {
            var map = AssetDatabase.LoadAssetAtPath<BaseMapDefinition>(ChairLiftSandboxBuilder.MapPath);
            var field = map.LoadHeightField();
            var terrain = new MapTowTerrain(field, map.BuildCover());
            var chosen = new List<DetachableLiftLine>();
            foreach (var (name, typeId, lengths, _, compression) in Lines)
            {
                DetachableLiftLine line = null;
                foreach (var length in lengths)
                {
                    line = FindLine(typeId, length, field, terrain, chosen, compression);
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
                var path = DetachableCablePath.Build(line, field);
                Debug.Log($"[DetachableSandbox] {name}: {line.BaseGround} → {line.TopGround} ({line.HorizontalLength:0} m), {line.Towers.Count} towers "
                          + $"({string.Join(", ", line.Towers.Select(t => $"{t.DistanceAlong:0}:{t.Height}{(t.Head == ChairTowerHead.Compression ? "C" : "")}"))}), "
                          + $"lowest seat {DetachableLineDesigner.LowestSeat(path, field).Clearance:0.0} m");
            }

            System.IO.Directory.CreateDirectory(LineFolder);
            var assets = new List<DetachableLiftLineAsset>();
            for (var i = 0; i < Lines.Length; i++)
            {
                var path = LinePath(Lines[i].Name);
                var asset = AssetDatabase.LoadAssetAtPath<DetachableLiftLineAsset>(path);
                if (asset == null)
                {
                    asset = ScriptableObject.CreateInstance<DetachableLiftLineAsset>();
                    AssetDatabase.CreateAsset(asset, path);
                }

                asset.Set(chosen[i], Lines[i].Covered);
                EditorUtility.SetDirty(asset);
                assets.Add(asset);
            }

            AssetDatabase.SaveAssets();
            BuildScene(assets.ToArray(), chosen[0]);
        }

        private static void BuildScene(DetachableLiftLineAsset[] lines, DetachableLiftLine focus)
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

            var mid = math.lerp(focus.BaseGround, focus.TopGround, 0.2f);
            free.Focus = new Vector3(mid.x, 0f, mid.y);
            free.Distance = 800f;
            free.Yaw = focus.Frame.YawDegrees + 70f;
            free.Pitch = 30f;
            EditorUtility.SetDirty(free);

            var go = new GameObject("Detachable lift sandbox");
            var sandbox = go.AddComponent<DetachableLiftSandbox>();
            sandbox.Lines = lines;
            sandbox.Info = AssetDatabase.LoadAssetAtPath<DetachableLiftModelInfo>(DetachableLiftPrefabBuilder.InfoPath);
            EditorUtility.SetDirty(sandbox);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[DetachableSandbox] Built " + ScenePath);
        }

        /// <summary>
        /// Searches the map for a straight line of about <paramref name="length"/> m running uphill at 8–30° (5° for lines of 2,500 m and more), with flat
        /// terminal sites, no road or building in its corridor and clear of the lines already chosen, that the designer
        /// can clear the ground on (and, when asked, that crosses a dip on a compression tower).
        /// </summary>
        public static DetachableLiftLine FindLine(string typeId, float length, HeightField field, ITowTerrain terrain, IReadOnlyList<DetachableLiftLine> avoid, bool needsCompression)
        {
            var type = DetachableLiftCatalogue.Get(typeId);
            var size = new float2(field.WidthMetres, field.DepthMetres);
            const float margin = 80f;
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
                        if (average < (length >= 2500f ? 5f : 8f) || average > 30f)
                        {
                            continue;
                        }

                        if (terrain.SteepnessAt(b.x, b.y, 12f) > 12f || terrain.SteepnessAt(t.x, t.y, 12f) > 12f)
                        {
                            continue;
                        }

                        var score = avoid.Count == 0 ? math.abs(average - 16f) * 100f : Distance(b, avoid[0]);
                        candidates.Add((score, b, t));
                    }
                }
            }

            var obstacles = new List<TowObstacle>();
            var tried = 0;
            foreach (var (_, b, t) in candidates.OrderBy(c => c.Score))
            {
                if (avoid.Any(l => SegmentDistance(b, t, l.BaseGround, l.TopGround) < Separation)
                    || !CorridorClear(b, t, type.Gauge * 0.5f + 8f, terrain, obstacles)
                    || !DetachableLineDesigner.TerminalsFlat(new DetachableLiftLine(typeId, b, t, new ChairTower[0]), field))
                {
                    continue;
                }

                if (++tried > 500)
                {
                    break;
                }

                var line = DetachableLineDesigner.Design(typeId, b, t, field);
                if (line == null || (needsCompression && DetachableLineDesigner.CompressionTowers(line) == 0))
                {
                    continue;
                }

                var path = DetachableCablePath.Build(line, field);
                if (path.HeadMismatches.Count == 0 && DetachableLineDesigner.LowestSeat(path, field).Clearance >= DetachableLineDesigner.SeatClearance)
                {
                    return line;
                }
            }

            return null;
        }

        private static float Distance(float2 p, DetachableLiftLine line) => SegmentDistance(p, p, line.BaseGround, line.TopGround);

        private static bool CorridorClear(float2 b, float2 t, float half, ITowTerrain terrain, List<TowObstacle> obstacles)
        {
            var length = math.distance(b, t);
            var dir = (t - b) / length;
            for (var d = -20f; d <= length + 20f; d += 8f)
            {
                var p = b + dir * d;
                if (terrain.RoadWithin(p, half))
                {
                    return false;
                }

                obstacles.Clear();
                terrain.QueryObstacles(p - half, p + half, obstacles);
                if (obstacles.Any(o => o.Kind != TowObstacleKind.Tree))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Shortest distance between two 2D segments (sampled; fine for metres-scale checks).</summary>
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
