using System;
using System.Collections.Generic;
using Mogul.Simulation.Structures;
using Unity.Mathematics;

namespace Mogul.Simulation.Visitors
{
    /// <summary>
    /// Visitors and demolished structures (game-play-demolish-move-structures design §5–§7): slopes closing for
    /// demolition take no new skiers, visitors in or queuing for a demolished building stand at its entrance and choose
    /// again, stay guests move to another accommodation or leave.
    /// </summary>
    public sealed partial class VisitorSystem
    {
        /// <summary>Whether a slope is closing for demolition; set by the session from its closing slopes. Null: none is.</summary>
        [Mogul.Simulation.Saving.NotSaved("A view of the session's closing slopes, which are saved there.")]
        public Func<int, bool> SlopeClosed { get; set; }

        /// <summary>Whether slope <paramref name="slopeId"/> is closing: nobody starts skiing it.</summary>
        public bool IsSlopeClosed(int slopeId) => SlopeClosed != null && SlopeClosed(slopeId);

        /// <summary>The visitors skiing slope <paramref name="slopeId"/> now.</summary>
        public int SkiersOn(int slopeId)
        {
            var n = 0;
            foreach (var v in Registry.All)
            {
                if (v.State == VisitorState.Skiing && _network.Edge(v.Edge) is { Kind: NetworkEdgeKind.Slope } e && e.RefId == slopeId)
                {
                    n++;
                }
            }

            return n;
        }

        /// <summary>Whether visitor <paramref name="v"/> is in, queuing for or walking to <paramref name="building"/>.</summary>
        public static bool Uses(Visitor v, StructureRef building)
        {
            switch (building.Kind)
            {
                case StructureKind.Venue:
                    return v.VenueId == building.Id && (v.State == VisitorState.InVenue || v.State == VisitorState.Walking);
                case StructureKind.Retail:
                    return v.RetailId == building.Id;
                case StructureKind.Amenity:
                    return (v.SalesPhase > 0 && v.SalesPoint.Equals(building)) || (v.ToiletPhase > 0 && v.ToiletAt.Equals(building))
                                                                           || v.LockerRoom == building.Id;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Puts every visitor in, queuing for or walking to <paramref name="building"/> at <paramref name="entrance"/> and lets
        /// them choose again (structure-demolition "Restaurant guests"). Returns how many were moved.
        /// </summary>
        public int Evict(IVisitorWorld world, StructureRef building, float2 entrance, long now)
        {
            _world = world;
            SyncNetwork(world, now);
            var moved = new List<Visitor>();
            foreach (var v in Registry.All)
            {
                if (v.State != VisitorState.Expected && v.State != VisitorState.InAccommodation && Uses(v, building))
                {
                    moved.Add(v);
                }
            }

            foreach (var v in moved)
            {
                if (building.Kind == StructureKind.Venue)
                {
                    v.VenueId = -1;
                    v.VenuesLeft = 0;
                }

                if (building.Kind == StructureKind.Retail)
                {
                    v.RetailId = -1;
                    v.RetailPhase = 0;
                }

                if (building.Kind == StructureKind.Amenity)
                {
                    if (v.SalesPoint.Equals(building))
                    {
                        v.SalesPhase = 0;
                    }

                    if (v.ToiletAt.Equals(building))
                    {
                        v.ToiletPhase = 0;
                    }

                    if (v.LockerRoom == building.Id)
                    {
                        v.LockerRoom = -1;
                    }
                }

                ClearStuck(v);
                v.Route.Clear();
                v.Edge = -1;
                v.WaitUntil = now;
                v.State = VisitorState.Walking;
                v.Position = v.PreviousPosition = entrance;
                v.Node = NearestNode(entrance);
                v.WalkPurpose = ToNearest; // put down, not chosen (lift-choice design D2)
                v.WalkTarget = v.Node >= 0 ? _network.Nodes[v.Node].Position : entrance;
            }

            if (building.Kind == StructureKind.Retail)
            {
                _rentalLines.Remove(building.Id);
            }

            _passLines.Remove(building);
            _toiletLines.Remove(building);
            return moved.Count;
        }

        /// <summary>
        /// A building moved (building-relocation "A moved building keeps its state"): visitors inside stay inside at the
        /// new spot, visitors walking to it walk to the new spot, stay guests at home are at the new home.
        /// </summary>
        public void Retarget(StructureRef building, float2 from, float2 to, float2 entrance)
        {
            var isHome = building.Kind == StructureKind.Apartment || building.Kind == StructureKind.Hotel || building.Kind == StructureKind.Lodging
                         || building.Kind == StructureKind.ParkingLot;
            var homeKind = building.Kind == StructureKind.Apartment ? VisitorHomeKind.Apartment
                : building.Kind == StructureKind.Hotel ? VisitorHomeKind.Hotel
                : building.Kind == StructureKind.Lodging ? VisitorHomeKind.Lodging
                : VisitorHomeKind.ParkingLot;
            foreach (var v in Registry.All)
            {
                var uses = Uses(v, building) || (isHome && v.HomeKind == homeKind && v.HomeId == building.Id);
                if (!uses)
                {
                    continue;
                }

                if (v.State == VisitorState.Walking && math.distancesq(v.WalkTarget, from) < 40f * 40f)
                {
                    v.WalkTarget = entrance;
                }
                else if (v.State == VisitorState.InVenue || v.State == VisitorState.InAccommodation)
                {
                    v.Position = v.PreviousPosition = to;
                }
            }
        }

        /// <summary>Moves stay group <paramref name="group"/> into another accommodation for the rest of its stay, at no charge.</summary>
        public void Rehouse(IVisitorWorld world, VisitorGroup group, VisitorHomeKind kind, int homeId)
        {
            group.HomeKind = kind;
            group.HomeId = homeId;
            var at = HomePosition(world, kind, homeId);
            foreach (var id in group.Members)
            {
                var v = Registry.Find(id);
                if (v == null)
                {
                    continue;
                }

                v.HomeKind = kind;
                v.HomeId = homeId;
                if (v.State == VisitorState.InAccommodation)
                {
                    v.Position = v.PreviousPosition = at;
                }
            }
        }

        /// <summary>Group <paramref name="groupId"/> leaves the resort now through the normal departure path.</summary>
        public void SendAway(int groupId, long now)
        {
            var group = Registry.FindGroup(groupId);
            if (group == null)
            {
                return;
            }

            foreach (var id in group.Members)
            {
                var v = Registry.Find(id);
                if (v != null)
                {
                    LeaveCarrier(v);
                    LeaveQueue(v);
                    ClearStuck(v);
                }
            }

            LeaveResort(group, now);
            RemoveGroup(groupId);
        }

    }
}
