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

    /// <summary>A research node's state (research-tree spec "Node states"), derived from the research progress.</summary>
    public enum ResearchNodeState
    {
        Locked,
        Available,
        Queued,
        InProgress,
        Invented,
        ComingSoon,
    }

    /// <summary>
    /// The resort's research (game-play-research-panel design §1, §4): the budget preset, each project's points, the
    /// unassigned points, the active project and a queue of up to <see cref="MaxQueue"/>, the invented projects and
    /// the lack-of-money pause. Points flow into the active project; a finished project is invented, its items
    /// unlock at once and the extra points carry over to the next queued project. Deterministic: changed only by
    /// player commands and by the daily step (<see cref="OnDayEnded"/>).
    /// </summary>
    public sealed partial class ResearchSystem
    {
        /// <summary>How many projects may wait behind the active one.</summary>
        public const int MaxQueue = 3;

        /// <summary>Points within this of the need count as reached (design §2).</summary>
        public const double Epsilon = 1e-9;

        private readonly Dictionary<string, double> _points = new Dictionary<string, double>();
        private readonly List<string> _queue = new List<string>();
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

        /// <summary>The active project's id; null when none is active.</summary>
        public string ActiveId { get; private set; }

        /// <summary>The queued project ids in order.</summary>
        public IReadOnlyList<string> Queue => _queue;

        /// <summary>The invented project ids, in the order they were invented.</summary>
        public IReadOnlyList<string> Invented => _invented;

        /// <summary>Points earned while no project was active, given to the next project that becomes active.</summary>
        public double UnassignedPoints { get; private set; }

        /// <summary>True from a day change whose instalment could not be paid until one that could (research-budget "Research never overdraws").</summary>
        public bool PausedForMoney { get; private set; }

        /// <summary>Raised after any change the panel shows (points, budget, status, active project, queue, inventions).</summary>
        public event Action Changed;

        /// <summary>Raised when a project is invented, after its items unlocked.</summary>
        public event Action<ResearchProject> InventedProject;

        /// <summary>The project with <paramref name="id"/>; null when the catalogue has none.</summary>
        public ResearchProject Find(string id) => ResearchCatalogue.Find(Catalogue, id);

        /// <summary>The points <paramref name="projectId"/> has collected (kept while it is not active).</summary>
        public double PointsOf(string projectId) =>
            projectId != null && _points.TryGetValue(projectId, out var p) ? p : 0;

        public bool IsInvented(string projectId) => projectId != null && _invented.Contains(projectId);

        public bool IsQueued(string projectId) => projectId != null && _queue.Contains(projectId);

        /// <summary>
        /// The node's state (research-tree spec "Node states"): Invented, then In progress, Queued, Coming soon (planned),
        /// Available (every prerequisite invented) and otherwise Locked. Derived, never stored.
        /// </summary>
        public ResearchNodeState StateOf(string projectId)
        {
            var project = Find(projectId);
            return project == null ? ResearchNodeState.Locked
                : IsInvented(projectId) ? ResearchNodeState.Invented
                : projectId == ActiveId ? ResearchNodeState.InProgress
                : IsQueued(projectId) ? ResearchNodeState.Queued
                : project.Planned ? ResearchNodeState.ComingSoon
                : IsAvailable(projectId) ? ResearchNodeState.Available
                : ResearchNodeState.Locked;
        }

        /// <summary>Whether <paramref name="projectId"/> may become the active project: not planned, not invented, every prerequisite invented.</summary>
        public bool CanStart(string projectId) => IsAvailable(projectId);

        /// <summary>
        /// Whether <paramref name="projectId"/> may be queued (research-tree spec "Prerequisites gate starting and
        /// queueing"): not planned, not invented, not active or queued already, and every prerequisite invented, active
        /// or queued (the new entry goes to the end, so every queued node is ahead of it). The queue size is checked
        /// separately (<see cref="QueueFull"/>).
        /// </summary>
        public bool CanQueue(string projectId)
        {
            var project = Find(projectId);
            if (project == null || project.Planned || IsInvented(projectId) || projectId == ActiveId || IsQueued(projectId))
            {
                return false;
            }

            foreach (var pre in project.Prerequisites)
            {
                if (!IsInvented(pre) && pre != ActiveId && !IsQueued(pre))
                {
                    return false;
                }
            }

            return true;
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

        /// <summary>Not invented and missing a prerequisite: it can't be started or queued.</summary>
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

        /// <summary>The status line (research-panel spec): no budget, then short of money, then no project.</summary>
        public ResearchStatus Status =>
            Budget == ResearchBudget.None ? ResearchStatus.PausedNoBudget
            : PausedForMoney ? ResearchStatus.PausedNoMoney
            : ActiveId == null ? ResearchStatus.Idle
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
        /// Makes an available project active (research-projects "Start replaces the active project"): the previous
        /// active project keeps its points and goes to the front of the queue, or out of the queue when it is full.
        /// Unassigned points go to the new project. Returns whether anything changed.
        /// </summary>
        public bool Start(string projectId)
        {
            if (!IsAvailable(projectId) || projectId == ActiveId)
            {
                return false;
            }

            _queue.Remove(projectId);
            if (ActiveId != null && _queue.Count < MaxQueue)
            {
                _queue.Insert(0, ActiveId);
            }
            else if (ActiveId != null)
            {
                RemoveDependants(ActiveId);
            }

            Activate(projectId);
            Changed?.Invoke();
            return true;
        }

        /// <summary>
        /// Adds a queueable project (<see cref="CanQueue"/>) to the end of the queue; with no active project it becomes
        /// active at once (it would be the next to run anyway). Refused when the queue is full.
        /// </summary>
        public bool Enqueue(string projectId)
        {
            if (!CanQueue(projectId))
            {
                return false;
            }

            if (ActiveId == null)
            {
                if (!CanStart(projectId))
                {
                    return false;
                }

                Activate(projectId);
            }
            else if (_queue.Count >= MaxQueue)
            {
                return false;
            }
            else
            {
                _queue.Add(projectId);
            }

            Changed?.Invoke();
            return true;
        }

        /// <summary>Whether another project can be queued now.</summary>
        public bool QueueFull => ActiveId != null && _queue.Count >= MaxQueue;

        /// <summary>Takes a project out of the queue; it keeps its points. Queued projects that need it leave the queue too.</summary>
        public bool RemoveQueued(string projectId)
        {
            if (!_queue.Remove(projectId))
            {
                return false;
            }

            RemoveDependants(projectId);
            Changed?.Invoke();
            return true;
        }

        /// <summary>
        /// Moves a queued project <paramref name="by"/> places (−1 up, +1 down); false at the ends, and when it would
        /// put a project ahead of a queued prerequisite.
        /// </summary>
        public bool MoveQueued(string projectId, int by)
        {
            var from = _queue.IndexOf(projectId);
            var to = from + by;
            if (from < 0 || by == 0 || to < 0 || to >= _queue.Count)
            {
                return false;
            }

            _queue.RemoveAt(from);
            _queue.Insert(to, projectId);
            if (!QueueInOrder())
            {
                _queue.RemoveAt(to);
                _queue.Insert(from, projectId);
                return false;
            }

            Changed?.Invoke();
            return true;
        }

        /// <summary>Whether every queued project's prerequisites are invented, active or earlier in the queue.</summary>
        private bool QueueInOrder()
        {
            for (var i = 0; i < _queue.Count; i++)
            {
                var project = Find(_queue[i]);
                if (project == null)
                {
                    continue;
                }

                foreach (var pre in project.Prerequisites)
                {
                    var at = _queue.IndexOf(pre);
                    if (!IsInvented(pre) && pre != ActiveId && (at < 0 || at > i))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        /// <summary>Removes every queued project that needs <paramref name="projectId"/>, directly or through another queued one.</summary>
        private void RemoveDependants(string projectId)
        {
            for (var i = 0; i < _queue.Count; i++)
            {
                var project = Find(_queue[i]);
                if (project != null && Contains(project.Prerequisites, projectId))
                {
                    var gone = _queue[i];
                    _queue.RemoveAt(i);
                    RemoveDependants(gone);
                    i = -1;
                }
            }
        }

        /// <summary>
        /// Stops the active project (it keeps its points); the first queued project becomes active, so research is
        /// idle only when the queue is empty. Queued projects that need the stopped one leave the queue.
        /// </summary>
        public bool Stop()
        {
            if (ActiveId == null)
            {
                return false;
            }

            var stopped = ActiveId;
            ActiveId = null;
            RemoveDependants(stopped);
            ActivateNextQueued();
            Changed?.Invoke();
            return true;
        }

        /// <summary>
        /// Adds research points (research-projects "Points flow into the active project"): to the active project, or
        /// unassigned when none is active. A project that reaches its need is invented and the rest carries over.
        /// </summary>
        public void AddPoints(double points)
        {
            if (points <= 0)
            {
                return;
            }

            if (ActiveId == null)
            {
                UnassignedPoints += points;
            }
            else
            {
                _points[ActiveId] = PointsOf(ActiveId) + points;
                CompleteActive();
            }

            Changed?.Invoke();
        }

        /// <summary>
        /// Marks a project invented at once (tests, development tools and scenarios: design risks "DebugInvent").
        /// An active or queued project leaves the queue; the next queued one becomes active.
        /// </summary>
        public bool Invent(string projectId)
        {
            var project = Find(projectId);
            if (project == null || project.Planned || IsInvented(projectId))
            {
                return false;
            }

            _queue.Remove(projectId);
            if (ActiveId == projectId)
            {
                ActiveId = null;
            }

            MarkInvented(project);
            if (ActiveId == null)
            {
                ActivateNextQueued();
            }

            Changed?.Invoke();
            return true;
        }

        private void Activate(string projectId)
        {
            ActiveId = projectId;
            if (UnassignedPoints > 0)
            {
                _points[projectId] = PointsOf(projectId) + UnassignedPoints;
                UnassignedPoints = 0;
            }

            CompleteActive();
        }

        private void ActivateNextQueued()
        {
            while (ActiveId == null && _queue.Count > 0)
            {
                var next = _queue[0];
                _queue.RemoveAt(0);
                if (IsAvailable(next))
                {
                    Activate(next);
                }
                else
                {
                    RemoveDependants(next);
                }
            }
        }

        /// <summary>Invents the active project while it has its points, carrying the rest over (design §1).</summary>
        private void CompleteActive()
        {
            while (ActiveId != null)
            {
                var project = Find(ActiveId);
                var have = PointsOf(ActiveId);
                if (project == null || have < project.Points - Epsilon)
                {
                    return;
                }

                var extra = Math.Max(0, have - project.Points);
                _points[ActiveId] = project.Points;
                ActiveId = null;
                MarkInvented(project);
                UnassignedPoints += extra;
                ActivateNextQueued();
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
    }
}
