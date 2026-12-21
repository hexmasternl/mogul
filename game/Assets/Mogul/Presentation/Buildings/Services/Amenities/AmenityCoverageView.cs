using System.Collections.Generic;
using Mogul.Simulation.Services.Amenities;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Visitors;
using Unity.Mathematics;
using UnityEngine;

namespace Mogul.Presentation.Buildings.Services
{
    /// <summary>
    /// The coverage view (amenity-coverage spec, game-play-guest-amenities design §7): a 300 m ring on the terrain around
    /// every built amenity of one kind (and around the preview while placing), and a marker over every lift base station
    /// and slope end zone the kind does not reach. Shown while an amenity is placed and while an amenity panel's Show
    /// coverage toggle is on; <see cref="Hide"/> removes every trace.
    /// </summary>
    public sealed class AmenityCoverageView
    {
        public const int RingSegments = 72;

        private readonly Transform _parent;
        private GameObject _root;

        public AmenityCoverageView(Transform parent) => _parent = parent;

        public bool IsShown => _root != null;

        /// <summary>The ring colour; null uses <see cref="ColourOf"/> of the kind shown.</summary>
        public Color? Colour { get; set; }

        /// <summary>False draws the rings only (the Amenities overlay marks uncovered points once, for toilets).</summary>
        public bool ShowsUncovered { get; set; } = true;

        public AmenityKind Kind { get; private set; }

        /// <summary>The rings drawn (one per amenity, plus the preview's).</summary>
        public int Rings { get; private set; }

        /// <summary>The uncovered points marked.</summary>
        public IReadOnlyList<CoveragePoint> Uncovered => _uncovered;

        private readonly List<CoveragePoint> _uncovered = new List<CoveragePoint>();

        public static Color ColourOf(AmenityKind kind) => kind switch
        {
            AmenityKind.PassOffice => new Color(0.25f, 0.5f, 0.95f),
            AmenityKind.Lockers => new Color(0.25f, 0.75f, 0.4f),
            _ => new Color(0.15f, 0.75f, 0.8f),
        };

        /// <summary>Draws the coverage of <paramref name="kind"/> in <paramref name="session"/>, with an extra ring at <paramref name="preview"/>.</summary>
        public void Show(GameSession session, AmenityKind kind, float2? preview = null)
        {
            if (session == null)
            {
                Hide();
                return;
            }

            Show(session.VisitorWorld, session.Field, session.Profile, kind, preview);
        }

        /// <summary>Draws the coverage of <paramref name="kind"/> in <paramref name="world"/> over <paramref name="field"/> (null: flat) of a map with <paramref name="profile"/>.</summary>
        public void Show(IVisitorWorld world, HeightField field, MapProfile profile, AmenityKind kind, float2? preview = null)
        {
            Hide();
            if (world == null)
            {
                return;
            }

            Kind = kind;
            _root = new GameObject("Amenity coverage");
            if (_parent != null)
            {
                _root.transform.SetParent(_parent, false);
            }

            var sources = AmenityCoverage.Sources(kind, (world as IAmenityWorld)?.Amenities, world.Venues, preview);
            var colour = Colour ?? ColourOf(kind);
            foreach (var s in sources)
            {
                Ring(field, profile, s, colour);
            }

            Rings = sources.Count;
            foreach (var p in AmenityCoverage.Evaluate(world.Network, sources))
            {
                if (!p.Covered)
                {
                    _uncovered.Add(p);
                    if (ShowsUncovered)
                    {
                        Marker(field, profile, p.Position);
                    }
                }
            }
        }

        public void Hide()
        {
            if (_root != null)
            {
                if (Application.isPlaying)
                {
                    Object.Destroy(_root);
                }
                else
                {
                    Object.DestroyImmediate(_root);
                }
            }

            _root = null;
            Rings = 0;
            _uncovered.Clear();
        }

        private static float Y(HeightField field, MapProfile profile, float2 p) => field != null ? profile.ToWorldY(field.AltitudeAt(p.x, p.y)) + 1.5f : 1.5f;

        private void Ring(HeightField field, MapProfile profile, float2 centre, Color colour)
        {
            var go = new GameObject("Ring");
            go.transform.SetParent(_root.transform, false);
            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.loop = true;
            line.widthMultiplier = 3f;
            line.positionCount = RingSegments;
            line.sharedMaterial = AmenityView.MaterialOf("Amenity coverage " + ColorUtility.ToHtmlStringRGB(colour), colour);
            line.startColor = line.endColor = colour;
            for (var i = 0; i < RingSegments; i++)
            {
                var a = 2f * math.PI * i / RingSegments;
                var p = centre + new float2(math.cos(a), math.sin(a)) * AmenityCoverage.RadiusM;
                line.SetPosition(i, new Vector3(p.x, Y(field, profile, p), p.y));
            }
        }

        private void Marker(HeightField field, MapProfile profile, float2 at)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "Uncovered";
            var collider = go.GetComponent<Collider>();
            if (Application.isPlaying)
            {
                Object.Destroy(collider);
            }
            else
            {
                Object.DestroyImmediate(collider);
            }

            go.transform.SetParent(_root.transform, false);
            go.transform.position = new Vector3(at.x, Y(field, profile, at) + 6f, at.y);
            go.transform.localScale = new Vector3(4f, 6f, 4f);
            go.GetComponent<Renderer>().sharedMaterial = AmenityView.MaterialOf("Amenity uncovered", new Color(0.9f, 0.2f, 0.15f));
        }
    }
}
