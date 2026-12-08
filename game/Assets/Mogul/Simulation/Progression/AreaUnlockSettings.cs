using System;
using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Viewing;

namespace Mogul.Simulation.Progression
{
    /// <summary>What an unlock requirement counts (area-unlocks spec "Requirement kinds").</summary>
    public enum RequirementKind
    {
        /// <summary>Lifts built; <see cref="AreaRequirement.Filter"/> may name a family: tow, chair or detachable.</summary>
        Lifts = 0,

        /// <summary>Slopes built.</summary>
        Slopes = 1,

        /// <summary>The best daily skier count so far.</summary>
        DailySkiers = 2,

        /// <summary>Reputation (0–100) of at least the target.</summary>
        Reputation = 3,

        /// <summary>Buildings of one kind built; <see cref="AreaRequirement.Filter"/> is the building's design id.</summary>
        Buildings = 4,

        /// <summary>A research item done; <see cref="AreaRequirement.Filter"/> is its id. Not used by the default table.</summary>
        Research = 5,
    }

    /// <summary>One requirement of an unlock offer: a kind, a target and an optional filter (lift family or building id).</summary>
    public sealed class AreaRequirement
    {
        public const string TowFamily = "tow";
        public const string ChairFamily = "chair";
        public const string DetachableFamily = "detachable";

        public AreaRequirement(RequirementKind kind, int target, string filter = null)
        {
            Kind = kind;
            Target = target;
            Filter = string.IsNullOrEmpty(filter) ? null : filter;
        }

        public RequirementKind Kind { get; }

        public int Target { get; }

        public string Filter { get; }

        /// <summary>The player-facing name of what is counted, e.g. "Chair lifts" or "Best daily skiers".</summary>
        public string Label
        {
            get
            {
                switch (Kind)
                {
                    case RequirementKind.Lifts:
                        switch (Filter)
                        {
                            case TowFamily: return "Tow lifts";
                            case ChairFamily: return "Chair lifts";
                            case DetachableFamily: return "Detachable lifts";
                            default: return "Lifts";
                        }

                    case RequirementKind.Slopes:
                        return "Slopes";
                    case RequirementKind.DailySkiers:
                        return "Best daily skiers";
                    case RequirementKind.Reputation:
                        return "Reputation";
                    case RequirementKind.Buildings:
                        return Mogul.Simulation.Services.ServiceBuildingCatalogue.TryGet(Filter ?? string.Empty, out var design)
                            ? design.Name
                            : Filter ?? "Buildings";
                    default:
                        return "Research: " + Filter;
                }
            }
        }

        public override string ToString() => $"{Kind} {Target}{(Filter != null ? " (" + Filter + ")" : string.Empty)}";
    }

    /// <summary>The unlock offer of one area: its requirements and its land and permit price in whole Taler.</summary>
    public sealed class AreaOffer
    {
        public AreaOffer(string areaId, long priceTaler, IEnumerable<AreaRequirement> requirements)
        {
            AreaId = areaId;
            PriceTaler = priceTaler;
            Requirements = (requirements ?? Enumerable.Empty<AreaRequirement>()).ToArray();
        }

        public string AreaId { get; }

        public long PriceTaler { get; }

        public IReadOnlyList<AreaRequirement> Requirements { get; }
    }

    /// <summary>
    /// The tunable unlock table (game-play-area-unlocks design §2): an offer per lockable area and a title per resort
    /// level. <see cref="Default"/> holds the values of the area-unlocks and resort-level specs; the
    /// <c>AreaUnlockSettings.asset</c> carries the same values for designers.
    /// </summary>
    public sealed class AreaUnlockSettings
    {
        public AreaUnlockSettings(IEnumerable<AreaOffer> offers, IEnumerable<string> levelTitles)
        {
            Offers = (offers ?? Enumerable.Empty<AreaOffer>()).ToArray();
            LevelTitles = (levelTitles ?? Enumerable.Empty<string>()).ToArray();
        }

        public IReadOnlyList<AreaOffer> Offers { get; }

        /// <summary>The title of level 1, 2, … at index 0, 1, ….</summary>
        public IReadOnlyList<string> LevelTitles { get; }

        public AreaOffer OfferFor(string areaId) => Offers.FirstOrDefault(o => o.AreaId == areaId);

        /// <summary>The title of a level (1-based); "Level N" when the table has none.</summary>
        public string TitleOf(int level) =>
            level >= 1 && level <= LevelTitles.Count && !string.IsNullOrEmpty(LevelTitles[level - 1]) ? LevelTitles[level - 1] : "Level " + level;

        /// <summary>
        /// Checks the table against the map (design §2): every reveal-order area has an offer, every offer names a known
        /// area, prices and targets are above 0, and there is a title per area. Throws with the first problem.
        /// </summary>
        public void Validate(PlayAreaDefinition map)
        {
            if (map == null)
            {
                throw new ArgumentNullException(nameof(map));
            }

            foreach (var id in map.RevealOrder)
            {
                if (OfferFor(id) == null)
                {
                    throw new InvalidOperationException($"The unlock settings have no offer for the area {id} ({map.Get(id)?.Name}).");
                }
            }

            foreach (var offer in Offers)
            {
                if (map.Get(offer.AreaId) == null)
                {
                    throw new InvalidOperationException($"The unlock settings have an offer for an unknown area {offer.AreaId}.");
                }

                if (offer.PriceTaler <= 0 || offer.Requirements.Count == 0 || offer.Requirements.Any(r => r.Target <= 0))
                {
                    throw new InvalidOperationException($"The offer for {offer.AreaId} needs a price and requirements with targets above 0.");
                }
            }

            if (LevelTitles.Count < map.Areas.Count)
            {
                throw new InvalidOperationException($"The unlock settings have {LevelTitles.Count} level titles for {map.Areas.Count} areas.");
            }
        }

        /// <summary>The default table (area-unlocks "Default offer values", resort-level "Level titles").</summary>
        public static AreaUnlockSettings Default => new AreaUnlockSettings(new[]
        {
            new AreaOffer("lower-slopes", 750_000, new[]
            {
                new AreaRequirement(RequirementKind.Lifts, 2), new AreaRequirement(RequirementKind.Slopes, 3),
                new AreaRequirement(RequirementKind.DailySkiers, 150), new AreaRequirement(RequirementKind.Reputation, 40),
            }),
            new AreaOffer("west-flank", 1_500_000, new[]
            {
                new AreaRequirement(RequirementKind.Lifts, 4), new AreaRequirement(RequirementKind.Slopes, 6),
                new AreaRequirement(RequirementKind.DailySkiers, 300), new AreaRequirement(RequirementKind.Reputation, 50),
            }),
            new AreaOffer("east-flank", 2_500_000, new[]
            {
                new AreaRequirement(RequirementKind.Lifts, 5), new AreaRequirement(RequirementKind.Lifts, 1, AreaRequirement.ChairFamily),
                new AreaRequirement(RequirementKind.DailySkiers, 500), new AreaRequirement(RequirementKind.Reputation, 60),
            }),
            new AreaOffer("upper-mountain", 4_000_000, new[]
            {
                new AreaRequirement(RequirementKind.DailySkiers, 800),
                new AreaRequirement(RequirementKind.Buildings, 1, Mogul.Simulation.Services.ServiceBuildingCatalogue.MaintenanceGarageId),
                new AreaRequirement(RequirementKind.Buildings, 1, Mogul.Simulation.Services.ServiceBuildingCatalogue.RescueStationId),
                new AreaRequirement(RequirementKind.Reputation, 65),
            }),
            new AreaOffer("summit", 6_000_000, new[]
            {
                new AreaRequirement(RequirementKind.DailySkiers, 1000), new AreaRequirement(RequirementKind.Lifts, 1, AreaRequirement.DetachableFamily),
                new AreaRequirement(RequirementKind.Reputation, 70),
            }),
        }, new[] { "Bunny hill", "Lower mountain", "West flank", "East flank", "Upper mountain", "Full mountain" });
    }
}
