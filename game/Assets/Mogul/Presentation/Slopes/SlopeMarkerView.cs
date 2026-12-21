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
        public void Set(Slope slope, IReadOnlyList<SlopeMarker> markers, MapProfile profile)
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
                    var foot = new Vector3(m.Position.x, profile.ToWorldY(m.Altitude), m.Position.y);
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

            _block ??= new MaterialPropertyBlock();
            DrawSigns();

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
            RebuildSigns();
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

        private void DrawAll(Mesh mesh, List<Matrix4x4> matrices, int from, int to) => DrawAll(mesh, matrices, _colours, _numbers, from, to);

        private void DrawAll(Mesh mesh, List<Matrix4x4> matrices, List<Vector4> colours, List<float> numbers, int from, int to)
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
                colours.CopyTo(start, _batchColours, 0, count);
                numbers.CopyTo(start, _batchNumbers, 0, count);
                _block.Clear();
                _block.SetTexture(SlopeMarkerDigits.AtlasId, SlopeMarkerDigits.Atlas);
                _block.SetVectorArray(SlopeMarkerDigits.ColourId, _batchColours);
                _block.SetFloatArray(SlopeMarkerDigits.NumberId, _batchNumbers);
                Graphics.RenderMeshInstanced(parameters, mesh, 0, _batchMatrices, count);
                LastDrawCalls++;
            }
        }

        // --- direction signs (game-art-detail-infrastructure 6.3, design D8) -----------------------------------------

        /// <summary>Board size (m): wide enough for a number square and an arrow, one board per slope.</summary>
        public static readonly Vector3 BoardSize = new Vector3(0.9f, 0.22f, 0.04f);

        /// <summary>Height of the top board's centre over the ground, and the step down per board (m).</summary>
        public const float TopBoardHeight = 2.1f;
        public const float BoardStep = 0.26f;

        /// <summary>The galvanised grey of the sign posts.</summary>
        public static readonly Color PostColour = new Color(0.62f, 0.65f, 0.68f);

        private SlopeNetwork _network;
        private HeightField _field;
        private MapProfile _profile;
        private readonly List<SlopeSign> _signs = new List<SlopeSign>();
        private readonly List<Matrix4x4> _signPosts = new List<Matrix4x4>();
        private readonly List<Matrix4x4> _signBoards = new List<Matrix4x4>();
        private readonly List<Matrix4x4> _signArrows = new List<Matrix4x4>();
        private readonly List<Vector4> _postColours = new List<Vector4>();
        private readonly List<float> _postNumbers = new List<float>();
        private readonly List<Vector4> _boardColours = new List<Vector4>();
        private readonly List<float> _boardNumbers = new List<float>();
        private readonly List<Vector4> _arrowColours = new List<Vector4>();
        private readonly List<float> _arrowNumbers = new List<float>();
        private Mesh _board;
        private Mesh _arrow;

        /// <summary>The direction signs shown (derived from the network on every refresh; never saved).</summary>
        public IReadOnlyList<SlopeSign> Signs => _signs;

        /// <summary>
        /// The network and ground the direction signs come from. The signs are derived again on the markers' refresh
        /// triggers (a slope's markers set, recoloured or removed, a new session), so they follow difficulty, ground,
        /// load and removal like the markers.
        /// </summary>
        public void BindNetwork(SlopeNetwork network, HeightField field, MapProfile profile)
        {
            if (_network != network || _field != field || _profile != profile)
            {
                _network = network;
                _field = field;
                _profile = profile;
                _dirty = true;
            }
        }

        private void RebuildSigns()
        {
            _signs.Clear();
            _signPosts.Clear();
            _signBoards.Clear();
            _signArrows.Clear();
            _postColours.Clear();
            _postNumbers.Clear();
            _boardColours.Clear();
            _boardNumbers.Clear();
            _arrowColours.Clear();
            _arrowNumbers.Clear();
            if (_network == null || _sets.Count == 0)
            {
                return;
            }

            _signs.AddRange(SlopeSigns.Place(_network, _field));
            foreach (var sign in _signs)
            {
                var foot = new Vector3(sign.Position.x, _profile.ToWorldY(sign.Altitude), sign.Position.y);
                var facing = Quaternion.LookRotation(new Vector3(sign.Facing.x, 0f, sign.Facing.y), Vector3.up);
                var top = TopBoardHeight + BoardSize.y * 0.5f + 0.05f;
                _signPosts.Add(Matrix4x4.TRS(foot - Vector3.up * Sink, facing, new Vector3(0.08f, top + Sink, 0.08f)));
                _postColours.Add(PostColour.linear);
                _postNumbers.Add(-1f);
                for (var k = 0; k < sign.Boards.Count; k++)
                {
                    var board = sign.Boards[k];
                    var colour = (Vector4)SlopePreviewView.PisteTint(board.Colour).linear;
                    var at = foot + Vector3.up * (TopBoardHeight - k * BoardStep) + facing * new Vector3(0f, 0f, 0.06f);
                    var m = Matrix4x4.TRS(at, facing, Vector3.one);
                    _signBoards.Add(m);
                    _boardColours.Add(colour);
                    _boardNumbers.Add(SlopeMarkerDigits.Shown(board.Number));
                    // The arrow on the viewer's right half: up turned clockwise by the board's eighths.
                    var a = board.Arrow * Mathf.PI / 4f;
                    var up = new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0f);
                    _signArrows.Add(m * Matrix4x4.TRS(new Vector3(-0.22f, 0f, BoardSize.z * 0.5f + 0.004f),
                        Quaternion.LookRotation(Vector3.forward, up), Vector3.one));
                    _arrowColours.Add(colour);
                    _arrowNumbers.Add(-1f);
                }
            }
        }

        private void DrawSigns()
        {
            if (_signPosts.Count == 0)
            {
                return;
            }

            _pole ??= PoleMesh();
            _board ??= SignBoardMesh();
            _arrow ??= ArrowMesh();
            DrawAll(_pole, _signPosts, _postColours, _postNumbers, 0, _signPosts.Count);
            DrawAll(_board, _signBoards, _boardColours, _boardNumbers, 0, _signBoards.Count);
            DrawAll(_arrow, _signArrows, _arrowColours, _arrowNumbers, 0, _signArrows.Count);
        }

        /// <summary>
        /// A direction board of <see cref="BoardSize"/> centred on the origin, its front facing +Z: a number square on
        /// the viewer's left (uv 0–1 as the viewer reads it, so the digit shader writes the slope's number), the rest
        /// of the front, the back and the edges in the board colour (uv −1), and a white edge band on the front (uv −2).
        /// </summary>
        public static Mesh SignBoardMesh()
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var indices = new List<int>();
            var h = BoardSize * 0.5f;
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
            {
                var i = vertices.Count;
                vertices.AddRange(new[] { a, b, c, d });
                normals.AddRange(new[] { n, n, n, n });
                uvs.AddRange(new[] { ua, ub, uc, ud });
                indices.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }

            var plain = new Vector2(-1f, -1f);
            var ink = new Vector2(-2f, -2f);
            var f = Vector3.forward;
            // Front, seen from +Z (the viewer's right is −X). Number square at x from h.x − 2h.y to h.x (viewer's left).
            var sq = h.x - 2f * h.y;
            Quad(new Vector3(h.x, -h.y, h.z), new Vector3(h.x, h.y, h.z), new Vector3(sq, h.y, h.z), new Vector3(sq, -h.y, h.z), f,
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f));
            Quad(new Vector3(sq, -h.y, h.z), new Vector3(sq, h.y, h.z), new Vector3(-h.x, h.y, h.z), new Vector3(-h.x, -h.y, h.z), f,
                plain, plain, plain, plain);
            // A thin white band along the top and bottom of the front, a little proud (the layered look).
            foreach (var y in new[] { h.y, -h.y + 0.02f })
            {
                Quad(new Vector3(h.x, y - 0.02f, h.z + 0.002f), new Vector3(h.x, y, h.z + 0.002f), new Vector3(-h.x, y, h.z + 0.002f),
                    new Vector3(-h.x, y - 0.02f, h.z + 0.002f), f, ink, ink, ink, ink);
            }

            // Back and edges.
            Quad(new Vector3(-h.x, -h.y, -h.z), new Vector3(-h.x, h.y, -h.z), new Vector3(h.x, h.y, -h.z), new Vector3(h.x, -h.y, -h.z), Vector3.back,
                plain, plain, plain, plain);
            Quad(new Vector3(-h.x, h.y, -h.z), new Vector3(-h.x, h.y, h.z), new Vector3(h.x, h.y, h.z), new Vector3(h.x, h.y, -h.z), Vector3.up,
                plain, plain, plain, plain);
            Quad(new Vector3(-h.x, -h.y, h.z), new Vector3(-h.x, -h.y, -h.z), new Vector3(h.x, -h.y, -h.z), new Vector3(h.x, -h.y, h.z), Vector3.down,
                plain, plain, plain, plain);
            Quad(new Vector3(h.x, -h.y, -h.z), new Vector3(h.x, h.y, -h.z), new Vector3(h.x, h.y, h.z), new Vector3(h.x, -h.y, h.z), Vector3.right,
                plain, plain, plain, plain);
            Quad(new Vector3(-h.x, -h.y, h.z), new Vector3(-h.x, h.y, h.z), new Vector3(-h.x, h.y, -h.z), new Vector3(-h.x, -h.y, -h.z), Vector3.left,
                plain, plain, plain, plain);
            var mesh = new Mesh { name = "Slope direction board" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>A flat white arrow (uv −2) pointing +Y, 0.16 m long, facing +Z.</summary>
        public static Mesh ArrowMesh()
        {
            var ink = new Vector2(-2f, -2f);
            var v = new[]
            {
                new Vector3(-0.02f, -0.08f, 0f), new Vector3(-0.02f, 0.01f, 0f), new Vector3(0.02f, 0.01f, 0f), new Vector3(0.02f, -0.08f, 0f),
                new Vector3(-0.055f, 0.01f, 0f), new Vector3(0f, 0.08f, 0f), new Vector3(0.055f, 0.01f, 0f),
            };
            var mesh = new Mesh { name = "Slope direction arrow" };
            mesh.SetVertices(v);
            mesh.SetNormals(new List<Vector3>(System.Linq.Enumerable.Repeat(Vector3.forward, v.Length)));
            mesh.SetUVs(0, new List<Vector2>(System.Linq.Enumerable.Repeat(ink, v.Length)));
            mesh.SetTriangles(new[] { 0, 3, 2, 0, 2, 1, 4, 6, 5 }, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private void OnDestroy()
        {
            Destroy(_pole);
            Destroy(_disc);
            Destroy(_pole1);
            Destroy(_disc1);
            Destroy(_board);
            Destroy(_arrow);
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
