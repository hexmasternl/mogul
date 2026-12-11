using System.Collections.Generic;
using Mogul.Simulation.Viewing;
using Unity.Mathematics;
using UnityEngine;

namespace Mogul.Presentation.Overlays
{
    /// <summary>
    /// The one terrain tint shared by the steepness, snow depth, guest density and locked areas overlays (game-ui-map-overlays
    /// design §2). The terrain material's snow function (<c>MogulSnow.hlsl</c>, <c>MogulOverlayTint</c>) samples an
    /// <c>R8</c> class texture over the map and an 8-entry palette, blends the class colour at its opacity, stripes hatched
    /// classes and draws a thin line where classes meet. Each overlay only writes class indices into an
    /// <see cref="OverlayClassGrid"/>; <see cref="Upload"/> copies the dirty rows into the texture.
    /// <para>
    /// The pass is gated by the global <c>_MogulOverlayOn</c> flag rather than a shader keyword: a keyword would need a
    /// Terrain.shadergraph keyword and double its variants, and the flag is a uniform branch, so with no tint on the
    /// terrain pays one compare.
    /// </para>
    /// </summary>
    public sealed class TerrainOverlayRenderer
    {
        public static readonly int OnId = Shader.PropertyToID("_MogulOverlayOn");
        public static readonly int ClassesId = Shader.PropertyToID("_MogulOverlayClasses");
        public static readonly int BoundsId = Shader.PropertyToID("_MogulOverlayBounds");
        public static readonly int CellsId = Shader.PropertyToID("_MogulOverlayCells");
        public static readonly int PaletteId = Shader.PropertyToID("_MogulOverlayPalette");
        public static readonly int StyleId = Shader.PropertyToID("_MogulOverlayStyle");
        public static readonly int OutlineId = Shader.PropertyToID("_MogulOverlayOutline");

        /// <summary>The opacity a band's tint gets when its colour carries none (design §2: ~35 %).</summary>
        public const float DefaultOpacity = 0.35f;

        /// <summary>World metres between two hatch stripes.</summary>
        public const float HatchPeriod = 6f;

        private readonly Vector4[] _palette = new Vector4[OverlayClassGrid.MaxClasses];
        private readonly Vector4[] _style = new Vector4[OverlayClassGrid.MaxClasses];
        private Texture2D _texture;
        private OverlayClassGrid _grid;

        /// <summary>Whether the tint is on (the global flag is 1).</summary>
        public bool IsOn { get; private set; }

        /// <summary>The grid shown now, or null.</summary>
        public OverlayClassGrid Grid => _grid;

        public Texture2D Texture => _texture;

        /// <summary>Uploads since the grid was shown (full and partial), for tests and the Profiler notes.</summary>
        public int Uploads { get; private set; }

        /// <summary>The colour of the line drawn where two classes meet (token <c>ink</c>).</summary>
        public Color Outline { get; set; } = new Color32(0x0d, 0x2a, 0x4a, 0xff);

        /// <summary>Starts drawing <paramref name="grid"/> with <paramref name="bands"/> (class k = band k−1).</summary>
        public void Show(OverlayClassGrid grid, IReadOnlyList<OverlayBand> bands, bool night)
        {
            _grid = grid;
            if (_texture == null || _texture.width != grid.CellsX || _texture.height != grid.CellsZ)
            {
                Release();
                _texture = new Texture2D(grid.CellsX, grid.CellsZ, TextureFormat.R8, false, true)
                {
                    name = "Map overlay classes",
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.DontSave,
                };
            }

            SetPalette(bands, night);
            grid.MarkAllDirty();
            Upload();
            Shader.SetGlobalTexture(ClassesId, _texture);
            Shader.SetGlobalVector(BoundsId, new Vector4(grid.Origin.x, grid.Origin.y, grid.SizeMetres.x, grid.SizeMetres.y));
            Shader.SetGlobalVector(CellsId, new Vector4(grid.CellsX, grid.CellsZ, 1f / grid.CellsX, 1f / grid.CellsZ));
            Shader.SetGlobalColor(OutlineId, Outline);
            Shader.SetGlobalFloat(OnId, 1f);
            IsOn = true;
        }

        /// <summary>Switches the palette (theme change) without touching the classes.</summary>
        public void SetPalette(IReadOnlyList<OverlayBand> bands, bool night)
        {
            for (var k = 0; k < OverlayClassGrid.MaxClasses; k++)
            {
                var band = k - 1;
                if (bands == null || band < 0 || band >= bands.Count)
                {
                    _palette[k] = Vector4.zero;
                    _style[k] = Vector4.zero;
                    continue;
                }

                var tint = bands[band].Tint(night);
                _palette[k] = new Vector4(tint.x, tint.y, tint.z, tint.w > 0f ? tint.w : DefaultOpacity);
                _style[k] = new Vector4(bands[band].Hatch ? 1f : 0f, 0f, 0f, 0f);
            }

            Shader.SetGlobalVectorArray(PaletteId, _palette);
            Shader.SetGlobalVectorArray(StyleId, _style);
        }

        /// <summary>The palette entry of class <paramref name="k"/> (RGB and opacity).</summary>
        public Vector4 PaletteOf(int k) => _palette[k];

        /// <summary>Whether class <paramref name="k"/> is hatched.</summary>
        public bool IsHatched(int k) => _style[k].x > 0.5f;

        /// <summary>Copies the grid's dirty cells into the texture; nothing happens when no cell changed.</summary>
        public void Upload()
        {
            if (_grid == null || _texture == null)
            {
                return;
            }

            var dirty = _grid.TakeDirty();
            if (dirty.IsEmpty)
            {
                return;
            }

            // The texture keeps its CPU copy; only the dirty rows are written into it. Unity has no sub-rectangle upload for
            // a Texture2D, so Apply sends the whole texture (512 × 512 bytes, 2048 × 2048 for the 2 m roads grid), and only
            // when something changed. Rows are block-copied: the roads grid's full upload is 4 MiB.
            var pixels = _texture.GetPixelData<byte>(0);
            var width = _grid.CellsX;
            for (var z = dirty.ZMin; z < dirty.ZMax; z++)
            {
                var at = z * width + dirty.XMin;
                Unity.Collections.NativeArray<byte>.Copy(_grid.Classes, at, pixels, at, dirty.Width);
            }

            _texture.Apply(false, false);
            Uploads++;
        }

        /// <summary>Turns the tint off: the global flag goes to 0, so the terrain is drawn as without overlays.</summary>
        public void Hide()
        {
            Shader.SetGlobalFloat(OnId, 0f);
            IsOn = false;
            _grid = null;
        }

        /// <summary>
        /// The colour the terrain shader gives a ground point of colour <paramref name="ground"/> (without the class-edge
        /// line): the CPU mirror of <c>MogulOverlayTint</c>, for tests.
        /// </summary>
        public Color TintAt(float2 world, Color ground)
        {
            if (!IsOn || _grid == null)
            {
                return ground;
            }

            var k = _grid.ClassAt(world);
            if (k == 0)
            {
                return ground;
            }

            var p = _palette[k];
            var a = p.w;
            if (IsHatched(k))
            {
                a = Hatch(world, a);
            }

            return Color.Lerp(ground, new Color(p.x, p.y, p.z, 1f), a);
        }

        /// <summary>Hatching: diagonal stripes, stronger on the stripe and fainter between (mirrors the shader).</summary>
        public static float Hatch(float2 world, float opacity)
        {
            var s = math.frac((world.x + world.y) / HatchPeriod);
            return s < 0.35f ? math.min(1f, opacity * 2.2f) : opacity * 0.6f;
        }

        public void Release()
        {
            if (_texture != null)
            {
                if (Application.isPlaying)
                {
                    Object.Destroy(_texture);
                }
                else
                {
                    Object.DestroyImmediate(_texture);
                }

                _texture = null;
            }
        }

        /// <summary>Turns the tint off and frees the texture.</summary>
        public void Dispose()
        {
            Hide();
            Release();
        }
    }
}
