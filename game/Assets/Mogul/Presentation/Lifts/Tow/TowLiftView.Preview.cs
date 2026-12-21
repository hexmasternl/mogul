using System;
using System.Collections.Generic;
using Mogul.Simulation.Lifts.Tow;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mogul.Presentation.Lifts.Tow
{
    /// <summary>
    /// Preview mode (design §7): the same view of a plan, drawn with the shared ghost material, parts named by an
    /// issue tinted with the invalid colour, a ring at every tree the corridor would clear and a warning sign at
    /// every issue. A preview has no lift and no carriers and never touches the session or the terrain; dispose it
    /// with <see cref="Dispose"/>.
    /// </summary>
    public sealed partial class TowLiftView
    {
        /// <summary>Ring colour for trees that would be cleared (amber, readable on snow and forest).</summary>
        public static readonly Color ClearedTreeColour = new Color(0.95f, 0.66f, 0.12f, 1f);

        /// <summary>Warning sign colour: the design system's invalid colour (#c42b1c).</summary>
        public static readonly Color WarningColour = new Color(0xc4 / 255f, 0x2b / 255f, 0x1c / 255f, 1f);

        /// <summary>Warning signs float this far above the ground at the issue's position (m).</summary>
        public const float WarningHeight = 7f;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private readonly List<Transform> _warnings = new List<Transform>();
        private Mesh _ringMesh;
        private Mesh _warningMesh;

        public bool IsPreview { get; private set; }

        /// <summary>Rings drawn at cleared trees.</summary>
        public int ClearedTreeRings { get; private set; }

        /// <summary>Warning signs drawn at issues.</summary>
        public IReadOnlyList<Transform> Warnings => _warnings;

        public bool BaseStationInvalid { get; private set; }

        public bool TopStationInvalid { get; private set; }

        public bool LineInvalid { get; private set; }

        /// <summary>
        /// A preview of a plan (no lift). <paramref name="treePosition"/> maps a cover tree index to its map
        /// position for the cleared-tree rings; <paramref name="terrain"/> gives the ground for rings and signs.
        /// </summary>
        public static TowLiftView CreatePreview(Mogul.Simulation.Terrain.MapProfile profile, Transform parent, TowLiftPrefabSet set, TowLinePlan plan, ITowTerrain terrain,
            Func<int, float2> treePosition = null)
        {
            var view = Create(profile, parent, set, plan, null, terrain);
            view.ApplyPreview(terrain, treePosition);
            return view;
        }

        /// <summary>Removes the preview (or view) and everything it made, this frame.</summary>
        public void Dispose()
        {
            if (this != null)
            {
                Destroy(gameObject);
            }
        }

        private void ApplyPreview(ITowTerrain terrain, Func<int, float2> treePosition)
        {
            IsPreview = true;
            foreach (var issue in Plan.Issues)
            {
                switch (issue.Kind)
                {
                    case TowLineIssueKind.BaseGround:
                    case TowLineIssueKind.BaseTooSteepToLevel:
                        BaseStationInvalid = true;
                        break;
                    case TowLineIssueKind.TopGround:
                    case TowLineIssueKind.TopTooSteepToLevel:
                        TopStationInvalid = true;
                        break;
                    case TowLineIssueKind.Levelling:
                        if (issue.Limit >= 1f)
                        {
                            TopStationInvalid = true;
                        }
                        else
                        {
                            BaseStationInvalid = true;
                        }

                        break;
                    case TowLineIssueKind.OutsideMap:
                    case TowLineIssueKind.NotUphill:
                    case TowLineIssueKind.TooShort:
                    case TowLineIssueKind.TooLong:
                        BaseStationInvalid = TopStationInvalid = LineInvalid = true;
                        break;
                    default:
                        LineInvalid = true;
                        break;
                }
            }

            Ghost(BaseStation, BaseStationInvalid);
            Ghost(TopStation, TopStationInvalid);
            foreach (var pole in _poleRenderers)
            {
                pole.sharedMaterial = LineInvalid ? _set.GhostInvalid : _set.Ghost;
                pole.shadowCastingMode = ShadowCastingMode.Off;
            }

            if (LineInvalid)
            {
                Tint(Cable, WarningColour);
            }

            if (treePosition != null && Plan.ClearedTrees.Length > 0)
            {
                _ringMesh = RingMesh(1.1f, 1.5f, 24);
                foreach (var tree in Plan.ClearedTrees)
                {
                    var p = treePosition(tree);
                    Marker("Cleared tree", _ringMesh, new Vector3(p.x, terrain.AltitudeAt(p.x, p.y) + 0.15f, p.y), ClearedTreeColour);
                    ClearedTreeRings++;
                }
            }

            if (Plan.Issues.Count > 0)
            {
                _warningMesh = WarningMesh();
                foreach (var issue in Plan.Issues)
                {
                    var p = issue.Position;
                    var ground = terrain != null ? terrain.AltitudeAt(p.x, p.y) : Plan.BaseAltitude;
                    _warnings.Add(Marker($"Warning: {issue.Kind}", _warningMesh, new Vector3(p.x, ground + WarningHeight, p.y), WarningColour).transform);
                }
            }
        }

        private void Ghost(GameObject station, bool invalid)
        {
            var material = invalid ? _set.GhostInvalid : _set.Ghost;
            foreach (var renderer in station.GetComponentsInChildren<Renderer>(true))
            {
                var materials = renderer.sharedMaterials;
                for (var i = 0; i < materials.Length; i++)
                {
                    materials[i] = material;
                }

                renderer.sharedMaterials = materials;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        private static void Tint(Renderer renderer, Color colour)
        {
            var block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            block.SetColor(BaseColorId, colour);
            renderer.SetPropertyBlock(block);
        }

        private GameObject Marker(string name, Mesh mesh, Vector3 localPosition, Color colour)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPosition;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = _set.Marker;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            Tint(renderer, colour);
            return go;
        }

        /// <summary>Turns the warning signs to face the camera (about the vertical).</summary>
        private void FaceWarnings(Vector3 cameraWorld)
        {
            foreach (var warning in _warnings)
            {
                var to = cameraWorld - warning.position;
                to.y = 0f;
                if (to.sqrMagnitude > 1e-4f)
                {
                    warning.rotation = Quaternion.LookRotation(-to);
                }
            }
        }

        /// <summary>A flat ring on the ground (XZ), facing up.</summary>
        private static Mesh RingMesh(float inner, float outer, int segments)
        {
            var vertices = new Vector3[segments * 2];
            var indices = new int[segments * 6];
            for (var i = 0; i < segments; i++)
            {
                var a = 2f * Mathf.PI * i / segments;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                vertices[2 * i] = d * inner;
                vertices[2 * i + 1] = d * outer;
                var j = (i + 1) % segments;
                indices[i * 6] = 2 * i;
                indices[i * 6 + 1] = 2 * j;
                indices[i * 6 + 2] = 2 * i + 1;
                indices[i * 6 + 3] = 2 * i + 1;
                indices[i * 6 + 4] = 2 * j;
                indices[i * 6 + 5] = 2 * j + 1;
            }

            var mesh = new Mesh { name = "Cleared tree ring", vertices = vertices, triangles = indices };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>A 2.4 m warning sign in the XY plane: a triangle with an exclamation mark cut as a bar and a dot.</summary>
        public static Mesh CreateWarningMesh() => WarningMesh();

        private static Mesh WarningMesh()
        {
            const float s = 2.4f;
            var h = s * Mathf.Sqrt(3f) / 2f;
            var vertices = new List<Vector3>
            {
                // Outer triangle, inner triangle (the frame).
                new Vector3(-s / 2f, 0f, 0f), new Vector3(s / 2f, 0f, 0f), new Vector3(0f, h, 0f),
                new Vector3(-s / 2f + 0.35f, 0.2f, 0f), new Vector3(s / 2f - 0.35f, 0.2f, 0f), new Vector3(0f, h - 0.4f, 0f),
                // Exclamation bar and dot.
                new Vector3(-0.1f, 0.75f, 0f), new Vector3(0.1f, 0.75f, 0f), new Vector3(0.12f, h - 0.75f, 0f), new Vector3(-0.12f, h - 0.75f, 0f),
                new Vector3(-0.1f, 0.35f, 0f), new Vector3(0.1f, 0.35f, 0f), new Vector3(0.1f, 0.55f, 0f), new Vector3(-0.1f, 0.55f, 0f),
            };
            var indices = new List<int>
            {
                0, 2, 3, 3, 2, 5, // left side of the frame
                2, 1, 5, 5, 1, 4, // right side
                1, 0, 4, 4, 0, 3, // bottom
                6, 8, 7, 6, 9, 8, // bar
                10, 12, 11, 10, 13, 12, // dot
            };
            var mesh = new Mesh { name = "Warning sign" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private void DestroyPreviewMeshes()
        {
            if (_ringMesh != null)
            {
                Destroy(_ringMesh);
            }

            if (_warningMesh != null)
            {
                Destroy(_warningMesh);
            }
        }
    }
}
