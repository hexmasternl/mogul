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
            IReadOnlyList<ResearchEffect> effects, bool planned)
            : base(id, name, ResearchBranches.NameOf(branchKind), points, prerequisites, unlocks, unlocksText, description, effects, planned, false)
        {
            BranchKind = branchKind;
            BranchId = branchId ?? string.Empty;
            CostMonths = costMonths;
        }

        /// <summary>The branch; <see cref="BranchId"/> keeps the file's text so an unknown branch can be reported.</summary>
        public ResearchBranch BranchKind { get; }

        /// <summary>The branch id as written in the file.</summary>
        public string BranchId { get; }

        /// <summary>The cost in months at the Medium budget, as written in the file (0 when the file gives points).</summary>
        public double CostMonths { get; }
    }

    /// <summary>
    /// The research tree (game-research-tree design §1, §4): the version, the start set of catalogue items a new game
    /// may build, and every node in file order. Parsed from JSON; costs in months become research points at the
    /// Medium budget's rate, unless a node gives <c>costPoints</c>.
    /// </summary>
    public sealed class ResearchTree
    {
        /// <summary>Research points one month at the Medium budget buys: Tl 50,000 ÷ Tl 1,000 per point = 50.</summary>
        public static double PointsPerMonthAtMedium =>
            ResearchBudgetPresets.PointsFor(ResearchBudgetPresets.MonthlyTaler(ResearchBudget.Medium));

        private readonly Dictionary<string, ResearchNode> _byId = new Dictionary<string, ResearchNode>();

        public ResearchTree(int version, IReadOnlyList<string> startSet, IReadOnlyList<ResearchNode> nodes)
        {
            Version = version;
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

            var nodes = new List<ResearchNode>();
            foreach (var token in root["nodes"] as JArray ?? new JArray())
            {
                if (!(token is JObject o))
                {
                    continue;
                }

                var branchId = (string)o["branch"] ?? string.Empty;
                ResearchBranches.TryParse(branchId, out var branch);
                var months = (double?)o["costMonths"] ?? 0;
                var points = (double?)o["costPoints"] ?? months * pointsPerMonth;
                var effects = new List<ResearchEffect>();
                foreach (var e in o["effects"] as JArray ?? new JArray())
                {
                    effects.Add(new ResearchEffect((string)e["key"], (double?)e["multiplier"] ?? 1.0));
                }

                nodes.Add(new ResearchNode((string)o["id"] ?? string.Empty, (string)o["name"] ?? string.Empty, branch, branchId, months, points,
                    Strings(o["prerequisites"]), Strings(o["unlocks"]), (string)o["unlocksText"], (string)o["description"], effects,
                    (bool?)o["planned"] ?? false));
            }

            return new ResearchTree((int?)root["version"] ?? 0, Strings(root["startSet"]), nodes);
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
