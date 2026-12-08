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

        public ResearchSystem(IReadOnlyList<ResearchProject> catalogue = null) =>
            Catalogue = catalogue ?? ResearchCatalogue.All;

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

        /// <summary>Not invented, and every prerequisite invented (research-projects "Available and locked projects").</summary>
        public bool IsAvailable(string projectId)
        {
            var project = Find(projectId);
            if (project == null || IsInvented(projectId))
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
        /// Whether a buildable item may be built (design §4): true when no project unlocks it, or a project that
        /// unlocks it is invented.
        /// </summary>
        public bool IsUnlocked(string itemId) => LockingProject(itemId) == null;

        /// <summary>The project that still has to be invented before <paramref name="itemId"/> can be built; null when it is unlocked.</summary>
        public ResearchProject LockingProject(string itemId)
        {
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

            Activate(projectId);
            Changed?.Invoke();
            return true;
        }

        /// <summary>
        /// Adds an available project to the end of the queue; with no active project it becomes active at once (it
        /// would be the next to run anyway). Refused when the queue is full or the project is active or queued.
        /// </summary>
        public bool Enqueue(string projectId)
        {
            if (!IsAvailable(projectId) || projectId == ActiveId || _queue.Contains(projectId))
            {
                return false;
            }

            if (ActiveId == null)
            {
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

        /// <summary>Takes a project out of the queue; it keeps its points.</summary>
        public bool RemoveQueued(string projectId)
        {
            if (!_queue.Remove(projectId))
            {
                return false;
            }

            Changed?.Invoke();
            return true;
        }

        /// <summary>Moves a queued project <paramref name="by"/> places (−1 up, +1 down); false at the ends.</summary>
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
            Changed?.Invoke();
            return true;
        }

        /// <summary>
        /// Stops the active project (it keeps its points); the first queued project becomes active, so research is
        /// idle only when the queue is empty.
        /// </summary>
        public bool Stop()
        {
            if (ActiveId == null)
            {
                return false;
            }

            ActiveId = null;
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
            if (project == null || IsInvented(projectId))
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
