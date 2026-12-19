using Mogul.Presentation.Buildings;
using Mogul.Simulation.Snow;
using UnityEngine;

namespace Mogul.Presentation.Lifts
{
    /// <summary>
    /// The snow switch of a lift station (game-art-detail-tow-lifts design D6), as the buildings have it: the hut
    /// roof's slot shows the detail roof material of the current level, and the Heavy cap objects (roof cap with its
    /// lip, rolls on railings, maze and sign, icicles) are active only at Heavy. Registers with
    /// <see cref="BuildingSnowViews"/>, so the scene's <see cref="BuildingSnowPresenter"/> drives it.
    /// </summary>
    public sealed class LiftStationSnowView : MonoBehaviour, IBuildingSnowView
    {
        [Tooltip("The detail roof materials, None to Heavy (BuildingRoofDetail_*).")]
        [SerializeField] private Material[] _roofMaterials = new Material[4];

        [Tooltip("The renderers whose roof slot follows the level (the station body, every LOD).")]
        [SerializeField] private Renderer[] _roofRenderers = new Renderer[0];

        [Tooltip("The Heavy snow cap objects (every LOD), active only at Heavy.")]
        [SerializeField] private GameObject[] _heavyCaps = new GameObject[0];

        private BuildingSnowLevel _depthLevel = BuildingSnowLevel.Moderate;
        private bool _hasOverride;
        private BuildingSnowLevel _override;

        public BuildingSnowLevel SnowLevel => _hasOverride ? _override : _depthLevel;

        public BuildingSnowLevel? SnowLevelOverride => _hasOverride ? _override : (BuildingSnowLevel?)null;

        public GameObject[] HeavyCaps => _heavyCaps;

        public Renderer[] RoofRenderers => _roofRenderers;

        public void Configure(Material[] roofMaterials, Renderer[] roofRenderers, GameObject[] heavyCaps)
        {
            _roofMaterials = roofMaterials;
            _roofRenderers = roofRenderers;
            _heavyCaps = heavyCaps;
            Apply();
        }

        public void SetSnowLevel(BuildingSnowLevel level)
        {
            _depthLevel = level;
            Apply();
        }

        public void SetSnowLevelOverride(BuildingSnowLevel? level)
        {
            _hasOverride = level.HasValue;
            _override = level ?? default;
            Apply();
        }

        private void OnEnable() => BuildingSnowViews.Register(this);

        private void OnDisable() => BuildingSnowViews.Unregister(this);

        private void Apply()
        {
            var level = SnowLevel;
            var material = _roofMaterials != null && _roofMaterials.Length > (int)level ? _roofMaterials[(int)level] : null;
            if (material != null && _roofRenderers != null)
            {
                foreach (var renderer in _roofRenderers)
                {
                    if (renderer == null)
                    {
                        continue;
                    }

                    var materials = renderer.sharedMaterials;
                    for (var i = 0; i < materials.Length; i++)
                    {
                        if (materials[i] != null && materials[i] != material && System.Array.IndexOf(_roofMaterials, materials[i]) >= 0)
                        {
                            materials[i] = material;
                            renderer.sharedMaterials = materials;
                            break;
                        }
                    }
                }
            }

            if (_heavyCaps == null)
            {
                return;
            }

            foreach (var cap in _heavyCaps)
            {
                if (cap != null && cap.activeSelf != (level == BuildingSnowLevel.Heavy))
                {
                    cap.SetActive(level == BuildingSnowLevel.Heavy);
                }
            }
        }
    }
}
