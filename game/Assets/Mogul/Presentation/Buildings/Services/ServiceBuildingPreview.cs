using System.Collections.Generic;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Services;
using Mogul.Simulation.Terrain;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mogul.Presentation.Buildings.Services
{
    /// <summary>
    /// The service building build preview (design §6): one instance of the design's prefab with its vehicles at
    /// their parking spots, colliders off, kept out of <see cref="ServiceBuildingView.All"/> and the building snow
    /// views, placed from each check result on its floor and plinth. When the spot is invalid every renderer is tinted
    /// with the invalid colour through a property block; when it is valid a ring marks each tree the build would
    /// remove (as <see cref="ApartmentPreview"/>). Never part of the world; <see cref="Dispose"/> removes it.
    /// </summary>
    public sealed class ServiceBuildingPreview : MonoBehaviour
    {
        /// <summary>The <c>--color-invalid</c> token (light theme, mogul-tokens.uss), as the apartment preview.</summary>
        public static readonly Color InvalidColour = ApartmentPreview.InvalidColour;

        public static readonly Color TreeMarkColour = ApartmentPreview.TreeMarkColour;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private readonly List<GameObject> _marks = new List<GameObject>();
        private Renderer[] _renderers;
        private MaterialPropertyBlock _tint;
        private Material _marker;
        private Mesh _ring;

        public ServiceBuildingView View { get; private set; }

        public string DesignId => Lot != null ? LotTypeId ?? Mogul.Simulation.Visitors.ParkingLotDesign.Id : View != null ? View.DesignId : null;

        /// <summary>The lot type drawn (game-play-parking-lot-upgrade; null: the Parking lot).</summary>
        public string LotTypeId { get; set; }

        /// <summary>The parking lot drawn instead of a building (null for service buildings).</summary>
        public ParkingLotView Lot { get; private set; }

        /// <summary>The size the lot preview is drawn at (game-play-parking-roads-shuttle 6.1).</summary>
        public float2 LotSize { get; set; } = Mogul.Simulation.Visitors.ParkingLotDesign.FootprintM;

        /// <summary>A hidden parking lot preview (game-play-visitor-spawning 3.2): the lot laid over the ground, tinted when invalid.</summary>
        public static ServiceBuildingPreview CreateParkingLot(Transform parent, Material marker)
        {
            var go = new GameObject("Parking lot preview");
            go.SetActive(false);
            go.transform.SetParent(parent, false);
            var preview = go.AddComponent<ServiceBuildingPreview>();
            preview._marker = marker;
            preview.Lot = ParkingLotView.Create(go.transform, Mogul.Simulation.Visitors.ParkingLotDesign.Id);
            preview._renderers = preview.Lot.Renderers;
            preview._tint = new MaterialPropertyBlock();
            return preview;
        }

        public bool IsValid { get; private set; } = true;

        /// <summary>The issue of the last result shown.</summary>
        public ServicePlacementIssue Issue { get; private set; }

        public float2 Centre { get; private set; }

        public float YawDegrees { get; private set; }

        /// <summary>How many tree marks are showing.</summary>
        public int MarkedTrees { get; private set; }

        /// <summary>
        /// Makes a hidden preview of <paramref name="designId"/> under <paramref name="parent"/> with its vehicles from
        /// <paramref name="vehicles"/> (null: the building set's vehicles); <paramref name="marker"/> (an unlit colour
        /// material, may be null) draws the tree rings.
        /// </summary>
        public static ServiceBuildingPreview Create(Transform parent, ServiceBuildingPrefabSet set, string designId, Material marker,
            ServiceVehiclePrefabSet vehicles = null)
        {
            var prefab = set != null ? set.Get(designId) : null;
            if (prefab == null)
            {
                throw new System.ArgumentException($"No prefab for service building design '{designId}'.", nameof(designId));
            }

            var go = new GameObject("Service building preview");
            go.SetActive(false); // so the view is marked as a preview before it is ever enabled
            go.transform.SetParent(parent, false);
            var preview = go.AddComponent<ServiceBuildingPreview>();
            preview._marker = marker;
            preview.View = Instantiate(prefab, go.transform);
            preview.View.name = designId;
            preview.View.MarkAsPreview();
            preview.View.SpawnVehicles(vehicles != null ? vehicles : set.Vehicles);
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
        /// Shows a check result at <paramref name="centre"/> and <paramref name="yawDegrees"/>: the building on its floor
        /// and plinth with its vehicles (hidden when the spot is outside the map), the invalid tint, and the tree rings
        /// when valid.
        /// </summary>
        public void Show(in ServiceBuildingPlacementResult result, float2 centre, float yawDegrees, HeightField field, MapProfile profile, TreeGridIndex trees)
        {
            Centre = centre;
            YawDegrees = yawDegrees;
            IsValid = result.IsValid;
            Issue = result.Issue;
            if (Lot != null)
            {
                Lot.gameObject.SetActive(result.Issue != ServicePlacementIssue.OutsideMap);
                if (result.Issue != ServicePlacementIssue.OutsideMap)
                {
                    Lot.Build(field, profile, centre, yawDegrees, LotSize);
                }
            }
            else if (result.Issue == ServicePlacementIssue.OutsideMap)
            {
                View.gameObject.SetActive(false);
            }
            else
            {
                View.gameObject.SetActive(true);
                View.PlaceAt(profile, centre, yawDegrees, result.FloorAltitude, result.MinGroundAltitude);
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

        /// <summary>True when every renderer of the building and its vehicles carries the invalid tint.</summary>
        public bool IsFullyTinted
        {
            get
            {
                foreach (var renderer in _renderers)
                {
                    if (renderer == null || _marks.Contains(renderer.gameObject))
                    {
                        continue;
                    }

                    if (!renderer.HasPropertyBlock())
                    {
                        return false;
                    }

                    renderer.GetPropertyBlock(_tint);
                    if (_tint.GetColor(BaseColorId) != InvalidColour)
                    {
                        return false;
                    }
                }

                return true;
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
        internal static Mesh RingMesh(float inner, float outer, int segments)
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
            if (this != null)
            {
                Destroy(gameObject);
            }
        }

        private void OnDestroy()
        {
            if (_ring != null)
            {
                Destroy(_ring);
            }
        }
    }
}
