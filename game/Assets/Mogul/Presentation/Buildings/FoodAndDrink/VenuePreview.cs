using System.Collections.Generic;
using Mogul.Presentation.Buildings.Services;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Services.FoodAndDrink;
using Mogul.Simulation.Slopes;
using Mogul.Simulation.Terrain;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mogul.Presentation.Buildings.FoodAndDrink
{
    /// <summary>
    /// The venue build preview (game-play-food-drink-catalogue-expansion task 3.3), as the amenity preview: one
    /// <see cref="VenueView"/> without shadows standing on its plinth or poles exactly as it would be built, tinted with
    /// the invalid colour when the spot is invalid, a ring on each tree the build would remove when it is valid, and, for
    /// a slopeside design, a gold line along each party slope the venue would use. Hidden outside the map. Never part
    /// of the world; <see cref="Dispose"/> removes it.
    /// </summary>
    public sealed class VenuePreview : MonoBehaviour
    {
        public static readonly Color InvalidColour = ServiceBuildingPreview.InvalidColour;
        public static readonly Color TreeMarkColour = ServiceBuildingPreview.TreeMarkColour;
        public static readonly Color PartySlopeColour = new Color(1f, 0.78f, 0.2f);
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private readonly List<GameObject> _marks = new List<GameObject>();
        private readonly List<LineRenderer> _lines = new List<LineRenderer>();
        private readonly List<Renderer> _renderers = new List<Renderer>();
        private MaterialPropertyBlock _tint;
        private Material _marker;
        private Mesh _ring;

        public VenueView View { get; private set; }

        public bool IsValid { get; private set; } = true;

        public VenuePlacementIssue Issue { get; private set; }

        public float2 Centre { get; private set; }

        public float YawDegrees { get; private set; }

        /// <summary>How many tree marks are showing.</summary>
        public int MarkedTrees { get; private set; }

        /// <summary>The ids of the party slopes highlighted.</summary>
        public IReadOnlyList<int> HighlightedSlopes => _highlighted;

        private readonly List<int> _highlighted = new List<int>();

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

        public static VenuePreview Create(Transform parent, string designId, Material marker, VenuePrefabSet prefabs = null)
        {
            var go = new GameObject("Venue preview");
            go.SetActive(false);
            go.transform.SetParent(parent, false);
            var preview = go.AddComponent<VenuePreview>();
            preview._marker = marker;
            preview.View = VenueViews.Create(go.transform, designId, prefabs, preview: true);
            preview.View.GetComponentsInChildren(true, preview._renderers);
            foreach (var renderer in preview._renderers)
            {
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }

            preview._tint = new MaterialPropertyBlock();
            return preview;
        }

        public void Show(in VenuePlacementResult result, float2 centre, float yawDegrees, HeightField field, MapProfile profile, TreeGridIndex trees,
            IReadOnlyList<Slope> partySlopes = null)
        {
            Centre = centre;
            YawDegrees = yawDegrees;
            IsValid = result.IsValid;
            Issue = result.Issue;
            if (result.Issue == VenuePlacementIssue.OutsideMap)
            {
                View.gameObject.SetActive(false);
            }
            else
            {
                View.gameObject.SetActive(true);
                View.PlaceAt(profile, result, centre, yawDegrees);
            }

            gameObject.SetActive(true);
            ApplyTint(!result.IsValid);
            MarkTrees(result.IsValid ? result.Trees : null, field, profile, trees);
            HighlightSlopes(partySlopes, field, profile);
        }

        /// <summary>True when every renderer of the building carries the invalid tint.</summary>
        public bool IsFullyTinted
        {
            get
            {
                foreach (var renderer in _renderers)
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
            foreach (var renderer in _renderers)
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

        private void HighlightSlopes(IReadOnlyList<Slope> slopes, HeightField field, MapProfile profile)
        {
            _highlighted.Clear();
            var count = slopes != null && field != null ? slopes.Count : 0;
            while (_lines.Count < count)
            {
                _lines.Add(NewLine());
            }

            for (var i = 0; i < _lines.Count; i++)
            {
                var show = i < count && _marker != null;
                _lines[i].gameObject.SetActive(show);
                if (i >= count)
                {
                    continue;
                }

                _highlighted.Add(slopes[i].Id);
                if (!show)
                {
                    continue;
                }

                var points = slopes[i].Outline.CentrePoints;
                var line = _lines[i];
                line.positionCount = points.Count;
                for (var p = 0; p < points.Count; p++)
                {
                    line.SetPosition(p, new Vector3(points[p].x, profile.ToWorldY(field.AltitudeAt(points[p].x, points[p].y)) + 0.6f, points[p].y));
                }
            }
        }

        private LineRenderer NewLine()
        {
            var go = new GameObject("Party slope");
            go.transform.SetParent(transform, false);
            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.widthMultiplier = 1.5f;
            line.sharedMaterial = _marker;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.startColor = PartySlopeColour;
            line.endColor = PartySlopeColour;
            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColorId, PartySlopeColour);
            line.SetPropertyBlock(block);
            return line;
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
