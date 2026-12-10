using System;
using System.Collections.Generic;
using Mogul.Presentation.Buildings.Services;
using Mogul.Simulation.Services.Amenities;
using Mogul.Simulation.Session;
using Mogul.Simulation.Viewing;
using UnityEngine;

namespace Mogul.Presentation.Overlays
{
    /// <summary>
    /// The Amenities map overlay (game-play-guest-amenities task 7.3): the 300 m reach of every pass office, locker room
    /// and toilet block (restaurants count for toilets) in three colours, with a marker on each lift base or slope end no
    /// toilet covers. Not a terrain tint: it draws the coverage views' rings and redraws them when an amenity is built.
    /// </summary>
    public sealed class AmenitiesOverlay : IMapOverlay, IDisposable
    {
        public const string OverlayId = MapOverlayIds.Amenities;

        /// <summary>The legend: one band per kind, in catalogue order, coloured by design tokens.</summary>
        public static readonly IReadOnlyList<OverlayBand> Bands = new[]
        {
            OverlayTokens.Band("Lift pass offices", "300 m", "brand", "hud-icon--ticket", 1f),
            OverlayTokens.Band("Locker rooms", "300 m", "valid", "hud-icon--lock", 1f),
            OverlayTokens.Band("Toilets and restaurants", "300 m", "sky", "hud-icon--services", 1f),
        };

        /// <summary>The ring colour of a kind, from its legend band's Day token.</summary>
        public static Color ColourOf(AmenityKind kind)
        {
            var c = Bands[(int)kind].Day;
            return new Color(c.x, c.y, c.z, 1f);
        }

        private readonly Func<GameSession> _session;
        private readonly AmenityCoverageView[] _views;
        private float _sinceDraw;

        /// <summary>Real seconds between redraws while on, so new lifts, slopes and buildings show up.</summary>
        public const float RedrawSeconds = 1f;

        public AmenitiesOverlay(Func<GameSession> session, Transform parent)
        {
            _session = session;
            _views = new AmenityCoverageView[Bands.Count];
            for (var i = 0; i < _views.Length; i++)
            {
                _views[i] = new AmenityCoverageView(parent) { Colour = ColourOf((AmenityKind)i), ShowsUncovered = i == (int)AmenityKind.Toilets };
            }
        }

        public string Id => OverlayId;

        public string Title => "Amenities";

        public string IconClass => "hud-icon--services";

        public bool IsAvailable => true;

        public IReadOnlyList<OverlayBand> Legend => Bands;

        public bool IsActive { get; private set; }

        /// <summary>The coverage view of a kind (shown while the overlay is on).</summary>
        public AmenityCoverageView ViewOf(AmenityKind kind) => _views[(int)kind];

        public void Activate()
        {
            IsActive = true;
            Draw();
        }

        public void Deactivate()
        {
            IsActive = false;
            foreach (var v in _views)
            {
                v.Hide();
            }

        }

        public void Refresh(float realDeltaTime)
        {
            if (!IsActive)
            {
                return;
            }

            _sinceDraw += realDeltaTime;
            if (_sinceDraw >= RedrawSeconds)
            {
                Draw();
            }
        }

        private void Draw()
        {
            _sinceDraw = 0f;
            var session = _session();
            for (var i = 0; i < _views.Length; i++)
            {
                _views[i].Show(session, (AmenityKind)i);
            }
        }

        public void Dispose() => Deactivate();
    }
}
