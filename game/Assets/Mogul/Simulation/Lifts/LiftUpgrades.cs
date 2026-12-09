using System;
using System.Collections.Generic;

namespace Mogul.Simulation.Lifts
{
    /// <summary>The one state an upgrade row in the lift panel shows (lift-upgrades "Upgrades section in the lift panel").</summary>
    public enum LiftUpgradeOffer
    {
        Fitted,
        Locked,
        Needs,

        /// <summary>The lift can't take upgrades now (broken down, closed for safety or under works).</summary>
        Unavailable,
        NotEnoughMoney,
        Buy,
    }

    /// <summary>
    /// The effective figures of one lift's fitted upgrades (game-play-lift-upgrades design §1): spacing, maximum speed,
    /// wear, comfort and running cost factors, and whether covers are fitted. Each lift family reads them when it builds
    /// its loop and clamps its speed; maintenance and running costs multiply their rates by them. The default value is
    /// the same as <see cref="None"/>: no upgrades.
    /// </summary>
    public readonly struct LiftModifiers : IEquatable<LiftModifiers>
    {
        /// <summary>No upgrades: every factor 1, no comfort bonus, no covers.</summary>
        public static readonly LiftModifiers None = default;

        // Stored as given; 0 (the default) reads as 1, so default(LiftModifiers) is None.
        private readonly float _spacing;
        private readonly float _maxSpeed;
        private readonly double _wear;
        private readonly double _runningCost;

        public LiftModifiers(float spacingFactor, float maxSpeedFactor, double wearFactor, float comfortBonus, double runningCostFactor, bool covers)
        {
            _spacing = spacingFactor;
            _maxSpeed = maxSpeedFactor;
            _wear = wearFactor;
            _runningCost = runningCostFactor;
            ComfortBonus = comfortBonus;
            Covers = covers;
        }

        /// <summary>Multiplies the type's nominal carrier spacing (Extra carriers: 0.8).</summary>
        public float SpacingFactor => _spacing > 0f ? _spacing : 1f;

        /// <summary>Multiplies the type's maximum line speed before rounding up to 0.1 m/s (Stronger drive: 1.15).</summary>
        public float MaxSpeedFactor => _maxSpeed > 0f ? _maxSpeed : 1f;

        /// <summary>Multiplies the lift's wear per running hour, on top of the research multiplier.</summary>
        public double WearFactor => _wear > 0.0 ? _wear : 1.0;

        /// <summary>Added to the rider comfort, up to 100.</summary>
        public float ComfortBonus { get; }

        /// <summary>The product of the fitted upgrades' running cost factors.</summary>
        public double RunningCostFactor => _runningCost > 0.0 ? _runningCost : 1.0;

        /// <summary>Weather covers are fitted.</summary>
        public bool Covers { get; }

        /// <summary>The carrier spacing for a type's nominal spacing.</summary>
        public float Spacing(float nominalSpacing) => nominalSpacing * SpacingFactor;

        /// <summary>The maximum line speed for a type's maximum: unchanged without a factor, else rounded up to the next 0.1 m/s.</summary>
        public float MaxSpeed(float typeMaxSpeed) =>
            MaxSpeedFactor == 1f ? typeMaxSpeed : (float)(Math.Ceiling(Math.Round(typeMaxSpeed * (double)MaxSpeedFactor * 10.0, 4)) / 10.0);

        /// <summary>The comfort with the bonus, never above 100.</summary>
        public float Comfort(float baseComfort) => Math.Min(100f, baseComfort + ComfortBonus);

        /// <summary>The figures of the upgrades <paramref name="upgradeIds"/> (unknown ids are ignored); factors multiply.</summary>
        public static LiftModifiers Of(IEnumerable<string> upgradeIds)
        {
            float spacing = 1f, maxSpeed = 1f, comfort = 0f;
            double wear = 1.0, cost = 1.0;
            var covers = false;
            if (upgradeIds != null)
            {
                foreach (var id in upgradeIds)
                {
                    if (!LiftUpgradeCatalogue.TryGet(id, out var u))
                    {
                        continue;
                    }

                    spacing *= u.SpacingFactor;
                    maxSpeed *= u.MaxSpeedFactor;
                    wear *= u.WearFactor;
                    comfort += u.ComfortBonus;
                    cost *= u.RunningCostFactor;
                    covers |= u.FitsCovers;
                }
            }

            return new LiftModifiers(spacing, maxSpeed, wear, comfort, cost, covers);
        }

        /// <summary>
        /// A speed setting kept at its share of the range when the maximum changes (lift-upgrades "Stronger drive"): a lift
        /// at full speed runs at the new maximum, any other setting keeps its place between the minimum and the maximum.
        /// </summary>
        public static float KeepShare(float target, float min, float oldMax, float newMax)
        {
            if (target >= oldMax - 1e-4f || oldMax - min <= 1e-4f)
            {
                return newMax;
            }

            var share = Math.Max(0f, (target - min) / (oldMax - min));
            return min + share * (newMax - min);
        }

        public bool Equals(LiftModifiers other) =>
            SpacingFactor == other.SpacingFactor && MaxSpeedFactor == other.MaxSpeedFactor && WearFactor == other.WearFactor
            && ComfortBonus == other.ComfortBonus && RunningCostFactor == other.RunningCostFactor && Covers == other.Covers;

        public override bool Equals(object obj) => obj is LiftModifiers other && Equals(other);

        public override int GetHashCode() => SpacingFactor.GetHashCode() ^ (MaxSpeedFactor.GetHashCode() * 397) ^ WearFactor.GetHashCode();

        public override string ToString() =>
            $"spacing ×{SpacingFactor}, speed ×{MaxSpeedFactor}, wear ×{WearFactor}, comfort +{ComfortBonus}, cost ×{RunningCostFactor}, covers {Covers}";
    }

    /// <summary>
    /// The upgrades fitted to each lift, keyed by lift id (game-play-lift-upgrades design §1), and the name a replaced lift
    /// keeps (lift-replacement "What a replaced lift keeps"). Owned by the game session; saved per lift.
    /// </summary>
    public sealed class LiftUpgrades
    {
        private readonly SortedDictionary<int, List<string>> _fitted = new SortedDictionary<int, List<string>>();
        private readonly SortedDictionary<int, string> _names = new SortedDictionary<int, string>();

        /// <summary>Raised with the lift id when its fitted upgrades changed.</summary>
        public event Action<int> Changed;

        /// <summary>The ids of the lifts with upgrades fitted, ascending.</summary>
        public IEnumerable<int> LiftIds => _fitted.Keys;

        /// <summary>The ids of the lifts with a kept name, ascending.</summary>
        public IEnumerable<int> NamedLiftIds => _names.Keys;

        /// <summary>The upgrade ids fitted to lift <paramref name="liftId"/>, in the order they were fitted (empty when none).</summary>
        public IReadOnlyList<string> FittedOn(int liftId) =>
            _fitted.TryGetValue(liftId, out var ids) ? (IReadOnlyList<string>)ids : Array.Empty<string>();

        public bool IsFitted(int liftId, string upgradeId) => _fitted.TryGetValue(liftId, out var ids) && ids.Contains(upgradeId);

        /// <summary>The effective figures of lift <paramref name="liftId"/>'s upgrades (<see cref="LiftModifiers.None"/> without any).</summary>
        public LiftModifiers ModifiersOf(int liftId) =>
            _fitted.TryGetValue(liftId, out var ids) ? LiftModifiers.Of(ids) : LiftModifiers.None;

        /// <summary>Fits an upgrade to a lift (once); false when it was already fitted or is unknown.</summary>
        internal bool Fit(int liftId, string upgradeId)
        {
            if (!LiftUpgradeCatalogue.TryGet(upgradeId, out _) || IsFitted(liftId, upgradeId))
            {
                return false;
            }

            if (!_fitted.TryGetValue(liftId, out var ids))
            {
                _fitted[liftId] = ids = new List<string>();
            }

            ids.Add(upgradeId);
            Changed?.Invoke(liftId);
            return true;
        }

        /// <summary>Removes every upgrade from a lift (a replacement drops them).</summary>
        internal void Clear(int liftId)
        {
            if (_fitted.Remove(liftId))
            {
                Changed?.Invoke(liftId);
            }
        }

        /// <summary>The name a replaced lift keeps; null when it has none (its name comes from its type and id).</summary>
        public string NameOf(int liftId) => _names.TryGetValue(liftId, out var name) ? name : null;

        internal void SetName(int liftId, string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                _names.Remove(liftId);
            }
            else
            {
                _names[liftId] = name;
            }
        }

        /// <summary>Puts a lift's upgrades and kept name back as a save recorded them.</summary>
        internal void Restore(int liftId, IEnumerable<string> upgradeIds, string name)
        {
            _fitted.Remove(liftId);
            foreach (var id in upgradeIds ?? Array.Empty<string>())
            {
                Fit(liftId, id);
            }

            SetName(liftId, name);
        }
    }
}
