using System.Collections.Generic;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Terrain;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mogul.Presentation.Buildings
{
    /// <summary>
    /// The accommodation build preview (game-play-build-appartments design §3; lodging since game-play-chalets-guesthouses-hostels): one instance of the design's prefab
    /// with its colliders off and kept out of <see cref="ApartmentView.All"/>, placed from each check result.
    /// When the spot is invalid every renderer is tinted with the invalid colour through a property block; when it
    /// is valid a ring marks each tree the build would remove. Never part of the world; <see cref="Dispose"/>
    /// removes it.
    /// </summary>
    public sealed class ApartmentPreview : MonoBehaviour
    {
        /// <summary>The <c>--color-invalid</c> token (light theme, mogul-tokens.uss).</summary>
        public static readonly Color InvalidColour = new Color(0xc4 / 255f, 0x2b / 255f, 0x1c / 255f, 1f);

        /// <summary>The ring colour for a tree that would be removed (as the tow-lift preview's cleared trees).</summary>
        public static readonly Color TreeMarkColour = new Color(0.95f, 0.66f, 0.12f, 1f);

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private readonly List<GameObject> _marks = new List<GameObject>();
        private Renderer[] _renderers;
        private MaterialPropertyBlock _tint;
        private Material _marker;
        private Mesh _ring;

        /// <summary>The apartment model; null for a lodging preview.</summary>
        public ApartmentView View { get; private set; }

        /// <summary>The chalet, guesthouse or hostel model; null for an apartment preview.</summary>
        public Lodging.LodgingModelView LodgingView { get; private set; }

        /// <summary>The hotel model; null for an apartment or lodging preview (game-play-hotel-build-tool design D5).</summary>
        public Hotels.HotelView HotelView { get; private set; }

        /// <summary>The model shown, whichever catalogue it comes from.</summary>
        public Transform Model => View != null ? View.transform : LodgingView != null ? LodgingView.transform : HotelView != null ? HotelView.transform : null;

        public string DesignId => View != null ? View.DesignId : LodgingView != null ? LodgingView.DesignId : HotelView != null ? HotelView.Layout.DesignId : null;

        /// <summary>The hotel issue of the last hotel result shown.</summary>
        public Simulation.Accommodation.Hotels.HotelPlacementIssue HotelIssue { get; private set; }

        public bool IsValid { get; private set; } = true;

        /// <summary>The issue of the last result shown.</summary>
        public PlacementIssue Issue { get; private set; }

        public float2 Centre { get; private set; }

        public float YawDegrees { get; private set; }

        /// <summary>How many tree marks are showing.</summary>
        public int MarkedTrees { get; private set; }

        /// <summary>
        /// Makes a hidden preview of <paramref name="designId"/> under <paramref name="parent"/>; <paramref name="marker"/>
        /// (an unlit colour material, may be null) draws the tree rings.
        /// </summary>
        public static ApartmentPreview Create(Transform parent, ApartmentPrefabSet set, string designId, Material marker)
        {
            var prefab = set != null ? set.Get(designId) : null;
            if (prefab == null)
            {
                throw new System.ArgumentException($"No prefab for apartment design '{designId}'.", nameof(designId));
            }

            var preview = NewPreview(parent, "Apartment preview", marker);
            preview.View = Instantiate(prefab, preview.transform);
            preview.View.name = designId;
            preview.View.MarkAsPreview();
            return preview.Finish();
        }

        /// <summary>
        /// The same preview for a chalet, guesthouse or hostel (game-play-chalets-guesthouses-hostels task 4.2): the
        /// design's lodging prefab, standing on the poles of each lodging placement check.
        /// </summary>
        public static ApartmentPreview CreateLodging(Transform parent, Lodging.LodgingPrefabSet set, string designId, Material marker)
        {
            var prefab = set != null ? set.Get(designId) : null;
            if (prefab == null)
            {
                throw new System.ArgumentException($"No prefab for lodging design '{designId}'.", nameof(designId));
            }

            var preview = NewPreview(parent, "Lodging preview", marker);
            preview.LodgingView = Instantiate(prefab, preview.transform);
            preview.LodgingView.name = designId;
            preview.LodgingView.MarkAsPreview();
            return preview.Finish();
        }

        /// <summary>
        /// The preview of a hotel (game-play-hotel-build-tool design D5): a <see cref="Hotels.HotelView"/> assembled from
        /// <paramref name="kit"/> in <paramref name="layout"/>, placed with its floor and plinth from each hotel check and
        /// re-assembled on a layout change. Without a kit (edit-mode tests) it has no meshes.
        /// </summary>
        public static ApartmentPreview CreateHotel(Transform parent, Hotels.HotelKitSet kit, in Simulation.Accommodation.Hotels.HotelLayout layout,
            Material marker)
        {
            var preview = NewPreview(parent, "Hotel preview", marker);
            var go = new GameObject(layout.DesignId);
            go.transform.SetParent(preview.transform, false);
            preview.HotelView = go.AddComponent<Hotels.HotelView>();
            preview.HotelView.Configure(kit, layout);
            return preview.Finish();
        }

        /// <summary>A new hotel layout (shape or sections): the model is assembled again; the next <see cref="ShowHotel"/> places it.</summary>
        public void SetHotelLayout(in Simulation.Accommodation.Hotels.HotelLayout layout)
        {
            if (HotelView != null && !HotelView.Layout.Equals(layout))
            {
                HotelView.SetLayout(layout);
                _renderers = GetComponentsInChildren<Renderer>(true);
            }
        }

        /// <summary>
        /// Shows a hotel check at its entrance <paramref name="position"/> and <paramref name="yawDegrees"/>: the hotel on its
        /// floor and plinth (hidden outside the map), the invalid tint, and the tree rings when valid.
        /// </summary>
        public void ShowHotel(in Simulation.Accommodation.Hotels.HotelPlacementResult result, float2 position, float yawDegrees, HeightField field, MapProfile profile,
            Simulation.Terrain.Generation.IMapRegions regions, TreeGridIndex trees)
        {
            Centre = position;
            YawDegrees = yawDegrees;
            IsValid = result.IsValid;
            HotelIssue = result.Issue;
            if (result.Issue == Simulation.Accommodation.Hotels.HotelPlacementIssue.OutsideMap)
            {
                HotelView.gameObject.SetActive(false);
            }
            else
            {
                HotelView.gameObject.SetActive(true);
                if (field != null)
                {
                    HotelView.Place(field, profile, regions, position, yawDegrees); // floor at the highest ground, plinth below
                }

                _renderers = GetComponentsInChildren<Renderer>(true);
                foreach (var renderer in _renderers)
                {
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                }
            }

            gameObject.SetActive(true);
            ApplyTint(!result.IsValid);
            MarkTrees(result.IsValid ? result.Trees : null, field, profile, trees);
        }

        private static ApartmentPreview NewPreview(Transform parent, string name, Material marker)
        {
            var go = new GameObject(name);
            go.SetActive(false); // so the view is marked as a preview before it is ever enabled
            go.transform.SetParent(parent, false);
            var preview = go.AddComponent<ApartmentPreview>();
            preview._marker = marker;
            return preview;
        }

        private ApartmentPreview Finish()
        {
            var go = gameObject;
            var preview = this;
            foreach (var collider in go.GetComponentsInChildren<Collider>(true))
            {
                collider.enabled = false;
            }

            preview._renderers = go.GetComponentsInChildren<Renderer>(true);
            foreach (var renderer in preview._renderers)
            {
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }

            preview._tint = new MaterialPropertyBlock();
            return preview;
        }

        /// <summary>
        /// Shows a check result at <paramref name="centre"/> and <paramref name="yawDegrees"/>: the apartment on its
        /// floor and poles (hidden when the spot is outside the map), the invalid tint, and the tree rings when valid.
        /// </summary>
        public void Show(in ApartmentPlacementResult result, float2 centre, float yawDegrees, HeightField field, MapProfile profile, TreeGridIndex trees)
        {
            Centre = centre;
            YawDegrees = yawDegrees;
            IsValid = result.IsValid;
            Issue = result.Issue;
            if (result.Issue == PlacementIssue.OutsideMap)
            {
                Model.gameObject.SetActive(false);
            }
            else
            {
                Model.gameObject.SetActive(true);
                if (View != null)
                {
                    View.PlaceAt(profile, centre, yawDegrees, result.FloorAltitude, result.Poles);
                }
                else
                {
                    LodgingView.PlaceAt(profile, centre, yawDegrees, result.FloorAltitude, result.Poles);
                }

                _renderers = GetComponentsInChildren<Renderer>(true); // the poles are rebuilt
            }

            gameObject.SetActive(true);
            ApplyTint(!result.IsValid);
            MarkTrees(result.IsValid ? result.Trees : null, field, profile, trees);
        }

        public void SetVisible(bool visible) => gameObject.SetActive(visible);

        /// <summary>True when any renderer carries the invalid tint.</summary>
        public bool IsTinted
        {
            get
            {
                foreach (var renderer in _renderers)
                {
                    if (renderer != null && renderer.HasPropertyBlock())
                    {
                        renderer.GetPropertyBlock(_tint);
                        if (_tint.GetColor(BaseColorId) == InvalidColour)
                        {
                            return true;
                        }
                    }
                }

                return false;
            }
        }

        private void ApplyTint(bool invalid)
        {
            foreach (var renderer in _renderers)
            {
                if (renderer == null || _marks.Contains(renderer.gameObject))
                {
                    continue;
                }

                if (invalid)
                {
                    _tint.Clear();
                    _tint.SetColor(BaseColorId, InvalidColour);
                    renderer.SetPropertyBlock(_tint);
                }
                else
                {
                    renderer.SetPropertyBlock(null);
                }
            }
        }

        private void MarkTrees(int[] indices, HeightField field, MapProfile profile, TreeGridIndex trees)
        {
            var count = indices != null && trees != null && field != null ? indices.Length : 0;
            MarkedTrees = count;
            if (_marker == null)
            {
                return;
            }

            while (_marks.Count < count)
            {
                _marks.Add(NewMark());
            }

            for (var i = 0; i < _marks.Count; i++)
            {
                var show = i < count;
                _marks[i].SetActive(show);
                if (show)
                {
                    var p = trees.Position(indices[i]);
                    _marks[i].transform.position = new Vector3(p.x, profile.ToWorldY(field.AltitudeAt(p.x, p.y)) + 0.15f, p.y);
                }
            }
        }

        private GameObject NewMark()
        {
            _ring ??= RingMesh(1.1f, 1.5f, 24);
            var go = new GameObject("Removed tree");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = _ring;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = _marker;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColorId, TreeMarkColour);
            renderer.SetPropertyBlock(block);
            return go;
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

            var mesh = new Mesh { name = "Removed tree ring", vertices = vertices, triangles = indices };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public void Dispose()
        {
            if (this == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(gameObject);
            }
            else
            {
                DestroyImmediate(gameObject); // edit-mode tests
            }
        }

        private void OnDestroy()
        {
            if (_ring != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(_ring);
                }
                else
                {
                    DestroyImmediate(_ring);
                }
            }
        }
    }
}
