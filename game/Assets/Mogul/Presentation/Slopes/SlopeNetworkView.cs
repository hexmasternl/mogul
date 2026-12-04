using System.Collections.Generic;
using Mogul.Presentation.Session;
using Mogul.Simulation.Session;
using Mogul.Simulation.Slopes;
using Mogul.Simulation.Terrain.Editing;
using UnityEngine;

namespace Mogul.Presentation.Slopes
{
    /// <summary>
    /// Draws the built slopes (slope-network "Built slopes are drawn", design §7): each slope's outline as a strip of
    /// prepared white snow just above the ground, with no planning mask or centre line. A strip is built when the
    /// slope is built or loaded and rebuilt when the ground under it changes. It follows the runner's session.
    /// </summary>
    public sealed class SlopeNetworkView : MonoBehaviour
    {
        /// <summary>Height above the ground (m): enough to avoid z-fighting at the default camera distances.</summary>
        public const float Raise = 0.12f;

        public static readonly Color PreparedSnow = new Color(0.97f, 0.98f, 1f, 0.92f);

        [SerializeField] private SimulationRunner _runner;
        [SerializeField] private Material _material;

        private GameSession _session;
        private readonly Dictionary<int, MeshFilter> _strips = new Dictionary<int, MeshFilter>();

        /// <summary>The strips drawn, by slope id (for tests).</summary>
        public IReadOnlyDictionary<int, MeshFilter> Strips => _strips;

        public Material Material
        {
            get => _material;
            set => _material = value;
        }

        /// <summary>The view under <paramref name="parent"/>, made on first use.</summary>
        public static SlopeNetworkView Ensure(Transform parent, Material material, SimulationRunner runner)
        {
            var view = FindFirstObjectByType<SlopeNetworkView>();
            if (view == null)
            {
                var go = new GameObject("Slopes");
                go.layer = 2;
                go.transform.SetParent(parent, false);
                view = go.AddComponent<SlopeNetworkView>();
            }

            view._material = view._material != null ? view._material : material;
            view._runner = view._runner != null ? view._runner : runner;
            view.Attach();
            return view;
        }

        private void Start() => Attach();

        private void Update()
        {
            if (_runner != null && _runner.Session != _session)
            {
                Attach();
            }
        }

        /// <summary>Hooks onto the runner's session and draws its slopes (safe to call again).</summary>
        public void Attach()
        {
            if (_runner == null)
            {
                _runner = FindFirstObjectByType<SimulationRunner>();
            }

            var session = _runner != null ? _runner.Session : null;
            if (session == _session)
            {
                return;
            }

            Detach();
            _session = session;
            if (_session == null)
            {
                return;
            }

            _session.SlopeBuilt += OnSlopeBuilt;
            _session.TerrainEdited += OnTerrainEdited;
            foreach (var slope in _session.SlopeNetwork.Slopes)
            {
                Draw(slope);
            }
        }

        private void Detach()
        {
            if (_session != null)
            {
                _session.SlopeBuilt -= OnSlopeBuilt;
                _session.TerrainEdited -= OnTerrainEdited;
            }

            foreach (var strip in _strips.Values)
            {
                if (strip != null)
                {
                    SlopeMeshes.DestroyMesh(strip);
                    Destroy(strip.gameObject);
                }
            }

            _strips.Clear();
            _session = null;
        }

        private void OnDestroy() => Detach();

        private void OnSlopeBuilt(Slope slope) => Draw(slope);

        private void OnTerrainEdited(SampleRect region)
        {
            if (_session == null)
            {
                return;
            }

            var spacing = _session.Field.Spacing;
            foreach (var slope in _session.SlopeNetwork.Slopes)
            {
                var o = slope.Outline;
                if (o.Max.x >= region.XMin * spacing && o.Min.x <= region.XMax * spacing && o.Max.y >= region.YMin * spacing && o.Min.y <= region.YMax * spacing)
                {
                    slope.Refresh(_session.Field);
                    Draw(slope);
                }
            }
        }

        private void Draw(Slope slope)
        {
            if (_session?.Field == null || _material == null)
            {
                return;
            }

            if (!_strips.TryGetValue(slope.Id, out var strip) || strip == null)
            {
                strip = SlopeMeshes.Part(transform, "Slope " + slope.Id, _material, PreparedSnow, 1);
                _strips[slope.Id] = strip;
            }

            var points = SlopeMeshes.Thin(slope.Profile.Points, 2);
            SlopeMeshes.Ribbon(strip.sharedMesh, points, 0, points.Length - 1, -slope.HalfWidth, slope.HalfWidth, _session.Field, Raise);
        }
    }
}
