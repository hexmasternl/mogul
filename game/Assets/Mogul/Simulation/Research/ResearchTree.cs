using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace Mogul.Simulation.Research
{
    /// <summary>The five branches of the research tree, in display order (research-tree spec "Five branches").</summary>
    public enum ResearchBranch
    {
        Lifts = 0,
        PistesAndSnow = 1,
        Hospitality = 2,
        Infrastructure = 3,
        Operations = 4,
    }

    /// <summary>Branch ids (as written in the tree file) and display names.</summary>
    public static class ResearchBranches
    {
        /// <summary>Every branch in order.</summary>
        public static readonly ResearchBranch[] All =
            { ResearchBranch.Lifts, ResearchBranch.PistesAndSnow, ResearchBranch.Hospitality, ResearchBranch.Infrastructure, ResearchBranch.Operations };

        private static readonly string[] Ids = { "lifts", "snow", "hospitality", "infrastructure", "operations" };

        private static readonly string[] Names = { "Lifts", "Pistes & Snow", "Hospitality", "Infrastructure", "Operations" };

        /// <summary>The id used in the tree file ("snow").</summary>
        public static string IdOf(ResearchBranch branch) => Ids[(int)branch];

        /// <summary>The display name ("Pistes & Snow").</summary>
        public static string NameOf(ResearchBranch branch) => Names[(int)branch];

        /// <summary>The branch with file id <paramref name="id"/>; false when there is none.</summary>
        public static bool TryParse(string id, out ResearchBranch branch)
        {
            var i = Array.IndexOf(Ids, id);
            branch = i < 0 ? ResearchBranch.Lifts : (ResearchBranch)i;
            return i >= 0;
        }
    }

    /// <summary>
    /// The size of a research node (research-tree "Research cost follows the node size"): Small, Medium and Large take
    /// their cost from the tree file's size table; a Major node carries its own cost. <see cref="Unknown"/> marks a
    /// missing or unrecognised size for the tree check to report.
    /// </summary>
    public enum ResearchNodeSize
    {
        Unknown = 0,
        Small = 1,
        Medium = 2,
        Large = 3,
        Major = 4,
    }

    /// <summary>Size ids as written in the tree file.</summary>
    public static class ResearchNodeSizes
    {
        private static readonly string[] Ids = { string.Empty, "small", "medium", "large", "major" };

        /// <summary>The id used in the tree file ("small").</summary>
        public static string IdOf(ResearchNodeSize size) => Ids[(int)size];

        /// <summary>The size with file id <paramref name="id"/>; false (and Unknown) when there is none.</summary>
        public static bool TryParse(string id, out ResearchNodeSize size)
        {
            var i = string.IsNullOrEmpty(id) ? -1 : Array.IndexOf(Ids, id);
            size = i <= 0 ? ResearchNodeSize.Unknown : (ResearchNodeSize)i;
            return i > 0;
        }

        /// <summary>Whether <paramref name="size"/> takes its cost from the size table (Small, Medium, Large).</summary>
        public static bool IsTabled(ResearchNodeSize size) =>
            size == ResearchNodeSize.Small || size == ResearchNodeSize.Medium || size == ResearchNodeSize.Large;
    }

    /// <summary>One upgrade effect (game-research-tree design §6): a named simulation value times a multiplier.</summary>
    public readonly struct ResearchEffect
    {
        public ResearchEffect(string key, double multiplier)
        {
            Key = key ?? string.Empty;
            Multiplier = multiplier;
        }

        /// <summary>The effect key, e.g. <c>lift.wear-rate</c>.</summary>
        public string Key { get; }

        public double Multiplier { get; }

        public override string ToString() => $"{Key} × {Multiplier}";
    }

    /// <summary>
    /// One node of the research tree (research-tree spec "One data file defines the tree"): a research project with its
    /// branch, its cost in months at the Medium budget and its planned flag. Immutable.
    /// </summary>
    public sealed class ResearchNode : ResearchProject
    {
        public ResearchNode(string id, string name, ResearchBranch branchKind, string branchId, double costMonths, double points,
            IReadOnlyList<string> prerequisites, IReadOnlyList<string> unlocks, string unlocksText, string description,
            IReadOnlyList<ResearchEffect> effects, bool planned, ResearchNodeSize size = ResearchNodeSize.Major, bool hasOwnCost = true,
            string sizeId = null)
            : base(id, name, ResearchBranches.NameOf(branchKind), points, prerequisites, unlocks, unlocksText, description, effects, planned, false)
        {
            BranchKind = branchKind;
            BranchId = branchId ?? string.Empty;
            CostMonths = costMonths;
            Size = size;
            HasOwnCost = hasOwnCost;
            SizeId = sizeId ?? ResearchNodeSizes.IdOf(size);
        }

        /// <summary>The node's size (research-tree "Research cost follows the node size"); Unknown when missing or not recognised.</summary>
        public ResearchNodeSize Size { get; }

        /// <summary>The size as written in the file (empty when missing), so an unknown size can be reported.</summary>
        public string SizeId { get; }

        /// <summary>Whether the file gave the node its own cost (<c>costMonths</c> or <c>costPoints</c>); only Major nodes may.</summary>
        public bool HasOwnCost { get; }

        /// <summary>The branch; <see cref="BranchId"/> keeps the file's text so an unknown branch can be reported.</summary>
        public ResearchBranch BranchKind { get; }

        /// <summary>The branch id as written in the file.</summary>
        public string BranchId { get; }

        /// <summary>
        /// The cost in months at the Medium budget: the size table's months for a Small, Medium or Large node, else as
        /// written in the file (0 when the file gives only points).
        /// </summary>
        public double CostMonths { get; }
    }

    /// <summary>
    /// The research tree (game-research-tree design §1, §4): the version, the start set of catalogue items a new game
    /// may build, the size cost table, and every node in file order. Parsed from JSON; a Small, Medium or Large node
    /// costs its size's months from the table, a Major node its own <c>costMonths</c>; months become research points at
    /// the Medium budget's rate, unless a Major node gives <c>costPoints</c> (game-research-cost-tiers D1).
    /// </summary>
    public sealed class ResearchTree
    {
        /// <summary>Research points one month at the Medium budget buys: Tl 50,000 ÷ Tl 1,000 per point = 50.</summary>
        public static double PointsPerMonthAtMedium =>
            ResearchBudgetPresets.PointsFor(ResearchBudgetPresets.MonthlyTaler(ResearchBudget.Medium));

        private readonly Dictionary<string, ResearchNode> _byId = new Dictionary<string, ResearchNode>();

        public ResearchTree(int version, IReadOnlyList<string> startSet, IReadOnlyList<ResearchNode> nodes,
            IReadOnlyDictionary<ResearchNodeSize, double> sizeMonths = null)
        {
            Version = version;
            SizeMonths = sizeMonths ?? new Dictionary<ResearchNodeSize, double>();
            StartSet = startSet ?? Array.Empty<string>();
            Nodes = nodes ?? Array.Empty<ResearchNode>();
            foreach (var n in Nodes)
            {
                if (!_byId.ContainsKey(n.Id))
                {
                    _byId.Add(n.Id, n);
                }
            }
        }

        public int Version { get; }

        /// <summary>The size table: months at the Medium budget for Small, Medium and Large (as given in the file).</summary>
        public IReadOnlyDictionary<ResearchNodeSize, double> SizeMonths { get; }

        /// <summary>The catalogue item ids a new game may build without research.</summary>
        public IReadOnlyList<string> StartSet { get; }

        /// <summary>Every node in file order.</summary>
        public IReadOnlyList<ResearchNode> Nodes { get; }

        /// <summary>The node with <paramref name="id"/> (the first, when ids repeat); null when there is none.</summary>
        public ResearchNode Find(string id) => id != null && _byId.TryGetValue(id, out var n) ? n : null;

        /// <summary>The nodes of <paramref name="branch"/> in file order.</summary>
        public List<ResearchNode> NodesIn(ResearchBranch branch)
        {
            var list = new List<ResearchNode>();
            foreach (var n in Nodes)
            {
                if (n.BranchKind == branch)
                {
                    list.Add(n);
                }
            }

            return list;
        }

        /// <summary>
        /// Parses a tree file. Throws <see cref="FormatException"/> when the text is not a tree object; content
        /// mistakes (unknown ids, cycles, zero costs …) are kept for <see cref="ResearchTreeValidator"/> to report.
        /// </summary>
        public static ResearchTree Parse(string json, double pointsPerMonth = -1)
        {
            if (pointsPerMonth < 0)
            {
                pointsPerMonth = PointsPerMonthAtMedium;
            }

            JObject root;
            try
            {
                root = JObject.Parse(json ?? string.Empty);
            }
            catch (Newtonsoft.Json.JsonException e)
            {
                throw new FormatException("The research tree is not valid JSON: " + e.Message, e);
            }

            var sizeMonths = new Dictionary<ResearchNodeSize, double>();
            if (root["sizes"] is JObject sizes)
            {
                foreach (var prop in sizes.Properties())
                {
                    if (ResearchNodeSizes.TryParse(prop.Name, out var tabled) && ResearchNodeSizes.IsTabled(tabled))
                    {
                        sizeMonths[tabled] = (double?)prop.Value ?? 0;
                    }
                }
            }

            var nodes = new List<ResearchNode>();
            foreach (var token in root["nodes"] as JArray ?? new JArray())
            {
                if (!(token is JObject o))
                {
                    continue;
                }

                var branchId = (string)o["branch"] ?? string.Empty;
                ResearchBranches.TryParse(branchId, out var branch);
                var sizeId = (string)o["size"] ?? string.Empty;
                ResearchNodeSizes.TryParse(sizeId, out var size);
                var ownMonths = (double?)o["costMonths"];
                var ownPoints = (double?)o["costPoints"];
                var hasOwnCost = ownMonths.HasValue || ownPoints.HasValue;
                double months;
                double points;
                if (ResearchNodeSizes.IsTabled(size))
                {
                    // A sized node costs its size; an own cost on it is ignored here and reported by the tree check.
                    sizeMonths.TryGetValue(size, out months);
                    points = months * pointsPerMonth;
                }
                else
                {
                    months = ownMonths ?? 0;
                    points = ownPoints ?? months * pointsPerMonth;
                }
                var effects = new List<ResearchEffect>();
                foreach (var e in o["effects"] as JArray ?? new JArray())
                {
                    effects.Add(new ResearchEffect((string)e["key"], (double?)e["multiplier"] ?? 1.0));
                }

                nodes.Add(new ResearchNode((string)o["id"] ?? string.Empty, (string)o["name"] ?? string.Empty, branch, branchId, months, points,
                    Strings(o["prerequisites"]), Strings(o["unlocks"]), (string)o["unlocksText"], (string)o["description"], effects,
                    (bool?)o["planned"] ?? false, size, hasOwnCost, sizeId));
            }

            return new ResearchTree((int?)root["version"] ?? 0, Strings(root["startSet"]), nodes, sizeMonths);
        }

        private static string[] Strings(JToken token)
        {
            var list = new List<string>();
            foreach (var t in token as JArray ?? new JArray())
            {
                list.Add((string)t ?? string.Empty);
            }

            return list.ToArray();
        }
    }
}
