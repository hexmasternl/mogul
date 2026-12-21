using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Editing;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mogul.Presentation.Terrain
{
    /// <summary>
    /// The pinned flatten's preview (game-play-terrain-editor design §4): a mesh over the plan's rectangle built
    /// from the planned heights, raised 0.05 m, in a translucent "graded" material. It never touches the height
    /// field, the terrain tiles or the cover; hiding or disposing it leaves the world as it was.
    /// </summary>
    public sealed class FlattenPreview : MonoBehaviour
    {
        /// <summary>How far above the planned ground the preview is drawn (m).</summary>
        public const float Raise = 0.05f;

        /// <summary>The graded-ground tint (earth brown, translucent).</summary>
        public static readonly Color GradedColour = new Color(0.56f, 0.43f, 0.30f, 0.45f);

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private Mesh _mesh;
        private MeshRenderer _renderer;
        private Vector3[] _vertices = new Vector3[0];
        private int[] _indices = new int[0];

        /// <summary>The plan on show (null when hidden).</summary>
        public FlattenPlan Plan { get; private set; }

        public int VertexCount => _mesh != null ? _mesh.vertexCount : 0;

        public bool IsShowing => gameObject.activeSelf && Plan != null;

        /// <summary>Makes a hidden preview under <paramref name="parent"/>, drawn with <paramref name="material"/> (a transparent unlit material).</summary>
        public static FlattenPreview Create(Transform parent, Material material)
        {
            var go = new GameObject("Flatten preview");
            go.transform.SetParent(parent, false);
            go.transform.position = Vector3.zero;
            go.transform.rotation = Quaternion.identity;
            var preview = go.AddComponent<FlattenPreview>();
            preview._mesh = new Mesh { name = "Flatten preview" };
            preview._mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = preview._mesh;
            preview._renderer = go.AddComponent<MeshRenderer>();
            preview._renderer.sharedMaterial = material;
            preview._renderer.shadowCastingMode = ShadowCastingMode.Off;
            preview._renderer.receiveShadows = false;
            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColorId, GradedColour);
            preview._renderer.SetPropertyBlock(block);
            go.SetActive(false);
            return preview;
        }

        /// <summary>Shows <paramref name="plan"/>'s new ground.</summary>
        public void Show(FlattenPlan plan, MapProfile profile)
        {
            Plan = plan;
            var region = plan.Region;
            var w = region.Width;
            var h = region.Height;
            if (w < 2 || h < 2)
            {
                Hide();
                return;
            }

            var count = w * h;
            if (_vertices.Length != count)
            {
                _vertices = new Vector3[count];
            }

            for (var z = 0; z < h; z++)
            {
                for (var x = 0; x < w; x++)
                {
                    var gx = region.XMin + x;
                    var gz = region.YMin + z;
                    _vertices[z * w + x] = new Vector3(gx * plan.Spacing, profile.ToWorldY(plan.Heights[z * w + x]) + Raise, gz * plan.Spacing);
                }
            }

            var quads = (w - 1) * (h - 1);
            if (_indices.Length != quads * 6)
            {
                _indices = new int[quads * 6];
                var k = 0;
                for (var z = 0; z < h - 1; z++)
                {
                    for (var x = 0; x < w - 1; x++)
                    {
                        var i = z * w + x;
                        _indices[k++] = i;
                        _indices[k++] = i + w;
                        _indices[k++] = i + 1;
                        _indices[k++] = i + 1;
                        _indices[k++] = i + w;
                        _indices[k++] = i + w + 1;
                    }
                }
            }

            _mesh.Clear();
            _mesh.vertices = _vertices;
            _mesh.triangles = _indices;
            _mesh.RecalculateNormals();
            _mesh.RecalculateBounds();
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            Plan = null;
            gameObject.SetActive(false);
        }

        public void Dispose()
        {
            if (this != null)
            {
                Destroy(gameObject);
            }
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
