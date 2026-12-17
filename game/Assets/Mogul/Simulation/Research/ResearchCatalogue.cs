using System;
using System.Collections.Generic;

namespace Mogul.Simulation.Research
{
    /// <summary>
    /// One research project as data (research-projects spec "Research project catalogue"): a stable id that never
    /// changes between game versions (saves refer to it), a display name, a branch, the research points it needs, the
    /// projects that must be invented first and the buildable item ids (catalogue ids such as
    /// <c>lift.tow.tbar</c>) it unlocks. Immutable.
    /// </summary>
    public class ResearchProject
    {
        public ResearchProject(string id, string name, string branch, double points, IReadOnlyList<string> prerequisites,
            IReadOnlyList<string> unlocks, string unlocksText = null)
            : this(id, name, branch, points, prerequisites, unlocks, unlocksText, null, null, false, true)
        {
        }

        /// <summary>
        /// The full form used by research tree nodes (game-research-tree design §1). With <paramref name="checkPoints"/>
        /// false a zero or negative cost is kept so the tree check can report it by name.
        /// </summary>
        protected ResearchProject(string id, string name, string branch, double points, IReadOnlyList<string> prerequisites,
            IReadOnlyList<string> unlocks, string unlocksText, string description, IReadOnlyList<ResearchEffect> effects,
            bool planned, bool checkPoints)
        {
            Id = string.IsNullOrEmpty(id) ? throw new ArgumentException("A project needs an id.", nameof(id)) : id;
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Branch = branch ?? string.Empty;
            Points = points > 0 || !checkPoints ? points : throw new ArgumentOutOfRangeException(nameof(points), "A project needs points.");
            Prerequisites = prerequisites ?? Array.Empty<string>();
            Unlocks = unlocks ?? Array.Empty<string>();
            UnlocksText = unlocksText ?? string.Empty;
            Description = description ?? string.Empty;
            Effects = effects ?? Array.Empty<ResearchEffect>();
            Planned = planned;
        }

        /// <summary>What the project is about, for the details card.</summary>
        public string Description { get; }

        /// <summary>The upgrade effects it applies once invented (game-research-tree design §6).</summary>
        public IReadOnlyList<ResearchEffect> Effects { get; }

        /// <summary>A feature not in the game yet: shown as "Coming soon", never startable or queueable.</summary>
        public bool Planned { get; }

        /// <summary>Stable id, the same in every game version (saved).</summary>
        public string Id { get; }

        /// <summary>Display name, e.g. "T-bar lift".</summary>
        public string Name { get; }

        /// <summary>The branch of the research tree, e.g. "Lifts".</summary>
        public string Branch { get; }

        /// <summary>Research points needed to invent it.</summary>
        public double Points { get; }

        /// <summary>Project ids that must be invented before this one is available.</summary>
        public IReadOnlyList<string> Prerequisites { get; }

        /// <summary>The buildable item ids it unlocks (an upgrade-only project lists none).</summary>
        public IReadOnlyList<string> Unlocks { get; }

        /// <summary>What it unlocks in words, for the project card ("T-bar").</summary>
        public string UnlocksText { get; }

        public override string ToString() => Id;
    }

    /// <summary>
    /// The research projects: the nodes of the shipped research tree (game-research-tree design §1), read once from
    /// <c>Content/Resources/Research/research-tree.json</c>. In the editor and development builds a tree that fails
    /// <see cref="ResearchTreeValidator"/> logs an error; release builds trust the tested file.
    /// </summary>
    public static class ResearchCatalogue
    {
        /// <summary>The Resources path of the tree file.</summary>
        public const string TreeResource = "Research/research-tree";

        /// <summary>
        /// The Triple chairlift project's stable id: the root of the Lifts branch and the cheapest Major node that is not
        /// planned (game-research-cost-tiers D2; Small, Medium and Large nodes may cost less).
        /// </summary>
        public const string TripleChairLiftId = "research.lifts.triple-chair";

        private static ResearchTree _shipped;

        /// <summary>The shipped research tree, loaded on first use.</summary>
        public static ResearchTree Tree => _shipped ??= LoadShipped();

        /// <summary>Every project, in tree file order.</summary>
        public static IReadOnlyList<ResearchProject> All => Tree.Nodes;

        private static ResearchTree LoadShipped()
        {
            var asset = UnityEngine.Resources.Load<UnityEngine.TextAsset>(TreeResource);
            if (asset == null)
            {
                throw new InvalidOperationException("The research tree file is missing: Resources/" + TreeResource);
            }

            var tree = ResearchTree.Parse(asset.text);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            var problems = ResearchTreeValidator.Check(tree);
            if (problems.Count > 0)
            {
                UnityEngine.Debug.LogError("The research tree has problems:\n" + string.Join("\n", problems));
            }
#endif
            return tree;
        }

        /// <summary>The project with <paramref name="id"/> in <paramref name="catalogue"/>; null when there is none.</summary>
        public static ResearchProject Find(IReadOnlyList<ResearchProject> catalogue, string id)
        {
            if (id == null)
            {
                return null;
            }

            for (var i = 0; i < catalogue.Count; i++)
            {
                if (catalogue[i].Id == id)
                {
                    return catalogue[i];
                }
            }

            return null;
        }
    }

    /// <summary>The monthly research budget presets (research-budget spec "Monthly budget presets").</summary>
    public enum ResearchBudget
    {
        None = 0,
        Low = 1,
        Medium = 2,
        High = 3,
    }

    /// <summary>
    /// The research money table (design §4): what each preset costs per month and how many Taler buy one research
    /// point, read from the balance file (balance-parameters spec). Balancing research is an edit of that file.
    /// </summary>
    public static class ResearchBudgetPresets
    {
        /// <summary>Taler paid per research point (linear; research-budget spec "Taler become research points").</summary>
        public static double TalerPerPoint => Mogul.Simulation.Economy.BalanceCatalogue.Shipped.Research.TalerPerPoint;

        private static Mogul.Simulation.Economy.ResearchMoney Money => Mogul.Simulation.Economy.BalanceCatalogue.Shipped.Research;

        private static readonly string[] Names = { "None", "Low", "Medium", "High" };

        /// <summary>The presets in display order.</summary>
        public static readonly ResearchBudget[] All = { ResearchBudget.None, ResearchBudget.Low, ResearchBudget.Medium, ResearchBudget.High };

        /// <summary>The monthly amount of <paramref name="budget"/> in Taler.</summary>
        public static long MonthlyTaler(ResearchBudget budget) => Index(budget) switch
        {
            0 => Money.NoneTaler,
            1 => Money.LowTaler,
            2 => Money.MediumTaler,
            _ => Money.HighTaler,
        };

        /// <summary>The preset's name ("Medium").</summary>
        public static string NameOf(ResearchBudget budget) => Names[Index(budget)];

        /// <summary>
        /// The instalment paid at the end of <paramref name="date"/>: the monthly amount ÷ the days in its month, rounded
        /// down, plus the rounding remainder on the month's last day (research-budget spec "Daily instalment").
        /// </summary>
        public static long DailyInstalmentTaler(ResearchBudget budget, DateTime date)
        {
            var monthly = MonthlyTaler(budget);
            var days = DateTime.DaysInMonth(date.Year, date.Month);
            var daily = monthly / days;
            return date.Day == days ? daily + (monthly - daily * days) : daily;
        }

        /// <summary>Research points bought by <paramref name="taler"/>.</summary>
        public static double PointsFor(long taler) => taler / TalerPerPoint;

        private static int Index(ResearchBudget budget)
        {
            var i = (int)budget;
            return i >= 0 && i < Names.Length ? i : throw new ArgumentOutOfRangeException(nameof(budget));
        }
    }
}
