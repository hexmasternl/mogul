using Mogul.Simulation.Services.SkiSchool;
using Mogul.Simulation.Terrain;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mogul.Presentation.Buildings.Services
{
    /// <summary>
    /// The build preview of a ski garden or a ski school (assets-ski-school task 4.2): one instance of the same prefab
    /// the presenter uses, colliders and shadows off, marked as a preview so it is never in the building snow views,
    /// placed from each check result exactly as it would be built (the garden draped over the terrain, the school on its
    /// floor and plinth) and tinted with the invalid colour through a property block when the spot is invalid. Hidden
    /// when the spot is outside the map. <see cref="Dispose"/> removes it.
    /// </summary>
    public sealed class SkiSchoolPreview : MonoBehaviour
    {
        public static readonly Color InvalidColour = ServiceBuildingPreview.InvalidColour;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private Renderer[] _renderers;
        private MaterialPropertyBlock _tint;

        public SkiSchoolItemKind Kind { get; private set; }

        public SkiGardenView Garden { get; private set; }

        public SkiSchoolView School { get; private set; }

        public GameObject Model => Garden != null ? Garden.gameObject : School != null ? School.gameObject : null;

        public bool IsValid { get; private set; } = true;

        public SkiPlacementIssue Issue { get; private set; }

        public float2 Centre { get; private set; }

        public float YawDegrees { get; private set; }

        public static SkiSchoolPreview Create(Transform parent, SkiSchoolPrefabSet set, SkiSchoolItemKind kind)
        {
            var prefab = set == null ? null : kind == SkiSchoolItemKind.SkiGarden ? (Component)set.Garden : set.School;
            if (prefab == null)
            {
                throw new System.ArgumentException($"No prefab for the {kind}.", nameof(kind));
            }

            var go = new GameObject(kind == SkiSchoolItemKind.SkiGarden ? "Ski garden preview" : "Ski school preview");
            go.SetActive(false); // so the view is marked as a preview before it is ever enabled
            go.transform.SetParent(parent, false);
            var preview = go.AddComponent<SkiSchoolPreview>();
            preview.Kind = kind;
            if (kind == SkiSchoolItemKind.SkiGarden)
            {
                preview.Garden = Instantiate(set.Garden, go.transform);
                preview.Garden.MarkAsPreview();
            }
            else
            {
                preview.School = Instantiate(set.School, go.transform);
                preview.School.MarkAsPreview();
            }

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

        public void ShowGarden(in SkiGardenPlacementResult result, float2 centre, float yawDegrees, HeightField field, MapProfile profile) =>
            Show(result.Issue, centre, yawDegrees, () => Garden.PlaceOn(field, profile, centre, yawDegrees));

        public void ShowSchool(in SkiSchoolPlacementResult result, float2 centre, float yawDegrees, MapProfile profile, HeightField field = null)
        {
            var floor = result.FloorAltitude;
            var min = result.MinGroundAltitude;
            Show(result.Issue, centre, yawDegrees, () => School.PlaceAt(profile, centre, yawDegrees, floor, min, field));
        }

        private void Show(SkiPlacementIssue issue, float2 centre, float yawDegrees, System.Action place)
        {
            Centre = centre;
            YawDegrees = yawDegrees;
            Issue = issue;
            IsValid = issue == SkiPlacementIssue.None;
            var model = Model;
            if (issue == SkiPlacementIssue.OutsideMap)
            {
                model.SetActive(false);
            }
            else
            {
                model.SetActive(true);
                place();
            }

            gameObject.SetActive(true);
            ApplyTint(!IsValid);
        }

        public void SetVisible(bool visible) => gameObject.SetActive(visible);

        /// <summary>True when every renderer carries the invalid tint.</summary>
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

        public void Dispose()
        {
            if (this != null)
            {
                Destroy(gameObject);
            }
        }
    }
}
