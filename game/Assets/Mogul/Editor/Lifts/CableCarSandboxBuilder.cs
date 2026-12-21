using System;
using System.Collections.Generic;
using System.Linq;
using Mogul.Editor.Scenes;
using Mogul.Presentation.Lifts.CableCar;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Lifts.CableCar;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Tools.Dev;
using Unity.Mathematics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Mogul.Editor.Lifts
{
    /// <summary>
    /// Mogul ▸ Build cable car sandbox (game-play-cable-car task 6.2): finds three lines on the committed base map that
    /// the cable car line solver passes — a Cable car 150 to the summit band, a Cable car 100 with three towers (or any
    /// valid line when the summit line already has three) and a Cable car 80 with no towers over a valley — at least <see cref="Separation"/> m apart, and copies the Game scene to
    /// Scenes/Dev/CableCarSandbox.unity with a <see cref="CableCarSandbox"/> holding them and a dev free camera.
    /// Batch: <c>-executeMethod Mogul.Editor.Lifts.CableCarSandboxBuilder.Build</c>.
    /// </summary>
    public static class CableCarSandboxBuilder
    {
        /// <summary>This editor tool stages base-map content, so it uses the base map's profile (game-play-map-selection 1.2).</summary>
        private static readonly Mogul.Simulation.Terrain.MapProfile BaseProfile = Mogul.Simulation.Terrain.MapProfile.Base;

        public const string ScenePath = "Assets/Mogul/Content/Scenes/Dev/CableCarSandbox.unity";

        /// <summary>Lines stay at least this far apart (m).</summary>
        public const float Separation = 150f;

        private enum Kind
        {
            FreeSpan,
            ThreeTowers,
            Summit,
            Any,
        }

        [MenuItem("Mogul/Build cable car sandbox")]
        public static void Build()
        {
            var map = AssetDatabase.LoadAssetAtPath<BaseMapDefinition>(ChairLiftSandboxBuilder.MapPath);
            var field = map.LoadHeightField();
            var terrain = new MapTowTerrain(field, map.BuildCover());
            var chosen = new List<CableCarSandbox.Line>();
            foreach (var (k, type, n) in new[]
                     {
                         (Kind.Summit, CableCarCatalogue.CableCar150, "Summit150"),
                         (Kind.ThreeTowers, CableCarCatalogue.CableCar100, "ThreeTowers100"),
                         (Kind.FreeSpan, CableCarCatalogue.CableCar80, "FreeSpan80"),
                     })
            {
                var kind = k;
                var name = n;
                if (kind == Kind.ThreeTowers && chosen.Any(l => l.TowerAlong.Length == 3))
                {
                    kind = Kind.Any; // the summit line already has three towers
                    name = "Line100";
                }

                var line = Find(kind, type, terrain, chosen) ?? throw new InvalidOperationException($"No site for the {name} line.");
                line.Name = name;
                chosen.Add(line);
                Debug.Log($"[CableCarSandbox] {name}: {line.Base} → {line.Top} ({Vector2.Distance(line.Base, line.Top):0} m), {line.TowerAlong.Length} towers "
                          + $"[{string.Join(", ", line.TowerAlong.Select((a, i) => $"{a:0} m/{line.TowerHeight[i]} m"))}]");
            }

            BuildScene(chosen.ToArray());
        }

        private static CableCarSandbox.Line Find(Kind kind, CableCarType type, ITowTerrain terrain, IReadOnlyList<CableCarSandbox.Line> avoid)
        {
            var size = terrain.Size;
            var tops = new List<(float2 At, float Ground)>();
            for (var z = 200f; z < size.y - 200f; z += kind == Kind.Summit ? 25f : 50f)
            {
                for (var x = 200f; x < size.x - 200f; x += kind == Kind.Summit ? 25f : 50f)
                {
                    var g = terrain.AltitudeAt(x, z);
                    if ((kind != Kind.Summit || g >= BaseProfile.SummitBand - 60f) && terrain.SteepnessAt(x, z, 16f) < 40f)
                    {
                        tops.Add((new float2(x, z), g));
                    }
                }
            }

            tops.Sort((a, b) => b.Ground.CompareTo(a.Ground));
            var tried = 0;
            var why = new Dictionary<string, int>();
            foreach (var (top, topGround) in tops)
            {
                foreach (var length in new[] { 2400f, 1800f, 2100f, 2700f, 1500f, 3000f })
                {
                    for (var k = 0; k < 24; k++)
                    {
                        math.sincos(math.radians(k * 15f), out var s, out var c);
                        var b = top + new float2(s, c) * length;
                        if (math.any(b < 150f) || math.any(b > size - 150f) || terrain.SteepnessAt(b.x, b.y, 16f) > 8f)
                        {
                            continue;
                        }

                        var average = math.degrees(math.atan2(topGround - terrain.AltitudeAt(b.x, b.y), length));
                        if (average < 16f || average > 40f || avoid.Any(l => SegmentDistance(b, top, l.Base, l.Top) < Separation)
                            || CableCarLineSolver.CheckBase(b, terrain).Count > 0)
                        {
                            continue;
                        }

                        if (++tried > 2000)
                        {
                            Debug.Log($"[CableCarSandbox] {kind}: {tops.Count} tops, gave up: " + string.Join(", ", why.Select(w => w.Key + " " + w.Value)));
                            return null;
                        }

                        var plan = CableCarLineSolver.Plan(type, b, top, kind == Kind.ThreeTowers ? Even(3, length) : null, terrain);
                        for (var count = 1; kind == Kind.Summit && !plan.IsValid && count <= 3; count++)
                        {
                            plan = CableCarLineSolver.Plan(type, b, top, Even(count, length), terrain); // the suggestion settles for fewest problems; try even layouts too
                        }

                        var ok = plan.IsValid && kind switch
                        {
                            Kind.FreeSpan => plan.Towers.Count == 0,
                            Kind.ThreeTowers => plan.Towers.Count == 3,
                            Kind.Any => true,
                            _ => plan.IsSummitStation(BaseProfile),
                        };
                        var key = !plan.IsValid ? plan.Issues[0].Kind.ToString() : plan.IsSummitStation(BaseProfile) ? $"valid summit {plan.Towers.Count}t" : $"valid {plan.Towers.Count}t";
                        why[key] = why.TryGetValue(key, out var n) ? n + 1 : 1;
                        if (!ok)
                        {
                            continue;
                        }

                        return new CableCarSandbox.Line
                        {
                            TypeId = type.Id,
                            Base = b,
                            Top = top,
                            TowerAlong = plan.Towers.Select(t => t.Along).ToArray(),
                            TowerHeight = plan.Towers.Select(t => t.Height).ToArray(),
                        };
                    }
                }
            }

            Debug.Log($"[CableCarSandbox] {kind}: {tops.Count} tops, {tried} lines: " + string.Join(", ", why.Select(w => w.Key + " " + w.Value)));
            return null;
        }

        /// <summary><paramref name="n"/> towers spread evenly along a line of <paramref name="length"/> m.</summary>
        private static List<float> Even(int n, float length)
        {
            var along = new List<float>();
            for (var i = 1; i <= n; i++)
            {
                along.Add(length * i / (n + 1));
            }

            return along;
        }

        private static void BuildScene(CableCarSandbox.Line[] lines)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            {
                AssetDatabase.DeleteAsset(ScenePath);
            }

            if (!AssetDatabase.CopyAsset(GameSceneSetup.ScenePath, ScenePath))
            {
                throw new InvalidOperationException("Could not copy " + GameSceneSetup.ScenePath);
            }

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var camera = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Camera>(true)).FirstOrDefault(c => c.CompareTag("MainCamera"))
                         ?? throw new InvalidOperationException("The Game scene has no main camera.");
            if (!camera.TryGetComponent<DevFreeCamera>(out var free))
            {
                free = camera.gameObject.AddComponent<DevFreeCamera>();
            }

            var focus = lines[0];
            var mid = Vector2.Lerp(focus.Base, focus.Top, 0.5f);
            var dir = (focus.Top - focus.Base).normalized;
            free.Focus = new Vector3(mid.x, 0f, mid.y);
            free.Distance = 1800f;
            free.Yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg + 70f;
            free.Pitch = 25f;
            EditorUtility.SetDirty(free);

            var go = new GameObject("Cable car sandbox");
            var sandbox = go.AddComponent<CableCarSandbox>();
            sandbox.Lines = lines;
            sandbox.Info = AssetDatabase.LoadAssetAtPath<CableCarModelInfo>(CableCarPrefabBuilder.InfoPath);
            EditorUtility.SetDirty(sandbox);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[CableCarSandbox] Built " + ScenePath);
        }

        private static float SegmentDistance(float2 a0, float2 a1, float2 b0, float2 b1)
        {
            var best = float.MaxValue;
            for (var i = 0; i <= 48; i++)
            {
                best = math.min(best, PointToSegment(math.lerp(a0, a1, i / 48f), b0, b1));
                best = math.min(best, PointToSegment(math.lerp(b0, b1, i / 48f), a0, a1));
            }

            return best;
        }

        private static float SegmentDistance(float2 a0, float2 a1, Vector2 b0, Vector2 b1) => SegmentDistance(a0, a1, (float2)b0, (float2)b1);

        private static float PointToSegment(float2 p, float2 a, float2 b)
        {
            var d = b - a;
            var t = math.saturate(math.dot(p - a, d) / math.max(math.lengthsq(d), 1e-6f));
            return math.distance(p, a + d * t);
        }
    }
}
