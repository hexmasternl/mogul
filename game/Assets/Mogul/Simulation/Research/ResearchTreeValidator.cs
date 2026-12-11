using System;
using System.Collections.Generic;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Lifts.CableCar;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Lifts.Detachable;
using Mogul.Simulation.Lifts.Gondola;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Services;
using Mogul.Simulation.Services.FoodAndDrink;
using Mogul.Simulation.Services.SkiSchool;
using Mogul.Simulation.Visitors;

namespace Mogul.Simulation.Research
{
    /// <summary>Every buildable catalogue item id research can lock (game-research-tree design §2).</summary>
    public static class ResearchItems
    {
        /// <summary>The ids of every built catalogue: lifts, apartments, hotels, venues, service buildings, ski school and the parking lot.</summary>
        public static List<string> CatalogueIds()
        {
            var ids = new List<string>();
            foreach (var t in TowLiftCatalogue.All)
            {
                ids.Add(t.Id);
            }

            foreach (var t in ChairLiftCatalogue.All)
            {
                ids.Add(t.Id);
            }

            foreach (var t in DetachableLiftCatalogue.All)
            {
                ids.Add(t.Id);
            }

            foreach (var t in GondolaLiftCatalogue.All)
            {
                ids.Add(t.Id);
            }

            foreach (var t in CableCarCatalogue.All)
            {
                ids.Add(t.Id);
            }

            foreach (var d in ApartmentCatalogue.All)
            {
                ids.Add(d.Id);
            }

            foreach (var d in HotelCatalogue.All)
            {
                ids.Add(d.Id);
            }

            foreach (var d in VenueCatalogue.All)
            {
                ids.Add(d.Id);
            }

            foreach (var d in ServiceBuildingCatalogue.All)
            {
                ids.Add(d.Id);
            }

            ids.Add(SkiSchoolCatalogue.SkiGardenId);
            ids.Add(SkiSchoolCatalogue.SkiSchoolId);
            ids.Add(ParkingLotDesign.Id);
            ids.Add(Mogul.Simulation.Infrastructure.InfrastructureItems.Road); // game-play-parking-roads-shuttle (design D9)
            ids.Add(Mogul.Simulation.Infrastructure.InfrastructureItems.BusStop);
            ids.Add(Mogul.Simulation.Infrastructure.InfrastructureItems.ShuttleLine);
            foreach (var u in Mogul.Simulation.Lifts.LiftUpgradeCatalogue.All)
            {
                ids.Add(u.Id); // lift upgrades are unlocked like catalogue items (game-play-lift-upgrades design §6)
            }

            ids.Add(Mogul.Simulation.Grooming.GroomingRules.WinchConversionItemId); // the winch groomer conversion (game-play-piste-grooming)

            return ids;
        }
    }

    /// <summary>The upgrade effect keys the simulation reads (game-research-tree design §6).</summary>
    public static class ResearchEffectKeys
    {
        /// <summary>Multiplies every lift's wear per running hour.</summary>
        public const string LiftWearRate = "lift.wear-rate";

        /// <summary>Multiplies a mechanic's service and repair time when the work starts.</summary>
        public const string MechanicWorkTime = "mechanic.work-time";

        /// <summary>Multiplies every groomer's hectares per hour (game-play-piste-grooming).</summary>
        public const string GroomerSpeed = "groomer.speed";

        /// <summary>Every known key.</summary>
        public static readonly string[] All = { LiftWearRate, MechanicWorkTime, GroomerSpeed };
    }

    /// <summary>
    /// Checks a research tree (research-tree spec "The tree is consistent"): unique ids, known prerequisites, no
    /// cycles, known branches, known unlock ids on nodes that are not planned, every catalogue item reachable exactly
    /// once (start set or one node), known effect keys, positive costs, and something to gain on every node that is
    /// not planned. Each problem names the node or item.
    /// </summary>
    public static class ResearchTreeValidator
    {
        /// <summary>The problems in <paramref name="tree"/> (empty when it is consistent), against <paramref name="catalogueIds"/> (default: every catalogue).</summary>
        public static List<string> Check(ResearchTree tree, IReadOnlyCollection<string> catalogueIds = null, IReadOnlyCollection<string> effectKeys = null)
        {
            if (tree == null)
            {
                throw new ArgumentNullException(nameof(tree));
            }

            var known = new HashSet<string>(catalogueIds ?? (IReadOnlyCollection<string>)ResearchItems.CatalogueIds());
            var effects = new HashSet<string>(effectKeys ?? ResearchEffectKeys.All);
            var problems = new List<string>();
            var ids = new HashSet<string>();
            foreach (var n in tree.Nodes)
            {
                if (!ids.Add(n.Id))
                {
                    problems.Add($"Duplicate node id {n.Id}.");
                }
            }

            var unlockedBy = new Dictionary<string, string>();
            foreach (var item in tree.StartSet)
            {
                if (!known.Contains(item))
                {
                    problems.Add($"Start set item {item} is not a known catalogue item.");
                }

                if (!unlockedBy.ContainsKey(item))
                {
                    unlockedBy.Add(item, "the start set");
                }
            }

            foreach (var n in tree.Nodes)
            {
                if (!ResearchBranches.TryParse(n.BranchId, out _))
                {
                    problems.Add($"Node {n.Id} has an unknown branch '{n.BranchId}'.");
                }

                if (!(n.Points > 0))
                {
                    problems.Add($"Node {n.Id} has no positive cost.");
                }

                foreach (var pre in n.Prerequisites)
                {
                    if (!ids.Contains(pre))
                    {
                        problems.Add($"Node {n.Id} needs an unknown node {pre}.");
                    }
                }

                foreach (var e in n.Effects)
                {
                    if (!effects.Contains(e.Key))
                    {
                        problems.Add($"Node {n.Id} has an unknown effect {e.Key}.");
                    }
                    else if (!(e.Multiplier > 0))
                    {
                        problems.Add($"Node {n.Id} has a non-positive multiplier for {e.Key}.");
                    }
                }

                if (n.Planned)
                {
                    continue;
                }

                if (n.Unlocks.Count == 0 && n.Effects.Count == 0)
                {
                    problems.Add($"Node {n.Id} unlocks nothing and has no effect.");
                }

                foreach (var item in n.Unlocks)
                {
                    if (!known.Contains(item))
                    {
                        problems.Add($"Node {n.Id} unlocks an unknown item {item}.");
                    }
                    else if (unlockedBy.TryGetValue(item, out var other))
                    {
                        problems.Add($"Item {item} is unlocked twice: by {other} and by {n.Id}.");
                    }
                    else
                    {
                        unlockedBy.Add(item, n.Id);
                    }
                }
            }

            foreach (var item in known)
            {
                if (!unlockedBy.ContainsKey(item))
                {
                    problems.Add($"Item {item} is not reachable: not in the start set and unlocked by no node.");
                }
            }

            foreach (var cycle in Cycles(tree))
            {
                problems.Add($"Prerequisite cycle: {string.Join(" → ", cycle)}.");
            }

            return problems;
        }

        /// <summary>Each prerequisite cycle once, as the node ids along it (first id repeated at the end).</summary>
        private static List<List<string>> Cycles(ResearchTree tree)
        {
            var cycles = new List<List<string>>();
            var state = new Dictionary<string, int>(); // 1 visiting, 2 done
            var path = new List<string>();
            foreach (var n in tree.Nodes)
            {
                Visit(tree, n.Id, state, path, cycles);
            }

            return cycles;
        }

        private static void Visit(ResearchTree tree, string id, Dictionary<string, int> state, List<string> path, List<List<string>> cycles)
        {
            state.TryGetValue(id, out var s);
            if (s == 2)
            {
                return;
            }

            if (s == 1)
            {
                var from = path.IndexOf(id);
                var cycle = path.GetRange(from, path.Count - from);
                cycle.Add(id);
                cycles.Add(cycle);
                return;
            }

            var node = tree.Find(id);
            if (node == null)
            {
                return;
            }

            state[id] = 1;
            path.Add(id);
            foreach (var pre in node.Prerequisites)
            {
                Visit(tree, pre, state, path, cycles);
            }

            path.RemoveAt(path.Count - 1);
            state[id] = 2;
        }
    }
}
