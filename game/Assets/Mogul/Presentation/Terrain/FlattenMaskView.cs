using System.Collections.Generic;
using Mogul.Simulation.Terrain;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mogul.Presentation.Terrain
{
    /// <summary>
    /// The terrain editor's flatten mask (game-play-terrain-editor design §4): the square outline and the band
    /// outline, draped on the current ground. A valid mask has solid outlines; an invalid one has dashed outlines
    /// and diagonal hatching across the square, so colour is not the only signal. It reads only the height field
    /// (no plan), so following the pointer stays cheap. One mesh, rebuilt only when the mask changes.
    /// </summary>
    public sealed class FlattenMaskView : MonoBehaviour
    {
        /// <summary>Valid outline colour: a dark blue that stands out on snow in colour and in greyscale (look check, task 3.3).</summary>
        public static readonly Color ValidColour = new Color(0.08f, 0.2f, 0.45f, 1f);

        /// <summary>Invalid outline colour (the build previews' invalid red).</summary>
        public static readonly Color InvalidColour = new Color32(0xc4, 0x2b, 0x1c, 0xff);

        /// <summary>How far above the ground the ribbons are drawn (m).</summary>
        public const float Lift = 0.1f;

        public const float SquareWidth = 0.45f;
        public const float BandWidth = 0.25f;
        public const float HatchWidth = 0.18f;

        /// <summary>Dash and gap length along an invalid outline (m).</summary>
        public const float DashLength = 1.5f;

        /// <summary>Distance between hatch lines (m, measured along an edge).</summary>
        public const float HatchSpacing = 4f;

        private const float SampleStep = 0.5f;
        private const float HatchStep = 1f;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<int> _indices = new List<int>();
        private readonly List<Vector3> _squarePoints = new List<Vector3>();
        private readonly List<Vector3> _bandPoints = new List<Vector3>();
        private Mesh _mesh;
        private MeshRenderer _renderer;
        private MaterialPropertyBlock _block;
        private (float2 Centre, float Side, float Band, bool Valid, HeightField Field) _shown;
        private bool _hasShown;

        public bool IsValidStyle { get; private set; } = true;

        /// <summary>True when the outlines are dashed (the invalid style).</summary>
        public bool Dashed { get; private set; }

        /// <summary>True when the square is hatched (the invalid style).</summary>
        public bool Hatched { get; private set; }

        public Color Colour { get; private set; } = ValidColour;

        public float2 Centre => _shown.Centre;

        public float Side => _shown.Side;

        public float Band => _shown.Band;

        /// <summary>The square outline's centre-line points, in world space (for tests).</summary>
        public IReadOnlyList<Vector3> SquarePoints => _squarePoints;

        /// <summary>The band outline's centre-line points, in world space (for tests).</summary>
        public IReadOnlyList<Vector3> BandPoints => _bandPoints;

        public int VertexCount => _vertices.Count;

        public bool IsShowing => _renderer != null && gameObject.activeSelf && _renderer.enabled;

        /// <summary>Makes a hidden mask under <paramref name="parent"/>, drawn with <paramref name="material"/> (an unlit colour material).</summary>
        public static FlattenMaskView Create(Transform parent, Material material)
        {
            var go = new GameObject("Flatten mask");
            go.transform.SetParent(parent, false);
            go.transform.position = Vector3.zero;
            go.transform.rotation = Quaternion.identity;
            var view = go.AddComponent<FlattenMaskView>();
            view._mesh = new Mesh { name = "Flatten mask", indexFormat = IndexFormat.UInt32 };
            view._mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = view._mesh;
            view._renderer = go.AddComponent<MeshRenderer>();
            view._renderer.sharedMaterial = material;
            view._renderer.shadowCastingMode = ShadowCastingMode.Off;
            view._renderer.receiveShadows = false;
            view._block = new MaterialPropertyBlock();
            go.SetActive(false);
            return view;
        }

        /// <summary>
        /// Shows the mask: a square of <paramref name="side"/> m at <paramref name="centre"/> with a band of
        /// <paramref name="band"/> m around it, draped on <paramref name="field"/>, in the valid or invalid style.
        /// </summary>
        public void Show(float2 centre, float side, float band, bool valid, HeightField field)
        {
            gameObject.SetActive(true);
            var key = (centre, side, band, valid, field);
            if (_hasShown && key.Equals(_shown))
            {
                return;
            }

            _shown = key;
            _hasShown = true;
            IsValidStyle = valid;
            Dashed = !valid;
            Hatched = !valid;
            Colour = valid ? ValidColour : InvalidColour;
            Rebuild(field);
            _block.SetColor(BaseColorId, Colour);
            _renderer.SetPropertyBlock(_block);
        }

        /// <summary>Redraws the mask on the ground as it is now (after a flatten changed it).</summary>
        public void Redrape(HeightField field)
        {
            if (_hasShown)
            {
                _hasShown = false;
                Show(_shown.Centre, _shown.Side, _shown.Band, _shown.Valid, field);
            }
        }

        public void Hide() => gameObject.SetActive(false);

        private void Rebuild(HeightField field)
        {
            _vertices.Clear();
            _indices.Clear();
            _squarePoints.Clear();
            _bandPoints.Clear();
            var c = _shown.Centre;
            var half = _shown.Side * 0.5f;
            Outline(field, c, half, SquareWidth, Dashed, _squarePoints);
            if (_shown.Band > 0f)
            {
                Outline(field, c, half + _shown.Band, BandWidth, Dashed, _bandPoints);
            }

            if (Hatched)
            {
                Hatch(field, c, half);
            }

            _mesh.Clear();
            _mesh.SetVertices(_vertices);
            _mesh.SetTriangles(_indices, 0);
            _mesh.RecalculateNormals();
            _mesh.RecalculateBounds();
        }

        /// <summary>A square outline of half-size <paramref name="half"/>, sampled every 0.5 m along its edges.</summary>
        private void Outline(HeightField field, float2 c, float half, float width, bool dashed, List<Vector3> points)
        {
            var corners = new[]
            {
                c + new float2(-half, -half), c + new float2(half, -half), c + new float2(half, half), c + new float2(-half, half),
            };
            var along = 0f;
            for (var e = 0; e < 4; e++)
            {
                var a = corners[e];
                var b = corners[(e + 1) % 4];
                var length = math.distance(a, b);
                var steps = math.max(1, (int)math.ceil(length / SampleStep));
                for (var i = 0; i < steps; i++)
                {
                    var p0 = math.lerp(a, b, (float)i / steps);
                    var p1 = math.lerp(a, b, (float)(i + 1) / steps);
                    var w0 = Draped(field, p0);
                    points.Add(w0);
                    var on = !dashed || (int)math.floor((along + length * (i + 0.5f) / steps) / DashLength) % 2 == 0;
                    if (on)
                    {
                        Ribbon(w0, Draped(field, p1), width);
                    }
                }

                along += length;
            }
        }

        /// <summary>Diagonal lines (x + z = constant) across the square, clipped to it.</summary>
        private void Hatch(HeightField field, float2 c, float half)
        {
            var min = c - half;
            var max = c + half;
            for (var k = -2f * half + HatchSpacing * 0.5f; k < 2f * half; k += HatchSpacing)
            {
                // The line u + w = s, with u and w measured from the lower-left corner (each 0 .. 2 half).
                var s = k + 2f * half;
                var start = s <= 2f * half ? new float2(min.x + s, min.y) : new float2(max.x, min.y + (s - 2f * half));
                var end = s <= 2f * half ? new float2(min.x, min.y + s) : new float2(min.x + (s - 2f * half), max.y);
                var length = math.distance(start, end);
                if (length < 0.5f)
                {
                    continue;
                }

                var steps = math.max(1, (int)math.ceil(length / HatchStep));
                for (var i = 0; i < steps; i++)
                {
                    Ribbon(Draped(field, math.lerp(start, end, (float)i / steps)), Draped(field, math.lerp(start, end, (float)(i + 1) / steps)), HatchWidth);
                }
            }
        }

        private static Vector3 Draped(HeightField field, float2 p)
        {
            var x = math.clamp(p.x, 0f, field.WidthMetres);
            var z = math.clamp(p.y, 0f, field.DepthMetres);
            return new Vector3(p.x, MapAltitude.ToWorldY(field.AltitudeAt(x, z)) + Lift, p.y);
        }

        /// <summary>A flat strip from <paramref name="a"/> to <paramref name="b"/>, <paramref name="width"/> m wide.</summary>
        private void Ribbon(Vector3 a, Vector3 b, float width)
        {
            var dir = new Vector3(b.x - a.x, 0f, b.z - a.z);
            if (dir.sqrMagnitude < 1e-8f)
            {
                return;
            }

            var side = new Vector3(-dir.z, 0f, dir.x).normalized * (width * 0.5f);
            var v = _vertices.Count;
            _vertices.Add(a - side);
            _vertices.Add(a + side);
            _vertices.Add(b - side);
            _vertices.Add(b + side);
            _indices.Add(v);
            _indices.Add(v + 1);
            _indices.Add(v + 2);
            _indices.Add(v + 2);
            _indices.Add(v + 1);
            _indices.Add(v + 3);
        }

        private void OnDestroy()
        {
            if (_mesh != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(_mesh);
                }
                else
                {
                    DestroyImmediate(_mesh);
                }
            }
        }
    }
}
