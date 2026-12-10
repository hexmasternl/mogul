using System;
using System.Collections.Generic;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Lifts.Cable;
using Mogul.Simulation.Lifts.CableCar;
using Unity.Mathematics;

namespace Mogul.Simulation.Session
{
    /// <summary>
    /// Cable cars in the game (cable car design §4, §8): checking a line against this session's terrain, lifts,
    /// buildings, play area and slopes, the tower suggestion, the price, and adding a built cable car with the trees and
    /// rocks in its footprints and approaches removed.
    /// </summary>
    public sealed partial class GameSession
    {
        /// <summary>Raised when a cable car is built.</summary>
        public event Action<CableCar> CableCarBuilt;

        /// <summary>The world a cable car line is checked against: built lifts and their cables, buildings, the play area and slopes.</summary>
        public CableCarSite CableCarSite() => new CableCarSite
        {
            Lifts = Lifts,
            Buildings = BuildingFootprints(),
            InPlayArea = InPlayArea,
            OnSlope = rect => SlopeInTheWay(rect, Mogul.Simulation.Slopes.SlopeLimits.AerialClearance),
            Cables = LiftCables(),
            Levelling = LevellingSite(),
        };

        /// <summary>
        /// Checks a cable car line without changing anything (for previews): with the game's suggested towers when
        /// <paramref name="towers"/> is null, else with towers at those places and their heights chosen again.
        /// </summary>
        public CableCarLinePlan PlanCableCarLine(in CableCarType type, float2 basePlatform, float2 topPlatform, IReadOnlyList<float> towers) =>
            CableCarLineSolver.Plan(type, basePlatform, topPlatform, towers, TowTerrain, CableCarSite());

        /// <summary>Checks a cable car line with the towers exactly as given (positions and heights).</summary>
        public CableCarLinePlan CheckCableCarLine(in CableCarType type, float2 basePlatform, float2 topPlatform, IReadOnlyList<CableCarTower> towers) =>
            CableCarLineSolver.Check(type, basePlatform, topPlatform, towers, TowTerrain, CableCarSite());

        /// <summary>A base station spot on its own (step 1).</summary>
        public List<CableCarLineIssue> CheckCableCarBase(float2 basePlatform) => CableCarLineSolver.CheckBase(basePlatform, TowTerrain, CableCarSite());

        /// <summary>A cable car's price: two stations (rock clearing included), the line in whole metres, the trees.</summary>
        public Quote QuoteCableCarLine(CableCarLinePlan plan) =>
            Costs.QuoteLine(plan.Type.Id, plan.Length, plan.ClearedTrees.Length, 2, plan.Levellings, plan.ClearedRocks);

        /// <summary>The built lifts' cables as polylines about 5 m apart (x, altitude, z), for crossing checks.</summary>
        public List<IReadOnlyList<float3>> LiftCables(int exceptLiftId = -1)
        {
            var cables = new List<IReadOnlyList<float3>>();
            foreach (var l in Lifts.TowLifts) if (l.Id != exceptLiftId) cables.Add(Sampled(l.Path.Loop));
            foreach (var l in Lifts.ChairLifts) if (l.Id != exceptLiftId) cables.Add(Sampled(l.Loop));
            foreach (var l in Lifts.DetachableLifts) if (l.Id != exceptLiftId) cables.Add(Sampled(l.Loop));
            foreach (var l in Lifts.GondolaLifts) if (l.Id != exceptLiftId) cables.Add(Sampled(l.Loop));
            foreach (var c in Lifts.CableCars)
            {
                if (c.Id == exceptLiftId)
                {
                    continue;
                }

                var points = new List<float3>();
                var lh = c.Line.HorizontalLength;
                for (var a = 0f; a <= lh; a += 5f)
                {
                    var p = c.Line.TrackPoint(0f, a);
                    points.Add(new float3(p.x, c.Path.RopeAt(a), p.y));
                }

                cables.Add(points);
            }

            return cables;
        }

        private static IReadOnlyList<float3> Sampled(CableLoopPath loop)
        {
            var points = new List<float3>();
            var stride = math.max(1, (int)(5f / CableLoopPath.MaxSampleSpacing));
            for (var i = 0; i < loop.SampleCount; i += stride)
            {
                points.Add(loop.SampleAt(i));
            }

            points.Add(loop.SampleAt(loop.SampleCount - 1));
            return points;
        }

        internal CableCar AddCableCar(CableCarLinePlan plan)
        {
            var car = Lifts.AddCableCar(CableCarPath.Build(plan.Line(), TowTerrain), plan.Occupied);
            RecordBuilt(Mogul.Simulation.Structures.StructureKind.Lift, car.Id);
            foreach (var tree in plan.ClearedTrees)
            {
                _removedTrees.Add(tree);
            }

            var rocks = new List<int>();
            foreach (var rock in plan.ClearedRocks)
            {
                if (_removedRocks.Add(rock))
                {
                    rocks.Add(rock);
                }
            }

            ConnectSlopeZones();
            CableCarBuilt?.Invoke(car);
            if (plan.ClearedTrees.Length > 0)
            {
                TreesCleared?.Invoke(plan.ClearedTrees);
            }

            if (rocks.Count > 0)
            {
                RocksCleared?.Invoke(rocks.ToArray());
            }

            return car;
        }
    }
}

namespace Mogul.Simulation.Lifts.CableCar
{
    using Mogul.Simulation.Economy;
    using Mogul.Simulation.Session;

    /// <summary>What building a cable car did: the cable car (null if refused), the checked plan, the price and the payment.</summary>
    public readonly struct BuildCableCarResult
    {
        public BuildCableCarResult(CableCar car, CableCarLinePlan plan, Quote quote = null, Affordability affordability = default)
        {
            CableCar = car;
            Plan = plan;
            Quote = quote;
            Affordability = affordability;
        }

        public CableCar CableCar { get; }

        public CableCarLinePlan Plan { get; }

        public Quote Quote { get; }

        public Affordability Affordability { get; }

        public bool Built => CableCar != null;
    }

    /// <summary>
    /// The player's "build this cable car" (cable-car-build-tool "Confirm builds the cable car"): checks the line again
    /// with the previewed towers, so a stale preview never builds an invalid line, prices it, charges the balance and
    /// adds a running cable car with the trees and rocks in its footprints and approaches removed. An invalid,
    /// unaffordable or re-priced line changes nothing.
    /// </summary>
    public sealed class BuildCableCarCommand
    {
        public BuildCableCarCommand(string typeId, float2 basePlatform, float2 topPlatform, IReadOnlyList<CableCarTower> towers, Quote quote = null)
        {
            TypeId = typeId;
            Base = basePlatform;
            Top = topPlatform;
            Towers = towers;
            Quote = quote;
        }

        public string TypeId { get; }

        public float2 Base { get; }

        public float2 Top { get; }

        public IReadOnlyList<CableCarTower> Towers { get; }

        public Quote Quote { get; }

        public BuildCableCarResult Execute(GameSession session)
        {
            var plan = session.CheckCableCarLine(CableCarCatalogue.Get(TypeId), Base, Top, Towers);
            if (!plan.IsValid)
            {
                return new BuildCableCarResult(null, plan);
            }

            var price = session.QuoteCableCarLine(plan);
            var paid = session.ChargeBuild(price, Quote, TypeId);
            return paid.IsOk
                ? new BuildCableCarResult(session.AddCableCar(session.Levelled(plan, plan.Levellings)), plan, price, paid)
                : new BuildCableCarResult(null, plan, price, paid);
        }
    }
}
