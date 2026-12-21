using System;
using Mogul.Simulation.Buildings;
using Mogul.Simulation.Demolition;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Economy.Finance;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Visitors;
using Unity.Mathematics;

namespace Mogul.Simulation.Session
{
    /// <summary>A move preview's figures: validity, the reason when invalid, the price and where the floor ends up.</summary>
    public sealed class MoveQuote
    {
        public MoveQuote(StructureRef structure, float2 centre, float yawDegrees)
        {
            Structure = structure;
            Centre = centre;
            YawDegrees = yawDegrees;
        }

        public StructureRef Structure { get; }

        public float2 Centre { get; }

        public float YawDegrees { get; }

        public bool Exists { get; internal set; }

        /// <summary>The placement issue's name (the build tool's enum value), null when the spot is valid.</summary>
        public string Issue { get; internal set; }

        /// <summary>The build tool's own placement result (an apartment, service building or ski placement), for its reason texts.</summary>
        public object Placement { get; internal set; }

        public bool IsValid => Exists && Issue == null;

        /// <summary>25 % of the build value plus the clearing at the new spot (building-relocation "Move price").</summary>
        public Quote Price { get; internal set; } = Quote.Free;

        public float FloorAltitude { get; internal set; }

        public int[] Trees { get; internal set; } = Array.Empty<int>();
    }

    /// <summary>
    /// Moving a built building or parking lot (building-relocation spec, game-play-demolish-move-structures design §8): the
    /// same placement rules as its build tool with its own footprint ignored, a price of 25 % of the build value plus the
    /// clearing at the new spot, and on Confirm the same entry (id and state) at the new spot.
    /// </summary>
    public sealed partial class GameSession
    {
        private static readonly float2 OffMap = new float2(-1_000_000f, -1_000_000f);

        /// <summary>Whether <paramref name="structure"/> is a kind that can be moved (every building and parking lot; not lifts or slopes).</summary>
        public static bool CanMove(StructureKind kind) => kind != StructureKind.Lift && kind != StructureKind.Slope;

        /// <summary>The move preview of <paramref name="structure"/> at <paramref name="centre"/> and <paramref name="yawDegrees"/>; changes nothing.</summary>
        public MoveQuote QuoteMove(StructureRef structure, float2 centre, float yawDegrees)
        {
            var quote = new MoveQuote(structure, centre, yawDegrees);
            if (!CanMove(structure.Kind) || !TryFootprint(structure, out var from, out var floor))
            {
                return quote;
            }

            quote.Exists = true;
            // Its own footprint is not an obstacle: the entry stands off the map while the build tool's rules run.
            Relocate(structure, OffMap, from.YawDegrees, floor);
            try
            {
                Check(structure, centre, yawDegrees, quote);
            }
            finally
            {
                Relocate(structure, from.Centre, from.YawDegrees, floor);
            }

            var trees = quote.Trees?.Length ?? 0;
            // The move part derives from the build value, which already carries the construction factor; the clearing does not.
            quote.Price = Prices.Rounding.RoundQuote(new[]
            {
                new QuotePart(QuotePartKind.Move, ResaleValue.MovePrice(BuildValueOf(structure))),
                new QuotePart(QuotePartKind.Clearing, Prices.Construction(trees * Prices.PerTreeTaler)),
            }, trees, 0);
            return quote;
        }

        /// <summary>
        /// Moves <paramref name="structure"/> (building-relocation "A moved building keeps its state"): checks and prices the
        /// spot again, refuses an invalid, unaffordable or re-priced move, charges, clears the trees, moves the entry with its
        /// vehicles, cars and visitors and raises <see cref="StructureMoved"/>. The old ground stays as it is.
        /// </summary>
        /// <param name="shown">The price the preview showed; the move is refused when it no longer matches. Null: charge the fresh price.</param>
        public Affordability Move(StructureRef structure, float2 centre, float yawDegrees, Quote shown = null)
        {
            var quote = QuoteMove(structure, centre, yawDegrees);
            if (!quote.IsValid)
            {
                return new Affordability(AffordabilityKind.Locked, quote.Price.TotalTaler, BalanceTaler);
            }

            if (shown != null && !shown.Equals(quote.Price))
            {
                return new Affordability(AffordabilityKind.PriceChanged, quote.Price.TotalTaler, BalanceTaler);
            }

            var paid = Ledger.Charge(quote.Price, FinanceCategory.Construction, structure);
            if (!paid.IsOk)
            {
                return paid;
            }

            TryFootprint(structure, out var from, out var floorFrom);
            ClearTrees(quote.Trees ?? Array.Empty<int>());
            Relocate(structure, centre, yawDegrees, quote.FloorAltitude);
            TryFootprint(structure, out var to, out var floorTo);
            if (structure.Kind == StructureKind.ParkingLot && ParkingLots.Find(structure.Id) is { } lot)
            {
                UpdateLotConnections();
                foreach (var car in Cars.TakeCarsOf(lot.Id))
                {
                    Cars.Park(Roads, lot, car.GroupId, Visitors.Registry.FindGroup(car.GroupId)?.Members.Count ?? 4);
                }
            }

            Visitors.Retarget(structure, from.Centre, to.Centre, EntranceOf(structure) ?? to.Centre);
            StructureRevision++;
            StructureMoved?.Invoke(new StructureMove(structure, from, to, floorFrom, floorTo));
            return paid;
        }

        private float2? EntranceOf(StructureRef structure) =>
            structure.Kind == StructureKind.ParkingLot ? ParkingLots.Find(structure.Id)?.Entrance : null;

        /// <summary>Where a movable structure stands now: its centre, yaw and floor; false when it does not exist.</summary>
        public bool TryGetSpot(StructureRef structure, out float2 centre, out float yawDegrees, out float floorAltitude)
        {
            var ok = TryFootprint(structure, out var footprint, out floorAltitude);
            centre = footprint.Centre;
            yawDegrees = footprint.YawDegrees;
            return ok;
        }

        /// <summary>The footprint and floor of a movable structure; false when it does not exist.</summary>
        private bool TryFootprint(StructureRef s, out BuildingFootprint footprint, out float floor)
        {
            footprint = default;
            floor = 0f;
            switch (s.Kind)
            {
                case StructureKind.Apartment when Apartments.Find(s.Id) is { } a: footprint = a.Footprint; floor = a.FloorAltitude; return true;
                case StructureKind.Lodging when Lodging.Find(s.Id) is { } l: footprint = l.Footprint; floor = l.FloorAltitude; return true;
                case StructureKind.ServiceBuilding when ServiceBuildings.Find(s.Id) is { } b: footprint = b.Footprint; floor = b.FloorAltitude; return true;
                case StructureKind.Retail when Retail.Find(s.Id) is { } r: footprint = r.Footprint; floor = r.FloorAltitude; return true;
                case StructureKind.Amenity when Amenities.Find(s.Id) is { } m: footprint = m.Footprint; floor = m.FloorAltitude; return true;
                case StructureKind.SkiSchool when SkiSchools.Find(s.Id) is { } k: footprint = k.Footprint; floor = k.FloorAltitude; return true;
                case StructureKind.SkiGarden when SkiGardens.Find(s.Id) is { } g: footprint = g.Footprint; return true;
                case StructureKind.ParkingLot when ParkingLots.Find(s.Id) is { } p: footprint = p.Footprint; return true;
                case StructureKind.Hotel when Hotels.Find(s.Id) is { Position: not null } h:
                    // The entrance and rotation: a hotel turns and moves around its entrance block (hotel-build-tool).
                    footprint = new BuildingFootprint(h.Position.Value, h.YawDegrees, float2.zero);
                    floor = h.FloorAltitude;
                    return true;
                case StructureKind.Venue when Venues.Find(s.Id) is { Position: not null } v:
                    footprint = new BuildingFootprint(v.Position ?? float2.zero, v.YawDegrees, v.Position.HasValue ? v.Design.FullFootprint : float2.zero);
                    floor = v.FloorHeight;
                    return true;
                default: return false;
            }
        }

        private void Relocate(StructureRef s, float2 centre, float yaw, float floor)
        {
            switch (s.Kind)
            {
                case StructureKind.Apartment: Apartments.Relocate(s.Id, centre, yaw, floor); break;
                case StructureKind.Lodging: Lodging.Relocate(s.Id, centre, yaw, floor); break;
                case StructureKind.ServiceBuilding: ServiceBuildings.Relocate(s.Id, centre, yaw, floor); break;
                case StructureKind.Retail: Retail.Relocate(s.Id, centre, yaw, floor); break;
                case StructureKind.Amenity: Amenities.Relocate(s.Id, centre, yaw, floor); break;
                case StructureKind.SkiSchool: SkiSchools.Relocate(s.Id, centre, yaw, floor); break;
                case StructureKind.SkiGarden: SkiGardens.Relocate(s.Id, centre, yaw, floor); break;
                case StructureKind.ParkingLot: ParkingLots.Relocate(s.Id, centre, yaw, floor); break;
                case StructureKind.Hotel: Hotels.Relocate(s.Id, centre, yaw, floor); break;
                case StructureKind.Venue: Venues.Relocate(s.Id, centre, yaw, floor); break;
            }
        }

        /// <summary>Runs the build tool's placement rules for the structure's own design at the new spot.</summary>
        private void Check(StructureRef s, float2 c, float yaw, MoveQuote q)
        {
            void Fill(object placement, bool valid, string issue, float floor, int[] trees)
            {
                q.Placement = placement;
                q.Issue = valid ? null : issue;
                q.FloorAltitude = floor;
                q.Trees = trees ?? Array.Empty<int>();
            }

            switch (s.Kind)
            {
                case StructureKind.Apartment:
                    var ap = CheckApartment(Apartments.Find(s.Id).Design, c, yaw);
                    Fill(ap, ap.IsValid, ap.Issue.ToString(), ap.FloorAltitude, ap.Trees);
                    break;
                case StructureKind.Lodging:
                    var lp = CheckLodging(Lodging.Find(s.Id).Design, c, yaw);
                    Fill(lp, lp.IsValid, lp.Issue.ToString(), lp.FloorAltitude, lp.Trees);
                    break;
                case StructureKind.ServiceBuilding:
                    var sp = CheckServiceBuilding(ServiceBuildings.Find(s.Id).Design, c, yaw);
                    Fill(sp, sp.IsValid, sp.Issue.ToString(), sp.FloorAltitude, sp.Trees);
                    break;
                case StructureKind.Retail:
                    var rp = CheckRetail(Retail.Find(s.Id).Design, c, yaw);
                    Fill(rp, rp.IsValid, rp.Issue.ToString(), rp.FloorAltitude, rp.Trees);
                    break;
                case StructureKind.Amenity:
                    var mp = CheckAmenity(Amenities.Find(s.Id).Design, c, yaw);
                    Fill(mp, mp.IsValid, mp.Issue.ToString(), mp.FloorAltitude, mp.Trees);
                    break;
                case StructureKind.SkiSchool:
                    var kp = CheckSkiSchool(c, yaw);
                    Fill(kp, kp.IsValid, kp.Issue.ToString(), kp.FloorAltitude, kp.Trees);
                    break;
                case StructureKind.SkiGarden:
                    var gp = CheckSkiGarden(c, yaw);
                    Fill(gp, gp.IsValid, gp.Issue.ToString(), 0f, gp.Trees);
                    break;
                case StructureKind.ParkingLot:
                    var lot = ParkingLots.Find(s.Id);
                    var pp = CheckParkingLot(c, yaw, lot.SizeM, lot.TypeId);
                    Fill(pp, pp.IsValid, pp.Issue.ToString(), pp.FloorAltitude, pp.Trees);
                    break;
                case StructureKind.Hotel:
                    var hp = CheckHotel(Hotels.Find(s.Id).Layout, c, yaw);
                    Fill(hp, hp.IsValid, hp.Issue.ToString(), hp.FloorAltitude, hp.Trees);
                    break;
                case StructureKind.Venue:
                    var vp = CheckVenue(Venues.Find(s.Id).Design, c, yaw);
                    Fill(vp, vp.IsValid, vp.Issue.ToString(), vp.FloorAltitude, vp.Trees);
                    break;
                default:
                    Fill(null, false, "Unknown", 0f, null); // every movable kind has a case above
                    break;
            }
        }
    }
}
