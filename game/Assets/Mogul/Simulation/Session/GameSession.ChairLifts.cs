using System;
using System.Collections.Generic;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Lifts.Detachable;
using Unity.Mathematics;

namespace Mogul.Simulation.Session
{
    /// <summary>
    /// Chairlifts of both families in the game (chair-lift-build-tool): checking a line against this session's
    /// terrain, lifts, buildings and play area, its price, and adding a built chairlift with its corridor in the lift
    /// occupancy, its trees cleared, its stations connected to the slope zones and its chairs running.
    /// </summary>
    public sealed partial class GameSession
    {
        /// <summary>Raised with the lift id when a fixed-grip or detachable chairlift is built with the build tool.</summary>
        public event Action<int> ChairLiftBuilt;

        /// <summary>Checks a chairlift line without changing anything (for previews).</summary>
        public ChairLinePlan PlanChairLine(IChairLineSpec spec, float2 basePosition, float2 top, IReadOnlyList<float> towers) =>
            ChairLineChecker.Check(spec, basePosition, top, towers, TowTerrain, GondolaSite());

        /// <summary>A chairlift line's price: two stations, the line in whole metres and the corridor trees.</summary>
        public Quote QuoteChairLine(ChairLinePlan plan) => Costs.QuoteLine(plan.Spec.TypeId, plan.Length, plan.ClearedTrees.Length, 2, plan.Levellings);

        /// <summary>Adds a checked chairlift line as a running lift and returns its id.</summary>
        internal int AddChairLift(ChairLinePlan plan)
        {
            var field = Field;
            var line = plan.Line();
            int id;
            if (line is DetachableLiftLine detachable)
            {
                var lift = Lifts.AddDetachableLift(DetachableCablePath.Build(detachable, field), plan.Occupied);
                lift.Start();
                id = lift.Id;
            }
            else
            {
                var lift = Lifts.AddChairLift(ChairCablePath.Build((ChairLiftLine)line, field), plan.Occupied);
                lift.Start();
                id = lift.Id;
            }

            RecordBuilt(Mogul.Simulation.Structures.StructureKind.Lift, id);
            foreach (var tree in plan.ClearedTrees)
            {
                _removedTrees.Add(tree);
            }

            ConnectSlopeZones();
            ChairLiftBuilt?.Invoke(id);
            if (plan.ClearedTrees.Length > 0)
            {
                TreesCleared?.Invoke(plan.ClearedTrees);
            }

            return id;
        }
    }
}

namespace Mogul.Simulation.Lifts.Chair
{
    using Mogul.Simulation.Session;

    /// <summary>What building a chairlift did: the lift id (0 if refused), the checked plan, the price and the payment.</summary>
    public readonly struct BuildChairLiftResult
    {
        public BuildChairLiftResult(int liftId, ChairLinePlan plan, Quote quote = null, Affordability affordability = default)
        {
            LiftId = liftId;
            Plan = plan;
            Quote = quote;
            Affordability = affordability;
        }

        public int LiftId { get; }

        public ChairLinePlan Plan { get; }

        public Quote Quote { get; }

        public Affordability Affordability { get; }

        public bool Built => LiftId > 0;
    }

    /// <summary>
    /// The player's "build this chairlift" (chair-lift-build-tool "Confirm builds the chairlift"), for either family:
    /// checks the line again against the session, so a stale preview never builds an invalid line, refuses a type whose
    /// research is not invented, prices it, charges the balance and adds a running chairlift with its corridor trees
    /// removed. A refused build changes nothing.
    /// </summary>
    public class BuildChairLiftCommandBase
    {
        protected BuildChairLiftCommandBase(IChairLineSpec spec, float2 basePosition, float2 top, IReadOnlyList<float> towers, Quote quote)
        {
            Spec = spec;
            Base = basePosition;
            Top = top;
            Towers = towers;
            Quote = quote;
        }

        public IChairLineSpec Spec { get; }

        public float2 Base { get; }

        public float2 Top { get; }

        public IReadOnlyList<float> Towers { get; }

        public Quote Quote { get; }

        public BuildChairLiftResult Execute(GameSession session)
        {
            var plan = session.PlanChairLine(Spec, Base, Top, Towers);
            if (!plan.IsValid)
            {
                return new BuildChairLiftResult(0, plan);
            }

            var price = session.QuoteChairLine(plan);
            if (!session.IsLiftUnlocked(Spec.TypeId))
            {
                return new BuildChairLiftResult(0, plan, price, new Affordability(AffordabilityKind.Locked, price.TotalTaler, session.BalanceTaler));
            }

            var paid = session.ChargeBuild(price, Quote, Spec.TypeId);
            return paid.IsOk
                ? new BuildChairLiftResult(session.AddChairLift(session.Levelled(plan, plan.Levellings)), plan, price, paid)
                : new BuildChairLiftResult(0, plan, price, paid);
        }
    }

    /// <summary>Builds a fixed-grip chairlift (Double, Triple, Quad).</summary>
    public sealed class BuildChairLiftCommand : BuildChairLiftCommandBase
    {
        public BuildChairLiftCommand(string typeId, float2 basePosition, float2 top, IReadOnlyList<float> towers, Quote quote = null)
            : base(ChairLineSpec.From(ChairLiftCatalogue.Get(typeId)), basePosition, top, towers, quote)
        {
        }
    }
}

namespace Mogul.Simulation.Lifts.Detachable
{
    using Mogul.Simulation.Lifts.Chair;

    /// <summary>Builds a detachable chairlift (Detachable Quad, Six, Eight).</summary>
    public sealed class BuildDetachableLiftCommand : BuildChairLiftCommandBase
    {
        public BuildDetachableLiftCommand(string typeId, float2 basePosition, float2 top, IReadOnlyList<float> towers, Economy.Quote quote = null)
            : base(ChairLineSpec.From(DetachableLiftCatalogue.Get(typeId)), basePosition, top, towers, quote)
        {
        }
    }
}
