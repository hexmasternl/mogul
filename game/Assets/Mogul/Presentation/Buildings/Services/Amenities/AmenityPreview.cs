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
    /// The amenity build preview (game-play-guest-amenities task 3.1), as <see cref="ServiceBuildingPreview"/>: one
    /// <see cref="AmenityView"/> without shadows placed from each check result on its floor and plinth, tinted with the
    /// invalid colour through a property block when the spot is invalid, and a ring on each tree the build would remove
    /// when it is valid. Hidden when the spot is outside the map. Never part of the world; <see cref="Dispose"/> removes it.
    /// </summary>
    public sealed class AmenityPreview : MonoBehaviour
    {
        public static readonly Color InvalidColour = ServiceBuildingPreview.InvalidColour;
        public static readonly Color TreeMarkColour = ServiceBuildingPreview.TreeMarkColour;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private readonly List<GameObject> _marks = new List<GameObject>();
        private MaterialPropertyBlock _tint;
        private Material _marker;
        private Mesh _ring;

        public AmenityView View { get; private set; }

        public bool IsValid { get; private set; } = true;

        public ServicePlacementIssue Issue { get; private set; }

        public float2 Centre { get; private set; }

        public float YawDegrees { get; private set; }

        /// <summary>How many tree marks are showing.</summary>
        public int MarkedTrees { get; private set; }

        /// <summary>The tree marks that are showing (for tests: none may remain after Cancel).</summary>
        public int ActiveMarks
        {
            get
            {
                var n = 0;
                foreach (var mark in _marks)
                {
                    if (mark != null && mark.activeSelf)
                    {
                        n++;
                    }
                }

                return n;
            }
        }

        /// <summary>A hidden preview of <paramref name="designId"/>; <paramref name="marker"/> (may be null) draws the tree rings; with <paramref name="prefabs"/> it shows the model.</summary>
        public static AmenityPreview Create(Transform parent, string designId, Material marker, AmenityPrefabSet prefabs = null)
        {
            var go = new GameObject("Amenity preview");
            go.SetActive(false);
            go.transform.SetParent(parent, false);
            var preview = go.AddComponent<AmenityPreview>();
            preview._marker = marker;
            preview.View = AmenityView.Create(go.transform, designId, prefabs, preview: true);
            foreach (var renderer in preview.View.Renderers)
            {
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }

            preview._tint = new MaterialPropertyBlock();
            return preview;
        }

        public void Show(in ServiceBuildingPlacementResult result, float2 centre, float yawDegrees, HeightField field, MapProfile profile, TreeGridIndex trees)
        {
            Centre = centre;
            YawDegrees = yawDegrees;
            IsValid = result.IsValid;
            Issue = result.Issue;
            if (result.Issue == ServicePlacementIssue.OutsideMap)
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

        /// <summary>True when every renderer of the building carries the invalid tint.</summary>
        public bool IsFullyTinted
        {
            get
            {
                foreach (var renderer in View.Renderers)
                {
                    if (renderer == null)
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
            foreach (var renderer in View.Renderers)
            {
                if (renderer == null)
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
            _ring ??= ServiceBuildingPreview.RingMesh(1.1f, 1.5f, 24);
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
