using System.Collections.Generic;

namespace Mogul.Simulation.Saving
{
    /// <summary>
    /// Roads, bus stops, shuttle lines and cars (format 35, game-play-parking-roads-shuttle). Null in older saves: the
    /// valley road is laid, lots are connected by free roads where possible and parked visitors get a car.
    /// </summary>
    public sealed class InfrastructureSnapshot
    {
        /// <summary>Player roads only; the main road (and a legacy stub) is laid again on load.</summary>
        public List<RoadSnapshot> Roads = new List<RoadSnapshot>();
        public int NextRoadId = 1;

        /// <summary>Written by game-play-main-road-cars and later: false in an older save, whose stub may need keeping.</summary>
        public bool MainRoad;

        /// <summary>The older save's valley road stub is kept as a fixed connector (design D3).</summary>
        public bool LegacyStub;
        public List<BusStopSnapshot> Stops = new List<BusStopSnapshot>();
        public int NextStopId = 1;
        public List<ShuttleLineSnapshot> Lines = new List<ShuttleLineSnapshot>();
        public int NextLineId = 1;
        public List<CarSnapshot> Cars = new List<CarSnapshot>();

        /// <summary>The day the "No parking lot" warning was last raised (-1: never; game-play-main-road-cars D6).</summary>
        public long NoLotWarningDay = -1;

        /// <summary>The day the "Parking full" warning was last raised (-1: never).</summary>
        public long FullWarningDay = -1;
    }

    public sealed class RoadSnapshot
    {
        public int Id;
        public List<Vec2> Points = new List<Vec2>();
    }

    public sealed class BusStopSnapshot
    {
        public int Id;
        public Vec2 Centre = new Vec2();
        public float YawDegrees;

        /// <summary>The road point the stop stands by (where buses stop).</summary>
        public Vec2 RoadPoint = new Vec2();
    }

    public sealed class ShuttleLineSnapshot
    {
        public int Id;
        public List<int> Stops = new List<int>();
        public int PassengersToday;
        public List<BusSnapshot> Buses = new List<BusSnapshot>();

        /// <summary>Visitors waiting at a stop for this line: stop id, visitor id, target stop id.</summary>
        public List<RiderSnapshot> Waiting = new List<RiderSnapshot>();
    }

    public sealed class BusSnapshot
    {
        /// <summary>Metres along the line's loop.</summary>
        public float Along;

        /// <summary>Seconds left of the dwell at the current stop (0 while driving).</summary>
        public float DwellLeft;

        /// <summary>The stop index the bus stands at or last left.</summary>
        public int StopIndex;

        /// <summary>0 in service, 1 finishing to the next stop, 2 returning to the first stop, 3 waiting there.</summary>
        public int Phase;

        public List<RiderSnapshot> Riders = new List<RiderSnapshot>();
    }

    public sealed class RiderSnapshot
    {
        public int Visitor;
        public int FromStop;
        public int ToStop;
    }

    /// <summary>A day visitor group's car: its lot and bay, its state and its distance along its route.</summary>
    public sealed class CarSnapshot
    {
        public int Group;
        public int Lot;
        public int Bay;

        /// <summary>0 driving in, 1 parked, 2 driving out, 3 driving through (game-play-main-road-cars).</summary>
        public int State;
        public float Along;
        public double DepartAt;

        /// <summary>The car model (<c>CarModel</c>); -1 in an older save, which draws one that fits the group.</summary>
        public int Model = -1;

        /// <summary>The car palette index; -1 in an older save, which draws one.</summary>
        public int Colour = -1;

        /// <summary>The main road end the car entered at (0 west, 1 south); an older save's cars entered at the west end.</summary>
        public int EntryEnd;

        /// <summary>The main road end it leaves at; -1 in an older save, which draws one.</summary>
        public int ExitEnd = -1;
    }
}
