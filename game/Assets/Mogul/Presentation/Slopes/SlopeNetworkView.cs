using System.Collections.Generic;
using Mogul.Presentation.Session;
using Mogul.Simulation.Session;
using Mogul.Simulation.Slopes;
using Mogul.Simulation.Terrain.Editing;
using UnityEngine;

namespace Mogul.Presentation.Slopes
{
    /// <summary>
    /// Draws the built slopes (slope-network "Built slopes are drawn", design §7): each slope's strip and each zone (once,
    /// however many slopes share it) as prepared snow just above the ground, with no planning mask or centre line. The
    /// material is Mogul/SlopeSnow (game-play-slope-snow-markers design §1): the terrain's snow colour and lighting at
    /// full cover, opaque so overlaps show no doubled brightness. A strip is built when the slope is built or loaded and
    /// rebuilt when the ground under it changes. It follows the runner's session.
    /// </summary>
    public sealed class SlopeNetworkView : MonoBehaviour
    {
        /// <summary>Height above the ground (m): enough to avoid z-fighting at the default camera distances.</summary>
        public const float Raise = 0.12f;

        /// <summary>The slope snow material's name under a Resources folder.</summary>
        public const string SlopeSnowResource = "MogulSlopeSnow";

        /// <summary>The slope snow material (Mogul/SlopeSnow) from Resources.</summary>
        public static Material LoadSlopeSnow() => Resources.Load<Material>(SlopeSnowResource);

        [SerializeField] private SimulationRunner _runner;
        [SerializeField] private Material _material;

        private GameSession _session;
        private SlopeMarkerView _markers;

        /// <summary>The slopes' number marker poles (slope-markers), made on first use.</summary>
        public SlopeMarkerView Markers => _markers != null ? _markers : _markers = SlopeMarkerView.Create(transform);
        private readonly Dictionary<int, MeshFilter> _strips = new Dictionary<int, MeshFilter>();
        private readonly Dictionary<int, MeshFilter> _zones = new Dictionary<int, MeshFilter>();
        private readonly Dictionary<int, Mogul.Simulation.Grooming.SlopeSurface> _surfaces = new Dictionary<int, Mogul.Simulation.Grooming.SlopeSurface>();

        /// <summary>The strips drawn, by slope id (for tests).</summary>
        public IReadOnlyDictionary<int, MeshFilter> Strips => _strips;

        /// <summary>The zones drawn, by zone id: each zone once, however many slopes share it (for tests).</summary>
        public IReadOnlyDictionary<int, MeshFilter> Zones => _zones;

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

            view._material = view._material != null ? view._material : material != null ? material : LoadSlopeSnow();
            view._runner = view._runner != null ? view._runner : runner;
            view.Attach();
            Mogul.Presentation.Demolition.StructureRemovalPresenter.Ensure(view.gameObject, view._runner); // demolished structures leave the map
            return view;
        }

        private void Start() => Attach();

        private void Update()
        {
            if (_runner != null && _runner.Session != _session)
            {
                Attach();
            }

            RefreshSurfaces();
            RefreshColours();
        }

        private int _colourVersion = -1;

        /// <summary>
        /// Recolours the markers when the network's colours changed (a merged slope raised or, after its host is
        /// demolished, back to its own colour; game-play-slope-merging task 2.5).
        /// </summary>
        public void RefreshColours()
        {
            if (_session == null || _markers == null || _session.SlopeNetwork.ColourVersion == _colourVersion)
            {
                return;
            }

            _colourVersion = _session.SlopeNetwork.ColourVersion;
            foreach (var slope in _session.SlopeNetwork.Slopes)
            {
                _markers.Recolour(slope);
            }
        }

        /// <summary>The look each strip shows now, by slope id (for tests).</summary>
        public IReadOnlyDictionary<int, Mogul.Simulation.Grooming.SlopeSurface> Surfaces => _surfaces;

        /// <summary>
        /// Gives every strip its surface look (groomer-visuals): corduroy after grooming, mogul bumps by level, packed
        /// snow otherwise, as a texture on the slope material through the strip's property block.
        /// </summary>
        public void RefreshSurfaces()
        {
            if (_session == null)
            {
                return;
            }

            foreach (var slope in _session.SlopeNetwork.Slopes)
            {
                if (!_strips.TryGetValue(slope.Id, out var strip) || strip == null)
                {
                    continue;
                }

                var surface = _session.Grooming.SurfaceOf(slope.Id);
                if (_surfaces.TryGetValue(slope.Id, out var shown) && shown == surface)
                {
                    continue;
                }

                _surfaces[slope.Id] = surface;
                var renderer = strip.GetComponent<MeshRenderer>();
                var block = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(block);
                var texture = SlopeSurfaceTextures.TextureOf(surface);
                block.SetTexture(SlopeSurfaceTextures.BaseMapId, texture != null ? texture : Texture2D.whiteTexture);
                block.SetVector(SlopeSurfaceTextures.BaseMapStId, SlopeSurfaceTextures.TilingOf(surface, slope.Width));
                renderer.SetPropertyBlock(block);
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
            _surfaces.Clear();
            _colourVersion = -1;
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
            foreach (var zone in _zones.Values)
            {
                if (zone != null)
                {
                    SlopeMeshes.DestroyMesh(zone);
                    Destroy(zone.gameObject);
                }
            }

            _zones.Clear();
            if (_markers != null)
            {
                _markers.Clear();
            }

            _session = null;
        }

        /// <summary>
        /// Removes a slope's strip and its marker poles, and any zone disc no slope of the network uses any more. The hook
        /// slope demolition (game-play-demolish-move-structures) calls after taking the slope out of the network.
        /// </summary>
        public void Remove(int slopeId)
        {
            if (_strips.TryGetValue(slopeId, out var strip))
            {
                if (strip != null)
                {
                    SlopeMeshes.DestroyMesh(strip);
                    Destroy(strip.gameObject);
                }

                _strips.Remove(slopeId);
            }

            _surfaces.Remove(slopeId);
            if (_markers != null)
            {
                _markers.Remove(slopeId);
            }

            var unused = new List<int>();
            foreach (var pair in _zones)
            {
                var used = false;
                if (_session != null)
                {
                    foreach (var slope in _session.SlopeNetwork.Slopes)
                    {
                        if (slope.Id != slopeId && (slope.StartZoneId == pair.Key || slope.EndZoneId == pair.Key))
                        {
                            used = true;
                            break;
                        }
                    }
                }

                if (!used)
                {
                    unused.Add(pair.Key);
                }
            }

            foreach (var id in unused)
            {
                var disc = _zones[id];
                if (disc != null)
                {
                    SlopeMeshes.DestroyMesh(disc);
                    Destroy(disc.gameObject);
                }

                _zones.Remove(id);
            }
        }

        private void OnDestroy() => Detach();

        private void OnSlopeBuilt(Slope slope)
        {
            Draw(slope);

            // A new zone may lie where another slope's poles stood: keep every slope's poles out of every zone.
            foreach (var other in _session.SlopeNetwork.Slopes)
            {
                if (other.Id != slope.Id)
                {
                    Markers.BindNetwork(_session.SlopeNetwork, _session.Field, _session.Profile);
                    Markers.Set(other, SlopeMarkers.Place(_session.SlopeNetwork, other, _session.Field), _session.Profile);
                }
            }
        }

        private void OnTerrainEdited(SampleRect region) => Redraw(region);

        /// <summary>
        /// The ground in <paramref name="region"/> changed: measures the slopes there again (so their colour can change)
        /// and draws their strips, zones and marker poles on the new ground.
        /// </summary>
        public void Redraw(SampleRect region)
        {
            if (_session == null)
            {
                return;
            }

            var spacing = _session.Field.Spacing;
            var m = SlopeMarkers.EdgeOffset + spacing; // the marker poles stand just outside the outline
            foreach (var slope in _session.SlopeNetwork.Slopes)
            {
                var o = slope.Outline;
                if (o.Max.x + m >= region.XMin * spacing && o.Min.x - m <= region.XMax * spacing && o.Max.y + m >= region.YMin * spacing
                    && o.Min.y - m <= region.YMax * spacing)
                {
                    slope.Refresh(_session.Field);
                    Draw(slope);
                }
            }

            foreach (var zone in _session.SlopeNetwork.Zones)
            {
                var r = zone.Radius;
                if (zone.Centre.x + r >= region.XMin * spacing && zone.Centre.x - r <= region.XMax * spacing && zone.Centre.y + r >= region.YMin * spacing
                    && zone.Centre.y - r <= region.YMax * spacing)
                {
                    DrawZone(zone);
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
                strip = SlopeSnowPart("Slope " + slope.Id);
                _strips[slope.Id] = strip;
            }

            var points = SlopeMeshes.Thin(slope.Profile.Points, 2);
            SlopeMeshes.Ribbon(strip.sharedMesh, points, 0, points.Length - 1, -slope.HalfWidth, slope.HalfWidth, _session.Field, _session.Profile, Raise);
            DrawZone(_session.SlopeNetwork.FindZone(slope.StartZoneId));
            DrawZone(_session.SlopeNetwork.FindZone(slope.EndZoneId));

            // Marker poles: placed again on the current ground, in the slope's current colour (slope-markers).
            Markers.BindNetwork(_session.SlopeNetwork, _session.Field, _session.Profile);
            Markers.Set(slope, SlopeMarkers.Place(_session.SlopeNetwork, slope, _session.Field), _session.Profile);
        }

        /// <summary>Draws a zone as a ground-following disc of prepared snow, once per zone id (shared zones included).</summary>
        private void DrawZone(SlopeZone zone)
        {
            if (zone == null || _session?.Field == null || _material == null)
            {
                return;
            }

            if (!_zones.TryGetValue(zone.Id, out var disc) || disc == null)
            {
                disc = SlopeSnowPart("Zone " + zone.Id);
                _zones[zone.Id] = disc;
            }

            SlopeMeshes.GroundDisc(disc.sharedMesh, zone.Centre, zone.Radius, _session.Field, _session.Profile, Raise);
        }

        /// <summary>A strip or zone in slope snow: no colour block, receives shadows like the terrain, casts none.</summary>
        private MeshFilter SlopeSnowPart(string name)
        {
            var part = SlopeMeshes.Part(transform, name, _material, 1);
            part.GetComponent<MeshRenderer>().receiveShadows = true;
            return part;
        }
    }
}
