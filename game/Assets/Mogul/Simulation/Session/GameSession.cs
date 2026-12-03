using System;
using System.Collections.Generic;
using Mogul.Simulation.Lifts;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Resort;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Generation;

namespace Mogul.Simulation.Session
{
    /// <summary>
    /// One running game (engine.md §6, minimal for tow lifts design §5): the terrain the lift tools read, the
    /// trees removed so far, the built lifts and the fixed-step clock. Created per game, never a static
    /// singleton; a <c>SimulationRunner</c> in the scene advances it. Later changes extend this object.
    /// </summary>
    public sealed class GameSession
    {
        private readonly ISet<int> _removedTrees;

        /// <param name="towTerrain">Terrain for the tow line solver.</param>
        /// <param name="removedTrees">The removed-tree set <paramref name="towTerrain"/> reads, so cleared trees drop out of later checks.</param>
        public GameSession(ITowTerrain towTerrain, ISet<int> removedTrees)
        {
            TowTerrain = towTerrain ?? throw new ArgumentNullException(nameof(towTerrain));
            _removedTrees = removedTrees ?? throw new ArgumentNullException(nameof(removedTrees));
        }

        /// <summary>A session on a base map's height field and cover.</summary>
        public static GameSession FromMap(HeightField field, MapCover cover)
        {
            var removed = new HashSet<int>();
            return new GameSession(new MapTowTerrain(field, cover, removed), removed);
        }

        public ITowTerrain TowTerrain { get; }

        /// <summary>Indices into <c>MapCover.Trees</c> removed by building, in no particular order.</summary>
        public IEnumerable<int> RemovedTrees => _removedTrees;

        public LiftRegistry Lifts { get; } = new LiftRegistry();

        public FixedStepClock Clock { get; } = new FixedStepClock();

        /// <summary>Raised with the tree indices (ascending) a build removed.</summary>
        public event Action<int[]> TreesCleared;

        /// <summary>Raised after a lift is added to <see cref="Lifts"/>.</summary>
        public event Action<TowLift> TowLiftBuilt;

        /// <summary>The resort's name and file-safe slug (resort-identity spec). "New Resort" until set or renamed.</summary>
        public ResortIdentity Resort { get; private set; } = ResortIdentity.NewGame(Array.Empty<string>());

        /// <summary>Raised when <see cref="Rename"/> changed the name or the slug.</summary>
        public event Action<ResortRenamed> ResortRenamed;

        /// <summary>
        /// Sets the identity without raising <see cref="ResortRenamed"/>: for a new game (made unique against the saved
        /// resorts) and when a saved game is restored.
        /// </summary>
        public void SetResort(ResortIdentity identity) => Resort = identity ?? throw new ArgumentNullException(nameof(identity));

        /// <summary>
        /// Renames the resort (design §1, §4): normalises and validates the name, re-derives the slug and makes it
        /// unique among <paramref name="takenSlugs"/> (the resort's own slug never counts as taken). An invalid name
        /// changes nothing; a rename that changes neither the name nor the slug raises nothing.
        /// </summary>
        public ResortRenameResult Rename(string name, IReadOnlyCollection<string> takenSlugs)
        {
            var issue = ResortName.Validate(name);
            if (issue != ResortNameIssue.Ok)
            {
                return ResortRenameResult.Invalid(issue);
            }

            var normalised = ResortName.Normalise(name);
            var slug = ResortSlug.MakeUnique(ResortSlug.From(normalised), takenSlugs, Resort.Slug);
            var next = new ResortIdentity(normalised, slug);
            if (next.Equals(Resort))
            {
                return ResortRenameResult.Unchanged;
            }

            var previous = Resort;
            Resort = next;
            ResortRenamed?.Invoke(new ResortRenamed(previous, next));
            return ResortRenameResult.Renamed;
        }

        /// <summary>Solves a line against this session's terrain and built lifts without changing anything (for previews).</summary>
        public TowLinePlan PlanTowLine(in TowLiftType type, Unity.Mathematics.float2 basePosition, Unity.Mathematics.float2 topPosition) =>
            TowLineSolver.Solve(new TowLineRequest(type, basePosition, topPosition), TowTerrain, Lifts);

        /// <summary>Advances by <paramref name="gameSeconds"/> of game time in whole fixed steps; returns the steps made.</summary>
        public int Advance(double gameSeconds)
        {
            var steps = Clock.Advance(gameSeconds);
            for (var i = 0; i < steps; i++)
            {
                Step();
            }

            return steps;
        }

        /// <summary>One fixed simulation step.</summary>
        public void Step()
        {
            TowLiftSystem.Step(Lifts.TowLifts, Clock.StepSeconds);
            Mogul.Simulation.Lifts.Chair.ChairLiftSystem.Step(Lifts.ChairLifts, Clock.StepSeconds);
            Mogul.Simulation.Lifts.Detachable.DetachableLiftSystem.Step(Lifts.DetachableLifts, Clock.StepSeconds);
        }

        internal TowLift AddTowLift(TowLinePlan plan)
        {
            var lift = Lifts.Add(plan);
            foreach (var tree in plan.ClearedTrees)
            {
                _removedTrees.Add(tree);
            }

            TowLiftBuilt?.Invoke(lift);
            if (plan.ClearedTrees.Length > 0)
            {
                TreesCleared?.Invoke(plan.ClearedTrees);
            }

            return lift;
        }
    }
}
