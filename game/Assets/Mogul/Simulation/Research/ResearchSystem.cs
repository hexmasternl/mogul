using System;
using System.Collections.Generic;

namespace Mogul.Simulation.Research
{
    /// <summary>What the research status line says (research-panel spec "Spending and status").</summary>
    public enum ResearchStatus
    {
        Researching,
        PausedNoBudget,
        PausedNoMoney,
        Idle,
    }

    /// <summary>
    /// A research node's state (research-tree spec "Node states"), derived from the research progress. A node is
    /// available when it is <see cref="Off"/> or <see cref="On"/>.
    /// </summary>
    public enum ResearchNodeState
    {
        Locked,
        Off,
        On,
        Invented,
        ComingSoon,
    }

    /// <summary>
    /// The resort's research (game-play-research-parallel-projects design §1, §2): the budget preset, each project's
    /// points, the unassigned points, the switched-on projects, the invented projects and the lack-of-money pause. At
    /// each day change the day's points plus the unassigned points are split evenly over the switched-on projects; a
    /// finished project is invented, its items unlock at once and its extra points are split over the others.
    /// Deterministic: changed only by player commands and by the daily step (<see cref="OnDayEnded"/>), always in
    /// catalogue order.
    /// </summary>
    public sealed partial class ResearchSystem
    {
        /// <summary>Points within this of the need count as reached (design §2).</summary>
        public const double Epsilon = 1e-9;

        private readonly Dictionary<string, double> _points = new Dictionary<string, double>();
        private readonly HashSet<string> _on = new HashSet<string>();
        private readonly List<string> _invented = new List<string>();

        /// <param name="catalogue">The projects; null: the shipped research tree's nodes.</param>
        /// <param name="startSet">The items a new game may build without research; null: the shipped tree's start set (with a test catalogue: none).</param>
        public ResearchSystem(IReadOnlyList<ResearchProject> catalogue = null, IReadOnlyList<string> startSet = null)
        {
            Catalogue = catalogue ?? ResearchCatalogue.All;
            StartSet = startSet ?? (catalogue == null ? ResearchCatalogue.Tree.StartSet : Array.Empty<string>());
            Effects = new ResearchEffects();
        }

        /// <summary>The catalogue items available from the start (research-tree spec "Start set").</summary>
        public IReadOnlyList<string> StartSet { get; }

        /// <summary>The upgrade effect multipliers of the invented projects (game-research-tree design §6).</summary>
        public ResearchEffects Effects { get; }

        /// <summary>The projects this game knows (the catalogue).</summary>
        public IReadOnlyList<ResearchProject> Catalogue { get; }

        /// <summary>The monthly budget preset; a new game starts at None.</summary>
        public ResearchBudget Budget { get; private set; } = ResearchBudget.None;

        /// <summary>The switched-on project ids in catalogue order (research-projects "Switched-on projects").</summary>
        public IReadOnlyList<string> SwitchedOn
        {
            get
            {
                var list = new List<string>(_on.Count);
                if (_on.Count == 0)
                {
                    return list;
                }

                foreach (var project in Catalogue)
                {
                    if (_on.Contains(project.Id))
                    {
                        list.Add(project.Id);
                    }
                }

                return list;
            }
        }

        /// <summary>The invented project ids, in the order they were invented.</summary>
        public IReadOnlyList<string> Invented => _invented;

        /// <summary>Points held while no project was switched on; spread at the next day change (design §2).</summary>
        public double UnassignedPoints { get; private set; }

        /// <summary>True from a day change whose instalment could not be paid until one that could (research-budget "Research never overdraws").</summary>
        public bool PausedForMoney { get; private set; }

        /// <summary>Raised after any change the panel shows (points, budget, status, switched-on projects, inventions).</summary>
        public event Action Changed;

        /// <summary>Raised when a project is invented, after its items unlocked.</summary>
        public event Action<ResearchProject> InventedProject;

        /// <summary>The project with <paramref name="id"/>; null when the catalogue has none.</summary>
        public ResearchProject Find(string id) => ResearchCatalogue.Find(Catalogue, id);

        /// <summary>The points <paramref name="projectId"/> has collected (kept while it is switched off).</summary>
        public double PointsOf(string projectId) =>
            projectId != null && _points.TryGetValue(projectId, out var p) ? p : 0;

        public bool IsInvented(string projectId) => projectId != null && _invented.Contains(projectId);

        /// <summary>Whether research on <paramref name="projectId"/> is switched on.</summary>
        public bool IsOn(string projectId) => projectId != null && _on.Contains(projectId);

        /// <summary>
        /// The node's state (research-tree spec "Node states"): Invented, then On, Coming soon (planned), Off (every
        /// prerequisite invented) and otherwise Locked. Derived, never stored.
        /// </summary>
        public ResearchNodeState StateOf(string projectId)
        {
            var project = Find(projectId);
            return project == null ? ResearchNodeState.Locked
                : IsInvented(projectId) ? ResearchNodeState.Invented
                : IsOn(projectId) ? ResearchNodeState.On
                : project.Planned ? ResearchNodeState.ComingSoon
                : IsAvailable(projectId) ? ResearchNodeState.Off
                : ResearchNodeState.Locked;
        }

        /// <summary>Not planned, not invented, and every prerequisite invented (research-projects "Available and locked projects").</summary>
        public bool IsAvailable(string projectId)
        {
            var project = Find(projectId);
            if (project == null || project.Planned || IsInvented(projectId))
            {
                return false;
            }

            foreach (var pre in project.Prerequisites)
            {
                if (!IsInvented(pre))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Not invented and missing a prerequisite (or planned): it can't be switched on.</summary>
        public bool IsLocked(string projectId) => Find(projectId) != null && !IsInvented(projectId) && !IsAvailable(projectId);

        /// <summary>The prerequisites of <paramref name="projectId"/> not invented yet.</summary>
        public List<ResearchProject> MissingPrerequisites(string projectId)
        {
            var missing = new List<ResearchProject>();
            var project = Find(projectId);
            if (project != null)
            {
                foreach (var pre in project.Prerequisites)
                {
                    if (!IsInvented(pre))
                    {
                        missing.Add(Find(pre) ?? new ResearchProject(pre, pre, string.Empty, 1, null, null));
                    }
                }
            }

            return missing;
        }

        /// <summary>
        /// Whether a buildable item may be built (game-research-tree task 2.2): it is in the start set, a project
        /// that unlocks it is invented, or no project unlocks it (not a researchable item, e.g. a piste). The tree check
        /// makes sure every catalogue item is in the start set or unlocked by exactly one node.
        /// </summary>
        public bool IsUnlocked(string itemId) => LockingProject(itemId) == null;

        /// <summary>The project that still has to be invented before <paramref name="itemId"/> can be built; null when it is unlocked.</summary>
        public ResearchProject LockingProject(string itemId)
        {
            if (itemId != null && Contains(StartSet, itemId))
            {
                return null;
            }

            ResearchProject locking = null;
            foreach (var project in Catalogue)
            {
                if (!Contains(project.Unlocks, itemId))
                {
                    continue;
                }

                if (IsInvented(project.Id))
                {
                    return null;
                }

                locking ??= project;
            }

            return locking;
        }

        /// <summary>The status line (research-panel spec): no budget, then short of money, then nothing switched on.</summary>
        public ResearchStatus Status =>
            Budget == ResearchBudget.None ? ResearchStatus.PausedNoBudget
            : PausedForMoney ? ResearchStatus.PausedNoMoney
            : _on.Count == 0 ? ResearchStatus.Idle
            : ResearchStatus.Researching;

        /// <summary>Sets the budget; it applies from the next instalment. Returns whether it changed.</summary>
        public bool SetBudget(ResearchBudget budget)
        {
            ResearchBudgetPresets.MonthlyTaler(budget); // validates
            if (budget == Budget)
            {
                return false;
            }

            Budget = budget;
            Changed?.Invoke();
            return true;
        }

        /// <summary>
        /// Switches research on <paramref name="projectId"/> on or off (research-projects "Switched-on projects",
        /// research-tree "Prerequisites gate switching on"). On succeeds only for an available project that is off; off
        /// only for a project that is on. The project keeps its points either way. Returns whether anything changed.
        /// </summary>
        public bool SetOn(string projectId, bool on)
        {
            if (on ? !IsAvailable(projectId) || !_on.Add(projectId) : !_on.Remove(projectId ?? string.Empty))
            {
                return false;
            }

            Changed?.Invoke();
            return true;
        }

        /// <summary>
        /// The day change's distribution (design §2, research-projects "Points are split evenly over switched-on
        /// projects"): <paramref name="points"/> plus every unassigned point are split evenly over the switched-on projects
        /// in catalogue order; a project that reaches its need is invented and its extra points are split over the
        /// others; what is left with nothing switched on is held as unassigned points. Called once per day change, also
        /// with 0 points, so held points reach projects switched on since. Raises <see cref="Changed"/> when anything moved.
        /// </summary>
        public void Distribute(double points)
        {
            var pool = Math.Max(0, points) + UnassignedPoints;
            if (pool <= 0 || (_on.Count == 0 && points <= 0))
            {
                return;
            }

            UnassignedPoints = 0;
            var before = _on.Count > 0 ? AvailableIds() : null; // inventions need a switched-on project
            Split(pool);
            if (before != null)
            {
                RaiseNewlyAvailable(before);
            }

            Changed?.Invoke();
        }

        /// <summary>
        /// Marks a project invented at once (tests, development tools and scenarios: design risks "DebugInvent"). It
        /// leaves the switched-on set and raises the same notifications as a finished project, including "New research
        /// available" unless <paramref name="announceNewResearch"/> is false (used when inventing everything at once).
        /// </summary>
        public bool Invent(string projectId, bool announceNewResearch = true)
        {
            var project = Find(projectId);
            if (project == null || project.Planned || IsInvented(projectId))
            {
                return false;
            }

            var before = announceNewResearch ? AvailableIds() : null;
            _on.Remove(projectId);
            MarkInvented(project);
            if (before != null)
            {
                RaiseNewlyAvailable(before);
            }

            Changed?.Invoke();
            return true;
        }

        /// <summary>The ids of the projects available now (not planned, not invented, every prerequisite invented).</summary>
        private HashSet<string> AvailableIds()
        {
            var set = new HashSet<string>();
            foreach (var project in Catalogue)
            {
                if (IsAvailable(project.Id))
                {
                    set.Add(project.Id);
                }
            }

            return set;
        }

        /// <summary>Raises one "New research available" notification for the projects available now but not in <paramref name="before"/> (design §3).</summary>
        private void RaiseNewlyAvailable(HashSet<string> before)
        {
            var names = new List<ResearchProject>();
            foreach (var project in Catalogue)
            {
                if (!before.Contains(project.Id) && IsAvailable(project.Id))
                {
                    names.Add(project);
                }
            }

            if (names.Count > 0)
            {
                RaiseNewResearch(names);
            }
        }

        /// <summary>
        /// Splits <paramref name="pool"/> evenly over the switched-on projects in catalogue order, then invents, in
        /// catalogue order, every switched-on project that reached its need and splits the extra again; what is left with
        /// nothing switched on becomes unassigned (design §2).
        /// </summary>
        private void Split(double pool)
        {
            while (pool > Epsilon && _on.Count > 0)
            {
                var on = SwitchedOn;
                var share = pool / on.Count;
                pool = 0;
                foreach (var id in on)
                {
                    _points[id] = PointsOf(id) + share;
                }

                foreach (var id in on)
                {
                    var project = Find(id);
                    var have = PointsOf(id);
                    if (project == null || have < project.Points - Epsilon)
                    {
                        continue;
                    }

                    pool += Math.Max(0, have - project.Points);
                    _points[id] = project.Points;
                    _on.Remove(id);
                    MarkInvented(project);
                }
            }

            if (pool > 0)
            {
                UnassignedPoints += pool;
            }
        }

        private void MarkInvented(ResearchProject project)
        {
            _invented.Add(project.Id);
            Effects.Apply(project);
            InventedProject?.Invoke(project);
            RaiseInvented(project);
        }

        private static bool Contains(IReadOnlyList<string> list, string value)
        {
            for (var i = 0; i < list.Count; i++)
            {
                if (list[i] == value)
                {
                    return true;
                }
            }

            return false;
        }

        // Kept until the session commands, saving, estimate and panel move to the switched-on set (tasks 2.1 to 5.2).
        [Obsolete("Use SwitchedOn.")]
        public string ActiveId => SwitchedOn.Count > 0 ? SwitchedOn[0] : null;

        [Obsolete("There is no queue any more.")]
        public IReadOnlyList<string> Queue => Array.Empty<string>();

        [Obsolete("There is no queue any more.")]
        public bool QueueFull => false;

        [Obsolete("There is no queue any more.")]
        public bool IsQueued(string projectId) => false;

        [Obsolete("Use IsAvailable.")]
        public bool CanQueue(string projectId) => IsAvailable(projectId) && !IsOn(projectId);

        [Obsolete("Use SetOn.")]
        public bool Start(string projectId) => SetOn(projectId, true);

        [Obsolete("Use SetOn.")]
        public bool Enqueue(string projectId) => SetOn(projectId, true);

        [Obsolete("Use SetOn.")]
        public bool Stop()
        {
            var on = SwitchedOn;
            foreach (var id in on)
            {
                SetOn(id, false);
            }

            return on.Count > 0;
        }

        [Obsolete("There is no queue any more.")]
        public bool RemoveQueued(string projectId) => false;

        [Obsolete("There is no queue any more.")]
        public bool MoveQueued(string projectId, int by) => false;
    }
}
