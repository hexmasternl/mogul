using System;
using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Progression;
using UnityEngine;

namespace Mogul.Presentation.Progression
{
    /// <summary>
    /// The tunable unlock table (game-play-area-unlocks design §2): an offer per lockable area (requirements and a land
    /// and permit price) and the resort level titles. <c>Content/Settings/AreaUnlockSettings.asset</c>, next to the play
    /// area settings; <see cref="ResetToDefault"/> fills in the spec values.
    /// </summary>
    [CreateAssetMenu(menuName = "Mogul/Area unlock settings", fileName = "AreaUnlockSettings")]
    public sealed class AreaUnlockSettingsAsset : ScriptableObject
    {
        public const string AssetPath = "Assets/Mogul/Content/Settings/AreaUnlockSettings.asset";

        [Serializable]
        public sealed class Requirement
        {
            public RequirementKind Kind;

            [Min(1)] public int Target = 1;

            [Tooltip("A lift family (tow, chair, detachable) for Lifts, a building design id for Buildings, a research id for Research; else empty.")]
            public string Filter = "";
        }

        [Serializable]
        public sealed class Offer
        {
            public string AreaId;

            [Tooltip("The land and permit price in whole Taler.")]
            public long PriceTaler;

            public List<Requirement> Requirements = new List<Requirement>();
        }

        public List<Offer> Offers = new List<Offer>();

        [Tooltip("The title of level 1, 2, … (one per area).")]
        public List<string> LevelTitles = new List<string>();

        public AreaUnlockSettings ToSettings() => new AreaUnlockSettings(
            Offers.Select(o => new AreaOffer(o.AreaId, o.PriceTaler, o.Requirements.Select(r => new AreaRequirement(r.Kind, r.Target, r.Filter)))),
            LevelTitles);

        /// <summary>Fills in the default table (area-unlocks "Default offer values", resort-level "Level titles").</summary>
        public void ResetToDefault()
        {
            var defaults = AreaUnlockSettings.Default;
            Offers = defaults.Offers.Select(o => new Offer
            {
                AreaId = o.AreaId,
                PriceTaler = o.PriceTaler,
                Requirements = o.Requirements.Select(r => new Requirement { Kind = r.Kind, Target = r.Target, Filter = r.Filter ?? "" }).ToList(),
            }).ToList();
            LevelTitles = defaults.LevelTitles.ToList();
        }
    }
}
