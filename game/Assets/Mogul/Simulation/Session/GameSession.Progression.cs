using System;
using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Progression;
using Mogul.Simulation.Time;
using Mogul.Simulation.Viewing;
using Unity.Mathematics;

namespace Mogul.Simulation.Session
{
    /// <summary>Why <see cref="GameSession.BuyNextArea"/> did or did not buy (area-unlocks "Buying the next area").</summary>
    public enum AreaPurchaseResult
    {
        Ok = 0,

        /// <summary>The asked area is not the offered one (already bought, or nothing is left to buy).</summary>
        NotOnOffer = 1,

        RequirementsNotMet = 2,

        /// <summary>The ledger cannot pay the price (too little money or a negative balance).</summary>
        TooExpensive = 3,
    }

    /// <summary>
    /// The play area as game state and the area unlocks (game-play-area-unlocks design §1, §4–§6): the session owns its
    /// <see cref="PlayArea"/>, the daily skier record, the unlock offers' progress and the resort level.
    /// </summary>
    public sealed partial class GameSession
    {
        private Func<float2, bool> _inPlayArea;

        [Mogul.Simulation.Saving.NotSaved("Only the revealed area ids of a save waiting for the play area; empty once it exists.")]
        private string[] _pendingRevealed;

        /// <summary>
        /// The revealed part of the map in this game (saved as Progression.RevealedAreas); null until the scene hands the
        /// map's areas over with <see cref="UsePlayArea"/>. Without one every point counts as inside.
        /// </summary>
        public PlayArea PlayArea { get; private set; }

        /// <summary>The unlock offers and level titles; a rule of the game (the settings asset), not player state.</summary>
        [Mogul.Simulation.Saving.NotSaved("A rule of the game from the unlock settings asset, the same in every game.")]
        public AreaUnlockSettings UnlockSettings { get; set; } = AreaUnlockSettings.Default;

        /// <summary>The distinct lift riders per day and the best day (saved as Progression).</summary>
        public DailySkierRecord DailySkiers { get; } = new DailySkierRecord();

        /// <summary>The offered area's progress and the ready notification.</summary>
        public AreaUnlockService Unlocks => _unlocks;

        private AreaUnlockService _unlocks;

        [Mogul.Simulation.Saving.NotSaved("Derived from the revealed areas.")]
        private ResortLevel _level;

        /// <summary>The resort level: the number of revealed areas.</summary>
        public ResortLevel Level => _level;

        /// <summary>Raised after <see cref="BuyNextArea"/> revealed an area, with its id.</summary>
        public event Action<string> AreaBought;

        /// <summary>Whether a map point lies in the area the player may build in; by default the revealed play area (or anywhere without one).</summary>
        public Func<float2, bool> InPlayArea
        {
            get => _inPlayArea ?? IsInPlayArea;
            set => _inPlayArea = value;
        }

        private bool IsInPlayArea(float2 p)
        {
            var area = PlayArea ?? PlayArea.Current;
            return area == null || area.Contains(p);
        }

        /// <summary>Whether every given point lies in the play area (a footprint's corners, a lift's stations and poles).</summary>
        public bool AllInPlayArea(IEnumerable<float2> points)
        {
            var inside = InPlayArea;
            foreach (var p in points)
            {
                if (!inside(p))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Whether all four corners of a building footprint lie in the play area (design §7; areas may touch).</summary>
        public bool InPlayArea4(in Mogul.Simulation.Buildings.BuildingFootprint footprint)
        {
            math.sincos(math.radians(footprint.YawDegrees), out var s, out var c);
            var h = footprint.SizeM * 0.5f;
            var inside = InPlayArea;
            for (var i = 0; i < 4; i++)
            {
                var lx = (i == 0 || i == 3) ? -h.x : h.x;
                var ly = i < 2 ? -h.y : h.y;
                if (!inside(footprint.Centre + new float2(lx * c + ly * s, -lx * s + ly * c)))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Whether all four corners of a station rectangle lie in the play area.</summary>
        public bool InPlayArea4(in Mogul.Simulation.Lifts.OrientedRect rect)
        {
            var inside = InPlayArea;
            var z = rect.AxisZ * rect.HalfLength;
            var x = rect.AxisX * rect.HalfWidth;
            return inside(rect.Centre + z + x) && inside(rect.Centre + z - x) && inside(rect.Centre - z + x) && inside(rect.Centre - z - x);
        }

        /// <summary>Whether every given point lies in the play area (a building outline, a lift's poles).</summary>
        public bool InPlayAreaAll(float2[] points) => points == null || AllInPlayArea(points);

        private void InitProgression()
        {
            _unlocks = new AreaUnlockService(this);
            _level = new ResortLevel(this);
            Visitors.LiftBoarded += id => DailySkiers.Record(id);
        }

        /// <summary>
        /// Creates this game's play area from the map's areas (only the start area revealed, or the areas of a save restored
        /// earlier). Safe to call again: a session keeps its first play area.
        /// </summary>
        public PlayArea UsePlayArea(PlayAreaDefinition definition)
        {
            if (PlayArea != null)
            {
                return PlayArea;
            }

            PlayArea = new PlayArea(definition);
            if (_pendingRevealed != null)
            {
                RestoreRevealed(_pendingRevealed);
                _pendingRevealed = null;
            }

            PlayArea.AreaRevealed += OnAreaRevealed;
            RevealAllForSandbox(); // a Sandbox game has the whole map open (sandbox-mode "Whole map open")
            _unlocks.Refresh();
            return PlayArea;
        }

        /// <summary>
        /// Buys the offered area (design §4): <paramref name="expectedAreaId"/> must still be the offered area, every
        /// requirement must be met and the ledger must pay the price. Charges once and reveals the area in the same step;
        /// a refused purchase changes nothing.
        /// </summary>
        public AreaPurchaseResult BuyNextArea(string expectedAreaId)
        {
            var offered = _unlocks.OfferedAreaId;
            var offer = offered != null ? UnlockSettings.OfferFor(offered) : null;
            if (offer == null || offered != expectedAreaId)
            {
                return AreaPurchaseResult.NotOnOffer;
            }

            if (!RequirementEvaluator.AllMet(this, offer))
            {
                return AreaPurchaseResult.RequirementsNotMet;
            }

            var paid = Ledger.Charge(LandQuote(offer, Prices), Mogul.Simulation.Economy.Finance.FinanceCategory.LandAndPermits);
            if (!paid.IsOk)
            {
                return AreaPurchaseResult.TooExpensive;
            }

            PlayArea.Reveal(offered);
            AreaBought?.Invoke(offered);
            return AreaPurchaseResult.Ok;
        }

        /// <summary>
        /// The land and permit price of an offer as a one-line quote, multiplied by the game's construction prices and
        /// rounded (game-difficulty "Construction prices"; already round in the balance file). Without a price list: the
        /// shipped one, unmultiplied.
        /// </summary>
        public static Quote LandQuote(AreaOffer offer, PriceList prices = null) =>
            (prices ?? BalanceCatalogue.Shipped.Prices).QuoteBuild(new[] { new QuotePart(QuotePartKind.Land, offer.PriceTaler) }, 0, 0);

        /// <summary>What buying <paramref name="offer"/> costs in this game: the price the Expansion panel shows and the purchase books.</summary>
        public long LandPriceTaler(AreaOffer offer) => LandQuote(offer, Prices).TotalTaler;

        private void OnAreaRevealed(string id)
        {
            if (_unlocks.Suspended)
            {
                return;
            }

            _unlocks.Refresh();
            _level.RaiseChanged();
        }

        /// <summary>Closes the day's skier count at a day change and keeps the offer progress current (each step).</summary>
        private void StepProgression(long before, long now)
        {
            if (GameCalendar.DayIndexAt(before) != GameCalendar.DayIndexAt(now))
            {
                DailySkiers.CloseDay();
                Visitors.CloseVisitorDay();
            }

            _unlocks.Refresh();
        }

        /// <summary>Reveals the saved areas into the play area: unknown ids are skipped and logged; no level notice.</summary>
        private void RestoreRevealed(IEnumerable<string> ids)
        {
            foreach (var id in ids)
            {
                if (PlayArea.Definition.Get(id) == null)
                {
                    UnityEngine.Debug.LogWarning($"[Save] The saved area {id} is not on this map; skipped.");
                    continue;
                }

                PlayArea.Reveal(id);
            }
        }

        private Mogul.Simulation.Saving.ProgressionSnapshot CaptureProgression() => new Mogul.Simulation.Saving.ProgressionSnapshot
        {
            RevealedAreas = PlayArea != null ? PlayArea.Revealed.ToList() : (_pendingRevealed ?? Array.Empty<string>()).ToList(),
            BestDailySkiers = DailySkiers.Best,
            TodaySkiers = DailySkiers.TodayIds.ToList(),
            NotifiedAreas = _unlocks.NotifiedAreas.ToList(),
            NextNotificationId = _unlocks.NextNotificationId,
        };

        private void RestoreProgression(Mogul.Simulation.Saving.ProgressionSnapshot snapshot)
        {
            snapshot = snapshot ?? new Mogul.Simulation.Saving.ProgressionSnapshot();
            var revealed = snapshot.RevealedAreas ?? new List<string>();
            if (PlayArea != null)
            {
                PlayArea.ResetToStart();
                RestoreRevealed(revealed);
            }
            else
            {
                _pendingRevealed = revealed.ToArray();
            }

            DailySkiers.Restore(snapshot.BestDailySkiers, snapshot.TodaySkiers);
            _unlocks.Restore(snapshot.NotifiedAreas, snapshot.NextNotificationId);
        }
    }
}
