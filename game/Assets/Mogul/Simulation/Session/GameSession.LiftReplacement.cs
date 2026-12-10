using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Buildings;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Lifts;
using Mogul.Simulation.Lifts.CableCar;
using Mogul.Simulation.Lifts.Gondola;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Structures;
using Unity.Mathematics;

namespace Mogul.Simulation.Session
{
    /// <summary>
    /// Replacing a lift by a larger type on its line (game-play-lift-upgrades design §4, lift-replacement spec): the
    /// eligible types, the preview on the existing stations with the old lift left out of the checks, confirming it
    /// (paid at once, then works), and building the new lift under the same id and name when the works finish.
    /// </summary>
    public sealed partial class GameSession
    {
        /// <summary>The types lift <paramref name="liftId"/> may be replaced by, in tier order (locked ones included).</summary>
        public List<string> ReplacementTargets(int liftId)
        {
            var typeId = Lifts.TypeIdOf(liftId);
            return typeId == null ? new List<string>() : LiftReplacement.Targets(typeId);
        }

        /// <summary>
        /// The old lift's base and top station positions (x, z) as its build tool placed them; false for an unknown id.
        /// </summary>
        public bool TryGetStations(int liftId, out float2 basePosition, out float2 topPosition)
        {
            basePosition = topPosition = default;
            var tow = Lifts.Find(liftId);
            if (tow != null)
            {
                basePosition = tow.Plan.Request.Base;
                topPosition = tow.Plan.Request.Top;
                return true;
            }

            var gondola = Lifts.FindGondolaLift(liftId);
            if (gondola != null)
            {
                basePosition = gondola.Line.BaseGround;
                topPosition = gondola.Line.TopGround;
                return true;
            }

            var car = Lifts.FindCableCar(liftId);
            if (car != null)
            {
                basePosition = car.Line.Base;
                topPosition = car.Line.Top;
                return true;
            }

            var line = (Mogul.Simulation.Lifts.Cable.CableLiftLine)Lifts.FindChairLift(liftId)?.Line ?? Lifts.FindDetachableLift(liftId)?.Line;
            if (line == null)
            {
                return false;
            }

            basePosition = line.BaseGround;
            topPosition = line.TopGround;
            return true;
        }

        /// <summary>
        /// Checks replacing lift <paramref name="liftId"/> by <paramref name="targetTypeId"/> on its stations
        /// (lift-replacement "Preview on the existing line"): the new type's solver and checks run with the old lift, its
        /// corridor and its cable left out, and its supports are placed automatically. Null when the lift is unknown or
        /// the type is not an eligible target. Changes nothing.
        /// </summary>
        public LiftReplacePreview PlanReplacement(int liftId, string targetTypeId)
        {
            if (!TryGetStations(liftId, out var basePosition, out var topPosition) || !ReplacementTargets(liftId).Contains(targetTypeId))
            {
                return null;
            }

            var preview = PlanReplacementLine(liftId, targetTypeId, basePosition, topPosition, null);
            preview.IsUnlocked = IsLiftUnlocked(targetTypeId);
            preview.OldLinePrice = LinePriceOf(liftId);
            preview.Price = PriceList.ReplacementPrice(preview.LinePrice, preview.OldLinePrice);
            preview.WorkDays = LiftReplacement.WorkDays(targetTypeId);
            return preview;
        }

        /// <summary>
        /// Confirms a replacement (lift-replacement "Replacement price", "What a replaced lift keeps"): plans it again,
        /// charges its price as a lift build expense and starts the replacement works. Refused (nothing changes) when the
        /// preview is not valid, the lift already has works, or the balance is below the price; <paramref name="paid"/>
        /// then tells why when it was the money or a lock.
        /// </summary>
        public bool ConfirmReplacement(int liftId, string targetTypeId, out Affordability paid)
        {
            var preview = PlanReplacement(liftId, targetTypeId);
            paid = new Affordability(preview != null && !preview.IsUnlocked ? AffordabilityKind.Locked : AffordabilityKind.Ok,
                preview?.Price ?? 0, BalanceTaler);
            if (preview == null || !preview.IsValid || LiftWorks.HasWorks(liftId))
            {
                return false;
            }

            paid = Ledger.Charge(new Quote(new[] { new QuotePart(QuotePartKind.Line, preview.Price) }, 0, 0),
                Mogul.Simulation.Economy.Finance.FinanceCategory.Construction, new StructureRef(StructureKind.Lift, liftId));
            if (!paid.IsOk)
            {
                return false;
            }

            var job = new LiftWorksJob(liftId, LiftWorksKind.Replacement, null, preview.WorkDays * LiftWorksJob.SecondsPerDay)
            {
                Replacement = preview.ToPlan(),
            };
            StartWorks(job);
            return true;
        }

        /// <summary>
        /// The new type's line on the given stations with lift <paramref name="exceptLiftId"/> left out of the checks;
        /// <paramref name="towers"/> null: the supports are placed automatically.
        /// </summary>
        private LiftReplacePreview PlanReplacementLine(int exceptLiftId, string targetTypeId, float2 basePosition, float2 topPosition,
            IReadOnlyList<float> towers)
        {
            var preview = new LiftReplacePreview(exceptLiftId, targetTypeId, basePosition, topPosition);
            var lifts = new LiftsExcept(Lifts, Lifts.OccupiedBy(exceptLiftId));
            if (TowLiftCatalogue.TryGet(targetTypeId, out var towType))
            {
                var plan = TowLineSolver.Solve(new TowLineRequest(towType, basePosition, topPosition), TowTerrain, lifts);
                AddTowSiteIssues(plan, basePosition, topPosition);
                preview.TowPlan = plan;
                preview.LinePrice = Costs.Prices.LinePrice(targetTypeId, 2, plan.Length);
                preview.Capacity = plan.CapacityAtFullSpeed;
                return preview;
            }

            if (GondolaLiftCatalogue.TryGet(targetTypeId, out var gondolaType))
            {
                var site = GondolaSite();
                site.Lifts = lifts;
                var along = towers ?? GondolaLineChecker.FillInTowers(gondolaType, basePosition, topPosition, float.NaN, new List<float>(), TowTerrain, site)
                    ?? new List<float>();
                var plan = GondolaLineChecker.Check(gondolaType, basePosition, topPosition, float.NaN, along, TowTerrain, site);
                preview.GondolaPlan = plan;
                preview.Towers = plan.Towers.Select(t => t.DistanceAlong).ToList();
                preview.LinePrice = Costs.Prices.LinePrice(targetTypeId, plan.StationCount, plan.Length);
                preview.Capacity = plan.Capacity;
                return preview;
            }

            if (CableCarCatalogue.TryGet(targetTypeId, out var carType))
            {
                var site = CableCarSite();
                site.Lifts = lifts;
                site.Cables = LiftCables(exceptLiftId);
                var plan = CableCarLineSolver.Plan(carType, basePosition, topPosition, towers, TowTerrain, site);
                preview.CableCarPlan = plan;
                preview.Towers = plan.Towers.Select(t => t.Along).ToList();
                preview.LinePrice = Costs.Prices.LinePrice(targetTypeId, 2, plan.Length);
                preview.Capacity = (float)CableCarProfile.Capacity(carType.CabinSize, plan.Length, carType.MaxSpeed);
                return preview;
            }

            return preview;
        }

        /// <summary>
        /// The session checks a tow line gets besides the solver's (as <see cref="PlanTowLine"/>), and its stations
        /// against buildings: a larger station must not stand on a hotel next to the old one.
        /// </summary>
        private void AddTowSiteIssues(TowLinePlan plan, float2 basePosition, float2 topPosition)
        {
            if (!InPlayArea4(plan.BaseFootprint) || !InPlayArea4(plan.TopFootprint))
            {
                plan.Issues.Add(new TowLineIssue(TowLineIssueKind.OutsidePlayArea, basePosition, 0f));
            }

            AddTowSlopeIssue(plan, basePosition, topPosition);

            foreach (var b in BuildingFootprints())
            {
                var rect = GondolaLineChecker.AsRect(b);
                if (rect.Overlaps(plan.BaseFootprint) || rect.Overlaps(plan.TopFootprint))
                {
                    plan.Issues.Add(new TowLineIssue(TowLineIssueKind.Building, b.Centre, 0f));
                    break;
                }
            }
        }

        /// <summary>
        /// The replacement works are done (lift-replacement "What a replaced lift keeps"): the old lift goes and the new
        /// one is built from the stored plan under the same id and name, with no upgrades, at 100 % and serviced now.
        /// When the line no longer passes (something was built on it meanwhile), the old lift stays and the price is paid
        /// back.
        /// </summary>
        partial void FinishReplacement(LiftWorksJob job)
        {
            var plan = job.Replacement;
            var id = job.LiftId;
            if (plan == null || Lifts.TypeIdOf(id) == null)
            {
                return;
            }

            var preview = PlanReplacementLine(id, plan.TargetTypeId, plan.Base, plan.Top, plan.Towers);
            if (!preview.IsLineValid)
            {
                Ledger.Receive(plan.Price, Mogul.Simulation.Economy.Finance.FinanceCategory.Construction, new StructureRef(StructureKind.Lift, id));
                return;
            }

            if (LiftUpgrades.NameOf(id) == null)
            {
                LiftUpgrades.SetName(id, Facts.For(new Mogul.Simulation.Structures.StructureRef(Mogul.Simulation.Structures.StructureKind.Lift, id))?.Name
                    ?? Maintenance.ConditionOf(id)?.Lift.Label);
            }

            Lifts.Remove(id);
            // The old lift's build cost leaves the collateral; the new one counts at the replacement price (bank-loans).
            Bank.Collateral.Remove(new StructureRef(StructureKind.Lift, id));
            Bank.Collateral.Add(new StructureRef(StructureKind.Lift, id), plan.Price);
            Maintenance.State.Remove(id);
            Inspections.Forget(id); // the new lift gets its own acceptance inspection
            LiftUpgrades.Clear(id);
            _visitorWorld?.ForgetLift(id);
            LiftRemoved?.Invoke(id);

            var next = Lifts.NextId;
            Lifts.NextId = id;
            if (preview.TowPlan != null)
            {
                AddTowLift(preview.TowPlan);
            }
            else if (preview.GondolaPlan != null)
            {
                AddGondolaLift(preview.GondolaPlan);
            }
            else
            {
                AddCableCar(preview.CableCarPlan);
            }

            Lifts.NextId = next;
            Lifts.SortById();
            var condition = Maintenance.ConditionOf(id); // a fresh 100 % record for the new lift
            if (condition != null)
            {
                condition.LastServicedAt = Calendar.GameSeconds;
                condition.Lift.Stop(); // it opens with the works (inside opening hours, else at the next opening)
            }
        }

        /// <summary>The built lifts' occupancy without one lift's ground (its stations, corridor and towers).</summary>
        private sealed class LiftsExcept : ILiftOccupancy
        {
            private readonly List<OrientedRect> _occupied;

            public LiftsExcept(ILiftOccupancy lifts, IReadOnlyList<OrientedRect> left)
            {
                _occupied = new List<OrientedRect>(lifts.Occupied);
                foreach (var r in left)
                {
                    var at = _occupied.FindIndex(o => o.Equals(r));
                    if (at >= 0)
                    {
                        _occupied.RemoveAt(at);
                    }
                }
            }

            public IReadOnlyList<OrientedRect> Occupied => _occupied;
        }
    }
}
