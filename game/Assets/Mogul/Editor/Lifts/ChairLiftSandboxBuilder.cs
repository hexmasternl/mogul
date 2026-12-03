using System.Collections.Generic;
using System.Linq;
using Mogul.Editor.Scenes;
using Mogul.Presentation.Lifts.Chair;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Lifts.Chair;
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
    /// Mogul ▸ Build chairlift sandbox (chair task 6.1): finds three chairlift sites on the committed base map
    /// (a Double of ~600 m, a Triple of ~1,200 m across a dip with a compression tower, a Quad of ~2,000 m), lays
    /// out their towers with <see cref="ChairLineDesigner"/>, saves them as <see cref="ChairLiftLineAsset"/>s and
    /// copies the Game scene to Scenes/Dev/ChairLiftSandbox.unity with a <see cref="ChairLiftSandbox"/> and a dev
    /// free camera.
    /// </summary>
    public static class ChairLiftSandboxBuilder
    {
        public const string ScenePath = "Assets/Mogul/Content/Scenes/Dev/ChairLiftSandbox.unity";
        public const string LineFolder = "Assets/Mogul/Content/Scenes/Dev/ChairLiftSandbox/";
        public const string MapPath = "Assets/Mogul/Content/Maps/Base/BaseMap.asset";

        /// <summary>The sandbox lines: asset name, type, length (m).</summary>
        public static readonly (string Name, string TypeId, float Length)[] Lines =
        {
            ("QuadLine", ChairLiftCatalogue.QuadId, 2000f),
            ("TripleLine", ChairLiftCatalogue.TripleId, 1200f),
            ("DoubleLine", ChairLiftCatalogue.DoubleId, 600f),
        };

        public static string LinePath(string name) => $"{LineFolder}{name}.asset";

        /// <summary>Lines stay at least this far apart (m).</summary>
        public const float Separation = 80f;

        [MenuItem("Mogul/Build chairlift sandbox")]
        public static void Build()
        {
            var map = AssetDatabase.LoadAssetAtPath<BaseMapDefinition>(MapPath);
            var field = map.LoadHeightField();
            var terrain = new MapTowTerrain(field, map.BuildCover());
            var chosen = new List<ChairLiftLine>();
            foreach (var (name, typeId, length) in Lines)
            {
                var line = FindLine(typeId, length, field, terrain, chosen, typeId == ChairLiftCatalogue.TripleId);
                if (line == null)
                {
                    throw new System.InvalidOperationException($"No site for the {typeId} line of {length} m.");
                }

                chosen.Add(line);
                var path = ChairCablePath.Build(line, field);
                Debug.Log($"[ChairSandbox] {name}: {line.BaseGround} → {line.TopGround}, {line.Towers.Count} towers "
                          + $"({string.Join(", ", line.Towers.Select(t => $"{t.DistanceAlong:0}:{t.Height}{(t.Head == ChairTowerHead.Compression ? "C" : "")}"))}), "
                          + $"lowest seat {ChairLineDesigner.LowestSeat(path, field).Clearance:0.0} m");
            }

            System.IO.Directory.CreateDirectory(LineFolder);
            var assets = new List<ChairLiftLineAsset>();
            for (var i = 0; i < Lines.Length; i++)
            {
                var path = LinePath(Lines[i].Name);
                var asset = AssetDatabase.LoadAssetAtPath<ChairLiftLineAsset>(path);
                if (asset == null)
                {
                    asset = ScriptableObject.CreateInstance<ChairLiftLineAsset>();
                    AssetDatabase.CreateAsset(asset, path);
                }

                asset.Set(chosen[i]);
                EditorUtility.SetDirty(asset);
                assets.Add(asset);
            }

            AssetDatabase.SaveAssets();
            BuildScene(assets.ToArray(), chosen[0]);
        }

        private static void BuildScene(ChairLiftLineAsset[] lines, ChairLiftLine focus)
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

            var mid = math.lerp(focus.BaseGround, focus.TopGround, 0.3f);
            free.Focus = new Vector3(mid.x, 0f, mid.y);
            free.Distance = 700f;
            free.Yaw = focus.Frame.YawDegrees + 70f;
            free.Pitch = 30f;
            EditorUtility.SetDirty(free);

            var go = new GameObject("Chairlift sandbox");
            var sandbox = go.AddComponent<ChairLiftSandbox>();
            sandbox.Lines = lines;
            sandbox.Info = AssetDatabase.LoadAssetAtPath<ChairLiftModelInfo>(ChairLiftPrefabBuilder.InfoPath);
            EditorUtility.SetDirty(sandbox);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[ChairSandbox] Built " + ScenePath);
        }

        /// <summary>
        /// Searches the map for a straight line of about <paramref name="length"/> m running uphill at 10–30°, with
        /// gentle station sites, no road or shack in its corridor and clear of the lines already chosen, that the
        /// designer can clear the ground on. Candidates near the first chosen line are tried first.
        /// </summary>
        public static ChairLiftLine FindLine(string typeId, float length, HeightField field, ITowTerrain terrain, IReadOnlyList<ChairLiftLine> avoid, bool needsCompression)
        {
            var type = ChairLiftCatalogue.Get(typeId);
            var size = new float2(field.WidthMetres, field.DepthMetres);
            const float margin = 80f;
            var candidates = new List<(float Score, float2 Base, float2 Top)>();
            for (var z = margin; z < size.y - margin; z += 48f)
            {
                for (var x = margin; x < size.x - margin; x += 48f)
                {
                    var b = new float2(x, z);
                    var gradient = new float2(
                        field.AltitudeAt(x + 30f, z) - field.AltitudeAt(x - 30f, z),
                        field.AltitudeAt(x, z + 30f) - field.AltitudeAt(x, z - 30f));
                    if (math.lengthsq(gradient) < 1f)
                    {
                        continue;
                    }

                    var uphill = math.atan2(gradient.x, gradient.y);
                    foreach (var turn in new[] { 0f, -20f, 20f })
                    {
                        var a = uphill + math.radians(turn);
                        var t = b + new float2(math.sin(a), math.cos(a)) * length;
                        if (math.any(t < margin) || math.any(t > size - margin))
                        {
                            continue;
                        }

                        var rise = field.AltitudeAt(t.x, t.y) - field.AltitudeAt(b.x, b.y);
                        var average = math.degrees(math.atan2(rise, length));
                        if (average < 10f || average > 30f)
                        {
                            continue;
                        }

                        if (terrain.SteepnessAt(b.x, b.y, 12f) > 22f || terrain.SteepnessAt(t.x, t.y, 12f) > 22f)
                        {
                            continue;
                        }

                        var score = avoid.Count == 0 ? math.abs(average - 18f) * 100f : Distance(b, avoid[0]);
                        candidates.Add((score, b, t));
                    }
                }
            }

            var obstacles = new List<TowObstacle>();
            var tried = 0;
            foreach (var (_, b, t) in candidates.OrderBy(c => c.Score))
            {
                if (!CorridorClear(b, t, type.Gauge * 0.5f + 6f, terrain, obstacles) || avoid.Any(l => SegmentDistance(b, t, l.BaseGround, l.TopGround) < Separation))
                {
                    continue;
                }

                if (++tried > 600)
                {
                    break;
                }

                var line = ChairLineDesigner.Design(typeId, b, t, field);
                if (line == null || (needsCompression && ChairLineDesigner.CompressionTowers(line) == 0))
                {
                    continue;
                }

                var path = ChairCablePath.Build(line, field);
                if (path.HeadMismatches.Count == 0 && ChairLineDesigner.LowestSeat(path, field).Clearance >= ChairLineDesigner.SeatClearance)
                {
                    return line;
                }
            }

            return null;
        }

        private static float Distance(float2 p, ChairLiftLine line) => SegmentDistance(p, p, line.BaseGround, line.TopGround);

        private static bool CorridorClear(float2 b, float2 t, float half, ITowTerrain terrain, List<TowObstacle> obstacles)
        {
            var length = math.distance(b, t);
            var dir = (t - b) / length;
            for (var d = 0f; d <= length; d += 8f)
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
            for (var i = 0; i <= 32; i++)
            {
                var p = math.lerp(a0, a1, i / 32f);
                var d = b1 - b0;
                var t = math.saturate(math.dot(p - b0, d) / math.max(math.lengthsq(d), 1e-6f));
                best = math.min(best, math.distance(p, b0 + d * t));
            }

            for (var i = 0; i <= 32; i++)
            {
                var p = math.lerp(b0, b1, i / 32f);
                var d = a1 - a0;
                var t = math.saturate(math.dot(p - a0, d) / math.max(math.lengthsq(d), 1e-6f));
                best = math.min(best, math.distance(p, a0 + d * t));
            }

            return best;
        }
    }
}
