using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mogul.Presentation.Terrain
{
    /// <summary>
    /// The cover-highlight hook (game-play-terrain-editor design §4): marks the trees and rocks a pending edit
    /// would remove. Highlighted instances are drawn with a tint and get a ring on the ground. Instances are
    /// matched by world position, because the terrain's instance lists are compacted as cover is removed.
    /// </summary>
    public sealed partial class TerrainTreeRenderer
    {
        /// <summary>The highlight colour (the tow preview's cleared-tree amber).</summary>
        public static readonly Color HighlightColour = new Color(0.95f, 0.66f, 0.12f, 1f);

        private const float MatchDistance = 0.05f;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private readonly List<Vector3> _highlight = new List<Vector3>();
        private readonly List<Vector3> _highlighted = new List<Vector3>();
        private readonly List<Matrix4x4> _markerMatrices = new List<Matrix4x4>();
        private Vector2 _gridMin;
        private int _columns;
        private int _rows;
        private MaterialPropertyBlock _tint;
        private MaterialPropertyBlock _markerColour;
        private Mesh _markerMesh;

        private Material _highlightMarker;
        private Material _instancedMarker;

        /// <summary>
        /// The unlit material that draws the ground rings under highlighted instances (none: rings are skipped). A
        /// material without GPU instancing is drawn through an instanced copy.
        /// </summary>
        public Material HighlightMarker
        {
            get => _highlightMarker;
            set
            {
                if (value == _highlightMarker)
                {
                    return;
                }

                _highlightMarker = value;
                if (_instancedMarker != null)
                {
                    Release(_instancedMarker);
                    _instancedMarker = null;
                }

                if (value != null && !value.enableInstancing)
                {
                    _instancedMarker = new Material(value) { name = value.name + " (instanced)", enableInstancing = true };
                }
            }
        }

        /// <summary>How many instances are highlighted now (positions that matched an instance).</summary>
        public int HighlightedCount => _highlighted.Count;

        /// <summary>Small-cover items tinted with their highlighted host (game-art-detail-nature D8).</summary>
        public int HighlightedSmallCover { get; private set; }

        /// <summary>The world positions of the highlighted instances.</summary>
        public IReadOnlyList<Vector3> HighlightedPositions => _highlighted;

        private MaterialPropertyBlock HighlightTint
        {
            get
            {
                if (_tint == null)
                {
                    _tint = new MaterialPropertyBlock();
                    _tint.SetColor(BaseColorId, HighlightColour);
                    _tint.SetColor(ColorId, HighlightColour);
                }

                return _tint;
            }
        }

        /// <summary>Highlights the instances standing at these world positions (replaces any earlier highlight).</summary>
        public void Highlight(IEnumerable<Vector3> worldPositions)
        {
            _highlight.Clear();
            if (worldPositions != null)
            {
                _highlight.AddRange(worldPositions);
            }

            ApplyHighlight();
            _dirty = true;
        }

        public void ClearHighlight() => Highlight(null);

        private void ApplyHighlight()
        {
            _highlighted.Clear();
            HighlightedSmallCover = 0;
            _markerMatrices.Clear();
            if (_cells == null)
            {
                return;
            }

            foreach (var cell in _cells)
            {
                if (cell == null)
                {
                    continue;
                }

                foreach (var list in cell.ByPrototype)
                {
                    for (var i = 0; i < list.Count; i++)
                    {
                        if (list[i].Highlighted)
                        {
                            var instance = list[i];
                            instance.Highlighted = false;
                            list[i] = instance;
                        }
                    }
                }
            }

            foreach (var p in _highlight)
            {
                var cx = Mathf.Clamp((int)((p.x - _gridMin.x) / CellSize), 0, _columns - 1);
                var cz = Mathf.Clamp((int)((p.z - _gridMin.y) / CellSize), 0, _rows - 1);
                var cell = _cells[cz * _columns + cx];
                if (cell == null)
                {
                    continue;
                }

                foreach (var list in cell.ByPrototype)
                {
                    for (var i = 0; i < list.Count; i++)
                    {
                        var instance = list[i];
                        if (instance.IsCover)
                        {
                            // Small cover takes the tint of its highlighted host (game-art-detail-nature D8), no marker.
                            var hx = instance.Host.x - p.x;
                            var hz = instance.Host.y - p.z;
                            if (!instance.Highlighted && hx * hx + hz * hz <= MatchDistance * MatchDistance)
                            {
                                instance.Highlighted = true;
                                list[i] = instance;
                                HighlightedSmallCover++;
                            }

                            continue;
                        }

                        var dx = instance.Position.x - p.x;
                        var dz = instance.Position.z - p.z;
                        if (!instance.Highlighted && dx * dx + dz * dz <= MatchDistance * MatchDistance)
                        {
                            instance.Highlighted = true;
                            list[i] = instance;
                            _highlighted.Add(instance.Position);
                            _markerMatrices.Add(Matrix4x4.Translate(instance.Position + Vector3.up * 0.15f));
                        }
                    }
                }
            }
        }

        private void DrawHighlightMarkers(Bounds bounds)
        {
            if (_markerMatrices.Count == 0 || HighlightMarker == null)
            {
                return;
            }

            _markerMesh ??= RingMesh(1.1f, 1.5f, 24);
            if (_markerColour == null)
            {
                _markerColour = new MaterialPropertyBlock();
                _markerColour.SetColor(BaseColorId, HighlightColour);
            }

            var parameters = new RenderParams(_instancedMarker != null ? _instancedMarker : _highlightMarker)
            {
                worldBounds = bounds,
                shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = false,
                layer = gameObject.layer,
                matProps = _markerColour,
            };

            for (var start = 0; start < _markerMatrices.Count; start += Batch)
            {
                Graphics.RenderMeshInstanced(parameters, _markerMesh, 0, _markerMatrices, Mathf.Min(Batch, _markerMatrices.Count - start), start);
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

            var mesh = new Mesh { name = "Highlight ring", vertices = vertices, triangles = indices };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private void OnDestroy()
        {
            Release(_markerMesh);
            Release(_instancedMarker);
        }

        private static void Release(Object asset)
        {
            if (asset == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(asset);
            }
            else
            {
                DestroyImmediate(asset);
            }
        }
    }
}
