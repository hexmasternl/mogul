using System;
using System.Collections.Generic;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Lifts;
using Mogul.Simulation.Lifts.Gondola;
using Unity.Mathematics;

namespace Mogul.Simulation.Session
{
    /// <summary>
    /// Gondolas in the game (gondola design §4): checking a line against this session's terrain, lifts, buildings,
    /// play area and slopes, its price, and adding a built gondola.
    /// </summary>
    public sealed partial class GameSession
    {
        /// <summary>Raised when a gondola is built.</summary>
        public event Action<GondolaLift> GondolaLiftBuilt;

        /// <summary>The world a gondola line is checked against: built lifts, buildings, the play area and slopes.</summary>
        public GondolaSite GondolaSite() => new GondolaSite
        {
            Lifts = Lifts,
            Buildings = BuildingFootprints(),
            InPlayArea = InPlayArea,
            OnSlope = rect => SlopeInTheWay(rect, Mogul.Simulation.Slopes.SlopeLimits.AerialClearance),
            Levelling = LevellingSite(),
        };

        /// <summary>Checks a gondola line without changing anything (for previews).</summary>
        public GondolaLinePlan PlanGondolaLine(in GondolaLiftType type, float2 basePosition, float2 top, float midAlong, IReadOnlyList<float> towers) =>
            GondolaLineChecker.Check(type, basePosition, top, midAlong, towers, TowTerrain, GondolaSite());

        /// <summary>A gondola line's price: two or three stations, the line in whole metres, the corridor trees.</summary>
        public Quote QuoteGondolaLine(GondolaLinePlan plan) => Costs.QuoteLine(plan.Type.Id, plan.Length, plan.ClearedTrees.Length, plan.StationCount, plan.Levellings);

        internal GondolaLift AddGondolaLift(GondolaLinePlan plan)
        {
            var path = GondolaCablePath.Build(plan.Line(), Field);
            var lift = Lifts.AddGondolaLift(path, plan.Occupied);
            RecordBuilt(Mogul.Simulation.Structures.StructureKind.Lift, lift.Id);
            foreach (var tree in plan.ClearedTrees)
            {
                _removedTrees.Add(tree);
            }

            ConnectSlopeZones();
            GondolaLiftBuilt?.Invoke(lift);
            if (plan.ClearedTrees.Length > 0)
            {
                TreesCleared?.Invoke(plan.ClearedTrees);
            }

            return lift;
        }
    }
}

namespace Mogul.Simulation.Lifts.Gondola
{
    using Mogul.Simulation.Session;

    /// <summary>What building a gondola did: the lift (null if refused), the checked plan, the price and the payment.</summary>
    public readonly struct BuildGondolaLiftResult
    {
        public BuildGondolaLiftResult(GondolaLift lift, GondolaLinePlan plan, Quote quote = null, Affordability affordability = default)
        {
            Lift = lift;
            Plan = plan;
            Quote = quote;
            Affordability = affordability;
        }

        public GondolaLift Lift { get; }

        public GondolaLinePlan Plan { get; }

        public Quote Quote { get; }

        public Affordability Affordability { get; }

        public bool Built => Lift != null;
    }

    /// <summary>
    /// The player's "build this gondola" (gondola-build-tool "Confirm builds the gondola"): checks the line again
    /// against the session, so a stale preview never builds an invalid line, prices it, charges the balance and adds a
    /// running gondola with its corridor trees removed. An invalid, unaffordable or re-priced line changes nothing.
    /// </summary>
    public sealed class BuildGondolaLiftCommand
    {
        public BuildGondolaLiftCommand(string typeId, float2 basePosition, float2 top, float midAlong, IReadOnlyList<float> towers, Quote quote = null)
        {
            TypeId = typeId;
            Base = basePosition;
            Top = top;
            MidAlong = midAlong;
            Towers = towers;
            Quote = quote;
        }

        public string TypeId { get; }

        public float2 Base { get; }

        public float2 Top { get; }

        public float MidAlong { get; }

        public IReadOnlyList<float> Towers { get; }

        public Quote Quote { get; }

        public BuildGondolaLiftResult Execute(GameSession session)
        {
            var plan = session.PlanGondolaLine(GondolaLiftCatalogue.Get(TypeId), Base, Top, MidAlong, Towers);
            if (!plan.IsValid)
            {
                return new BuildGondolaLiftResult(null, plan);
            }

            var price = session.QuoteGondolaLine(plan);
            var paid = session.ChargeBuild(price, Quote, TypeId);
            return paid.IsOk
                ? new BuildGondolaLiftResult(session.AddGondolaLift(session.Levelled(plan, plan.Levellings)), plan, price, paid)
                : new BuildGondolaLiftResult(null, plan, price, paid);
        }
    }
}
