using System.Collections.Generic;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Slopes;
using Mogul.Simulation.Terrain;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mogul.Presentation.Slopes
{
    /// <summary>
    /// Draws the number marker poles of all built slopes (slope-markers, game-play-slope-snow-markers design §5): per
    /// slope id a list of pole and disc matrices with the slope's difficulty colour and number, drawn as two instanced
    /// meshes with <see cref="Graphics.RenderMeshInstanced"/>. No GameObject per pole and no colliders, on the Ignore
    /// Raycast layer, so markers never catch a click or tap.
    /// </summary>
    public sealed class SlopeMarkerView : MonoBehaviour
    {
        /// <summary>Instances per draw call; the per-instance arrays stay well within the constant buffer.</summary>
        public const int Batch = 500;

        /// <summary>How far a pole's foot sinks into the ground, so it never floats on uneven ground (m).</summary>
        public const float Sink = 0.2f;

        /// <summary>
        /// Where the pole ends above the ground (m): just inside the disc's lower rim, since the pole is thicker than the
        /// disc and would otherwise show through the number.
        /// </summary>
        public const float PoleTop = SlopeMarkers.PoleHeight - SlopeMarkers.DiscDiameter * 0.5f + 0.04f;

        private const int IgnoreRaycastLayer = 2;

        /// <summary>One slope's markers.</summary>
        public sealed class MarkerSet
        {
            public int SlopeId;
            public int Number;
            public Color Colour;
            public PisteColour PisteColour;
            public readonly List<Matrix4x4> Poles = new List<Matrix4x4>();
            public readonly List<Matrix4x4> Discs = new List<Matrix4x4>();
        }

        private readonly Dictionary<int, MarkerSet> _sets = new Dictionary<int, MarkerSet>();
        private readonly List<Matrix4x4> _poleMatrices = new List<Matrix4x4>();
        private readonly List<Matrix4x4> _discMatrices = new List<Matrix4x4>();
        private readonly List<Vector4> _colours = new List<Vector4>();
        private readonly List<float> _numbers = new List<float>();
        private Matrix4x4[] _batchMatrices = new Matrix4x4[Batch];
        private Vector4[] _batchColours = new Vector4[Batch];
        private float[] _batchNumbers = new float[Batch];
        private MaterialPropertyBlock _block;
        private bool _dirty;
        private Mesh _pole;
        private Mesh _disc;

        [SerializeField] private Material _material;

        /// <summary>The marker sets drawn, by slope id (for tests).</summary>
        public IReadOnlyDictionary<int, MarkerSet> Sets => _sets;

        public Material Material
        {
            get => _material;
            set => _material = value;
        }

        /// <summary>Draw calls made in the last frame (for tests and profiling).</summary>
        public int LastDrawCalls { get; private set; }

        /// <summary>A view under <paramref name="parent"/> on the Ignore Raycast layer, with the Resources material.</summary>
        public static SlopeMarkerView Create(Transform parent)
        {
            var go = new GameObject("Slope markers") { layer = IgnoreRaycastLayer };
            go.transform.SetParent(parent, false);
            var view = go.AddComponent<SlopeMarkerView>();
            view._material = Resources.Load<Material>(SlopeMarkerDigits.MaterialResource);
            return view;
        }

        /// <summary>
        /// Shows <paramref name="slope"/>'s markers at <paramref name="markers"/> (from <see cref="SlopeMarkers.Place"/>),
        /// in its colour now and with its number (the slope id, "Slope &lt;number&gt;"). Call again when the slope changes.
        /// </summary>
        public void Set(Slope slope, IReadOnlyList<SlopeMarker> markers)
        {
            if (slope == null)
            {
                return;
            }

            if (!_sets.TryGetValue(slope.Id, out var set))
            {
                set = new MarkerSet { SlopeId = slope.Id };
                _sets[slope.Id] = set;
            }

            set.Number = slope.Id;
            set.PisteColour = slope.Colour;
            set.Colour = SlopePreviewView.PisteTint(slope.Colour);
            set.Poles.Clear();
            set.Discs.Clear();
            if (markers != null)
            {
                foreach (var m in markers)
                {
                    var foot = new Vector3(m.Position.x, MapAltitude.ToWorldY(m.Altitude), m.Position.y);
                    var facing = Quaternion.LookRotation(new Vector3(m.Facing.x, 0f, m.Facing.y), Vector3.up);
                    set.Poles.Add(Matrix4x4.TRS(foot - Vector3.up * Sink, facing,
                        new Vector3(SlopeMarkers.PoleDiameter, PoleTop + Sink, SlopeMarkers.PoleDiameter)));
                    set.Discs.Add(Matrix4x4.TRS(foot + Vector3.up * SlopeMarkers.PoleHeight, facing,
                        new Vector3(SlopeMarkers.DiscDiameter, SlopeMarkers.DiscDiameter, SlopeMarkers.DiscThickness)));
                }
            }

            _dirty = true;
        }

        /// <summary>
        /// Gives a slope's markers its colour now (a merged slope's colour follows its way on; game-play-slope-merging).
        /// Nothing happens for a slope without markers or whose colour is unchanged.
        /// </summary>
        public void Recolour(Slope slope)
        {
            if (slope == null || !_sets.TryGetValue(slope.Id, out var set) || set.PisteColour == slope.Colour)
            {
                return;
            }

            set.PisteColour = slope.Colour;
            set.Colour = SlopePreviewView.PisteTint(slope.Colour);
            _dirty = true;
        }

        /// <summary>The colour a slope's markers show (for tests); null without markers.</summary>
        public Mogul.Simulation.Economy.ResortValue.PisteColour? ColourShown(int slopeId) =>
            _sets.TryGetValue(slopeId, out var set) ? set.PisteColour : (Mogul.Simulation.Economy.ResortValue.PisteColour?)null;

        /// <summary>Removes a slope's markers (slope demolition calls this through SlopeNetworkView.Remove).</summary>
        public void Remove(int slopeId)
        {
            if (_sets.Remove(slopeId))
            {
                _dirty = true;
            }
        }

        /// <summary>Removes every slope's markers (a new session).</summary>
        public void Clear()
        {
            _sets.Clear();
            _dirty = true;
        }

        /// <summary>The number of poles drawn over all slopes.</summary>
        public int PoleCount
        {
            get
            {
                var n = 0;
                foreach (var set in _sets.Values)
                {
                    n += set.Poles.Count;
                }

                return n;
            }
        }

        private void LateUpdate() => Draw();

        /// <summary>Submits this frame's instanced draws (every frame from LateUpdate).</summary>
        public void Draw()
        {
            LastDrawCalls = 0;
            if (_material == null)
            {
                return;
            }

            if (_dirty)
            {
                Rebuild();
            }

            if (_poleMatrices.Count == 0)
            {
                return;
            }

            _pole ??= PoleMesh();
            _disc ??= RimmedDiscMesh();
            _pole1 ??= PoleMesh(4);
            _disc1 ??= RimmedDiscMesh(8);
            _block ??= new MaterialPropertyBlock();
            var cam = Camera.main;
            if (cam != null && (_partitioned || (cam.transform.position - _partitionEye).sqrMagnitude > 100f))
            {
                Partition(cam.transform.position);
            }
            else if (cam == null)
            {
                _nearCount = _poleMatrices.Count;
            }

            DrawAll(_pole, _poleMatrices, 0, _nearCount);
            DrawAll(_disc, _discMatrices, 0, _nearCount);
            DrawAll(_pole1, _poleMatrices, _nearCount, _poleMatrices.Count);
            DrawAll(_disc1, _discMatrices, _nearCount, _poleMatrices.Count);
        }

        private void Rebuild()
        {
            _dirty = false;
            _partitioned = true;
            _poleMatrices.Clear();
            _discMatrices.Clear();
            _colours.Clear();
            _numbers.Clear();
            foreach (var set in _sets.Values)
            {
                for (var i = 0; i < set.Poles.Count; i++)
                {
                    _poleMatrices.Add(set.Poles[i]);
                    _discMatrices.Add(set.Discs[i]);
                    _colours.Add(set.Colour.linear);
                    _numbers.Add(SlopeMarkerDigits.Shown(set.Number));
                }
            }
        }

        /// <summary>
        /// Orders the markers near first: within <see cref="Lod1From"/> of the camera they draw the 16-sided plate and
        /// 8-sided pole, beyond it the 8-sided plate and 4-sided pole (design D7). Redone when the camera moved 10 m.
        /// </summary>
        private void Partition(Vector3 eye)
        {
            _partitioned = false;
            _partitionEye = eye;
            var limit = Lod1From * Lod1From;
            var front = 0;
            for (var i = 0; i < _poleMatrices.Count; i++)
            {
                var m = _discMatrices[i];
                if ((new Vector3(m.m03, m.m13, m.m23) - eye).sqrMagnitude > limit)
                {
                    continue;
                }

                (_poleMatrices[front], _poleMatrices[i]) = (_poleMatrices[i], _poleMatrices[front]);
                (_discMatrices[front], _discMatrices[i]) = (_discMatrices[i], _discMatrices[front]);
                (_colours[front], _colours[i]) = (_colours[i], _colours[front]);
                (_numbers[front], _numbers[i]) = (_numbers[i], _numbers[front]);
                front++;
            }

            _nearCount = front;
        }

        /// <summary>Markers farther than this from the camera draw their LOD1 meshes (m).</summary>
        public const float Lod1From = 120f;

        private Mesh _pole1;
        private Mesh _disc1;
        private bool _partitioned = true;
        private Vector3 _partitionEye;
        private int _nearCount;

        private void DrawAll(Mesh mesh, List<Matrix4x4> matrices, int from, int to)
        {
            if (to <= from)
            {
                return;
            }

            var parameters = new RenderParams(_material)
            {
                layer = IgnoreRaycastLayer,
                shadowCastingMode = ShadowCastingMode.On,
                receiveShadows = true,
                matProps = _block,
                worldBounds = new Bounds(Vector3.zero, Vector3.one * 100000f),
            };

            for (var start = from; start < to; start += Batch)
            {
                var count = Mathf.Min(Batch, to - start);
                matrices.CopyTo(start, _batchMatrices, 0, count);
                _colours.CopyTo(start, _batchColours, 0, count);
                _numbers.CopyTo(start, _batchNumbers, 0, count);
                _block.Clear();
                _block.SetTexture(SlopeMarkerDigits.AtlasId, SlopeMarkerDigits.Atlas);
                _block.SetVectorArray(SlopeMarkerDigits.ColourId, _batchColours);
                _block.SetFloatArray(SlopeMarkerDigits.NumberId, _batchNumbers);
                Graphics.RenderMeshInstanced(parameters, mesh, 0, _batchMatrices, count);
                LastDrawCalls++;
            }
        }

        private void OnDestroy()
        {
            Destroy(_pole);
            Destroy(_disc);
            Destroy(_pole1);
            Destroy(_disc1);
        }

        /// <summary>A unit cylinder standing on its foot: radius 0.5, from y 0 to 1, no digits (uv −1).</summary>
        public static Mesh PoleMesh(int segments = 8)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var indices = new List<int>();
            for (var i = 0; i <= segments; i++)
            {
                var a = i / (float)segments * Mathf.PI * 2f;
                var n = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                vertices.Add(n * 0.5f);
                vertices.Add(n * 0.5f + Vector3.up);
                normals.Add(n);
                normals.Add(n);
            }

            for (var i = 0; i < segments; i++)
            {
                var b = i * 2;
                indices.AddRange(new[] { b, b + 1, b + 2, b + 2, b + 1, b + 3 });
            }

            var uvs = new Vector2[vertices.Count];
            for (var i = 0; i < uvs.Length; i++)
            {
                uvs[i] = new Vector2(-1f, -1f);
            }

            var mesh = new Mesh { name = "Slope marker pole" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.uv = uvs;
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// The marker plate (game-art-detail-infrastructure 6.1, design D7): the unit disc of <see cref="DiscMesh"/> with
        /// a white rim (uv −2, the shader's ink colour) standing a little proud of each face from radius 0.43 to 0.5,
        /// and the coloured edge (uv −1). <paramref name="segments"/> 16 at LOD0 (128 triangles), 8 at LOD1.
        /// </summary>
        public static Mesh RimmedDiscMesh(int segments = 16)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var indices = new List<int>();
            const float Inner = 0.43f;
            const float Proud = 0.08f;
            var rimUv = new Vector2(-2f, -2f);
            foreach (var side in new[] { 1f, -1f })
            {
                var normal = new Vector3(0f, 0f, side);
                var centre = vertices.Count;
                vertices.Add(new Vector3(0f, 0f, 0.5f * side));
                normals.Add(normal);
                uvs.Add(new Vector2(0.5f, 0.5f));
                for (var i = 0; i < segments; i++)
                {
                    var a = i / (float)segments * Mathf.PI * 2f;
                    var p = new Vector3(Mathf.Cos(a) * Inner, Mathf.Sin(a) * Inner, 0.5f * side);
                    vertices.Add(p);
                    normals.Add(normal);
                    uvs.Add(new Vector2(0.5f - p.x * side, 0.5f + p.y));
                }

                var rim = vertices.Count;
                for (var i = 0; i < segments; i++)
                {
                    var a = i / (float)segments * Mathf.PI * 2f;
                    var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                    vertices.Add(d * Inner + new Vector3(0f, 0f, (0.5f + Proud) * side));
                    vertices.Add(d * 0.5f + new Vector3(0f, 0f, (0.5f + Proud) * side));
                    normals.Add(normal);
                    normals.Add(normal);
                    uvs.Add(rimUv);
                    uvs.Add(rimUv);
                }

                for (var i = 0; i < segments; i++)
                {
                    var a = centre + 1 + i;
                    var b = centre + 1 + (i + 1) % segments;
                    var r0 = rim + i * 2;
                    var r1 = rim + (i + 1) % segments * 2;
                    if (side > 0f)
                    {
                        indices.AddRange(new[] { centre, a, b, r0, r0 + 1, r1, r1, r0 + 1, r1 + 1 });
                    }
                    else
                    {
                        indices.AddRange(new[] { centre, b, a, r0, r1, r0 + 1, r1, r1 + 1, r0 + 1 });
                    }
                }
            }

            var edge = vertices.Count;
            for (var i = 0; i <= segments; i++)
            {
                var a = i / (float)segments * Mathf.PI * 2f;
                var n = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                vertices.Add(n * 0.5f + new Vector3(0f, 0f, 0.5f + Proud));
                vertices.Add(n * 0.5f - new Vector3(0f, 0f, 0.5f + Proud));
                normals.Add(n);
                normals.Add(n);
                uvs.Add(new Vector2(-1f, -1f));
                uvs.Add(new Vector2(-1f, -1f));
            }

            for (var i = 0; i < segments; i++)
            {
                var b = edge + i * 2;
                indices.AddRange(new[] { b, b + 1, b + 2, b + 1, b + 3, b + 2 });
            }

            var mesh = new Mesh { name = "Slope marker plate (" + segments + ")" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// A unit disc facing ±Z: radius 0.5, 1 thick, centred on the origin. Both faces carry uv 0–1 as the viewer
        /// on that side reads them, so the number reads the right way round from up and down the slope; the rim has
        /// uv −1.
        /// </summary>
        public static Mesh DiscMesh(int segments = 24)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var indices = new List<int>();
            foreach (var side in new[] { 1f, -1f })
            {
                var centre = vertices.Count;
                var normal = new Vector3(0f, 0f, side);
                vertices.Add(new Vector3(0f, 0f, 0.5f * side));
                normals.Add(normal);
                uvs.Add(new Vector2(0.5f, 0.5f));
                for (var i = 0; i < segments; i++)
                {
                    var a = i / (float)segments * Mathf.PI * 2f;
                    var p = new Vector3(Mathf.Cos(a) * 0.5f, Mathf.Sin(a) * 0.5f, 0.5f * side);
                    vertices.Add(p);
                    normals.Add(normal);
                    // Seen from +Z the viewer's right is −X; seen from −Z it is +X.
                    uvs.Add(new Vector2(0.5f - p.x * side, 0.5f + p.y));
                }

                for (var i = 0; i < segments; i++)
                {
                    var a = centre + 1 + i;
                    var b = centre + 1 + (i + 1) % segments;
                    if (side > 0f)
                    {
                        indices.AddRange(new[] { centre, a, b });
                    }
                    else
                    {
                        indices.AddRange(new[] { centre, b, a });
                    }
                }
            }

            var rim = vertices.Count;
            for (var i = 0; i <= segments; i++)
            {
                var a = i / (float)segments * Mathf.PI * 2f;
                var n = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                vertices.Add(n * 0.5f + new Vector3(0f, 0f, 0.5f));
                vertices.Add(n * 0.5f - new Vector3(0f, 0f, 0.5f));
                normals.Add(n);
                normals.Add(n);
                uvs.Add(new Vector2(-1f, -1f));
                uvs.Add(new Vector2(-1f, -1f));
            }

            for (var i = 0; i < segments; i++)
            {
                var b = rim + i * 2;
                indices.AddRange(new[] { b, b + 1, b + 2, b + 1, b + 3, b + 2 });
            }

            var mesh = new Mesh { name = "Slope marker disc" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
