using System;
using System.Collections.Generic;
using System.Globalization;
using Mogul.Simulation.Session;
using Mogul.Simulation.Slopes;
using Mogul.Simulation.Snow;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Viewing;
using Mogul.Simulation.Visitors;
using UnityEngine;

namespace Mogul.UI.Game
{
    /// <summary>Cached label texts ("12 min", "22 cm"), so refreshing labels allocates nothing.</summary>
    public static class OverlayTexts
    {
        private static readonly string[] Minutes = new string[241];
        private static readonly string[] Centimetres = new string[1001];

        public static string Min(int minutes) => Cached(Minutes, minutes, " min");

        public static string Cm(int cm) => Cached(Centimetres, cm, " cm");

        private static string Cached(string[] cache, int value, string unit)
        {
            if (value < 0 || value >= cache.Length)
            {
                return value.ToString(CultureInfo.InvariantCulture) + unit;
            }

            return cache[value] ??= value.ToString(CultureInfo.InvariantCulture) + unit;
        }
    }

    /// <summary>
    /// Queue times (map-overlays spec "Queue times overlay"): a label over every lift's base station with its wait in whole
    /// minutes or "Stopped", with an icon and colour per band (under 5, 5–9, 10–19, 20 or more, stopped). Tapping a label
    /// selects the lift, which opens its details panel. Label-only, so it lives in the UI; it reads game-play-lift-queues'
    /// <see cref="LiftQueueStats"/> and is unavailable without them. While on, the lifts' wait badges are hidden so each
    /// lift has one wait label.
    /// </summary>
    public sealed class QueueTimesOverlay : IMapOverlay, IOverlayLabelSource
    {
        public const float HeightAbove = LiftWaitBadges.HeightAbove;

        private readonly Func<GameSession> _session;
        private readonly Func<LiftWaitBadges> _badges;

        public QueueTimesOverlay(Func<GameSession> session, Func<LiftWaitBadges> badges)
        {
            _session = session;
            _badges = badges;
        }

        public string Id => MapOverlayIds.QueueTimes;

        public string OverlayId => Id;

        public string Title => "Queue times";

        public string IconClass => "hud-icon--lifts";

        /// <summary>Only with the per-lift wait statistics of game-play-lift-queues.</summary>
        public bool IsAvailable => _session?.Invoke()?.Visitors.QueueStats != null;

        public IReadOnlyList<OverlayBand> Legend => OverlayLegends.QueueTimes;

        /// <summary>0 under 5 min, 1 for 5–9, 2 for 10–19, 3 for 20 or more, 4 stopped or closed (the legend's bands).</summary>
        public static int BandOf(int wait) =>
            !LiftQueueStats.IsNumber(wait) ? 4 : wait < 5 ? 0 : wait < 10 ? 1 : wait < 20 ? 2 : 3;

        public static string Text(int wait) => LiftQueueStats.IsNumber(wait) ? OverlayTexts.Min(wait) : LiftQueueStats.Format(wait);

        public void Activate() => SetBadges(true);

        public void Deactivate() => SetBadges(false);

        public void Refresh(float realDeltaTime)
        {
        }

        public void Collect(GameSession session, List<OverlayLabelData> into)
        {
            var network = session.Visitors.Network;
            if (network == null)
            {
                return;
            }

            foreach (var pair in network.Lifts)
            {
                var wait = session.Visitors.QueueStats.WaitOf(pair.Key);
                var band = Legend[BandOf(wait)];
                into.Add(new OverlayLabelData
                {
                    Key = pair.Key,
                    World = LiftWaitBadges.WorldOf(session, pair.Value),
                    Text = Text(wait),
                    IconClass = band.IconClass,
                    ColourToken = band.ColourToken,
                });
            }
        }

        /// <summary>The same path as tapping the lift in the world: select it, which opens its details panel.</summary>
        public void Clicked(int key) => WorldSelectionHub.Select(new SelectionTarget(SelectionKind.Lift, key));

        private void SetBadges(bool suppressed)
        {
            var badges = _badges?.Invoke();
            if (badges != null)
            {
                badges.Suppressed = suppressed;
            }
        }
    }

    /// <summary>
    /// The snow depth overlay's slope labels (map-overlays spec "Snow depth overlay"): every built slope shows its snow base
    /// in whole centimetres — the natural depth at its lowest point until game-play-snowmaking adds a made snow base — with
    /// the thin-snow icon below 30 cm. Slopes cannot be selected yet, so a tap does nothing but never reaches the world.
    /// </summary>
    public sealed class SnowDepthLabels : IOverlayLabelSource
    {
        public const float HeightAbove = 6f;

        public string OverlayId => MapOverlayIds.SnowDepth;

        /// <summary>The snow base of a slope: the natural depth at its lowest point.</summary>
        public static float SnowBaseOf(GameSession session, Slope slope)
        {
            var heights = slope.Profile.Heights;
            var lowest = float.MaxValue;
            for (var i = 0; i < heights.Length; i++)
            {
                lowest = Mathf.Min(lowest, heights[i]);
            }

            var w = session.WeatherHeights;
            return SnowDepthAtHeight.Depth(lowest, w.Village, session.SnowDepths.ValleyCm, w.Top, session.SnowDepths.TopCm);
        }

        /// <summary>The label's text, icon and ring for a snow base.</summary>
        public static OverlayLabelData Describe(float cm)
        {
            var whole = SnowDepthAtHeight.WholeCm(cm);
            var band = OverlayLegends.SnowDepth[SnowDepthAtHeight.BandOf(whole)];
            return new OverlayLabelData
            {
                Text = OverlayTexts.Cm(whole),
                IconClass = SnowDepthAtHeight.IsThin(whole) ? OverlayLegends.IconWarning : band.IconClass,
                ColourToken = band.ColourToken,
            };
        }

        public void Collect(GameSession session, List<OverlayLabelData> into)
        {
            var slopes = session.SlopeNetwork.Slopes;
            for (var i = 0; i < slopes.Count; i++)
            {
                var slope = slopes[i];
                var label = Describe(SnowBaseOf(session, slope));
                var middle = slope.Profile.PointAt(slope.Length * 0.5f);
                var ground = session.Field != null ? session.Profile.ToWorldY(session.Field.AltitudeAt(middle.x, middle.y)) : 0f;
                label.Key = slope.Id;
                label.World = new Vector3(middle.x, ground + HeightAbove, middle.y);
                into.Add(label);
            }
        }

        public void Clicked(int key)
        {
        }
    }

    /// <summary>
    /// The locked areas overlay's names (map-overlays spec "Locked areas overlay"): every area that is not revealed shows its
    /// name at its centre; the area on offer reads "For sale" and opens the expansion panel when tapped.
    /// </summary>
    public sealed class LockedAreaLabels : IOverlayLabelSource
    {
        public const float HeightAbove = 30f;
        public const string ForSale = "For sale";

        private readonly Action _openExpansion;
        private readonly Dictionary<string, string> _forSaleText = new Dictionary<string, string>();
        private readonly List<string> _ids = new List<string>();

        public LockedAreaLabels(Action openExpansion) => _openExpansion = openExpansion;

        public string OverlayId => MapOverlayIds.LockedAreas;

        /// <summary>The area id of each key handed out (key = index in the play area's definition).</summary>
        public IReadOnlyList<string> Ids => _ids;

        /// <summary>The offered area's key in the last collect, or −1.</summary>
        public int OfferedKey { get; private set; } = -1;

        public void Collect(GameSession session, List<OverlayLabelData> into)
        {
            OfferedKey = -1;
            var area = session.PlayArea;
            if (area == null)
            {
                return;
            }

            var offered = session.Unlocks?.OfferedAreaId;
            var areas = area.Definition.Areas;
            _ids.Clear();
            for (var i = 0; i < areas.Count; i++)
            {
                var a = areas[i];
                _ids.Add(a.Id);
                if (area.IsRevealed(a.Id))
                {
                    continue;
                }

                var forSale = a.Id == offered;
                if (forSale)
                {
                    OfferedKey = i;
                }

                var centre = AreaRaster.Centre(a);
                var ground = session.Field != null ? session.Profile.ToWorldY(session.Field.AltitudeAt(centre.x, centre.y)) : 0f;
                var band = OverlayLegends.LockedAreas[forSale ? 1 : 0];
                into.Add(new OverlayLabelData
                {
                    Key = i,
                    World = new Vector3(centre.x, ground + HeightAbove, centre.y),
                    Text = forSale ? ForSaleText(a.Name) : a.Name,
                    IconClass = band.IconClass,
                    ColourToken = band.ColourToken,
                });
            }
        }

        public void Clicked(int key)
        {
            if (key == OfferedKey)
            {
                _openExpansion?.Invoke();
            }
        }

        private string ForSaleText(string name)
        {
            if (!_forSaleText.TryGetValue(name, out var text))
            {
                _forSaleText[name] = text = name + " · " + ForSale;
            }

            return text;
        }
    }
}
