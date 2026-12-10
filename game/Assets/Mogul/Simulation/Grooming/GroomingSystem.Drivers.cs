using System.Collections.Generic;
using Mogul.Simulation.Maintenance;

namespace Mogul.Simulation.Grooming
{
    /// <summary>Mechanics driving groomers at night (game-play-mechanic-pool design §2).</summary>
    public sealed partial class GroomingSystem
    {
        private readonly List<GroomerDriver> _drivers = new List<GroomerDriver>();

        /// <summary>Tonight's drivers in garage id then index order; empty by day.</summary>
        public IReadOnlyList<GroomerDriver> Drivers => _drivers;

        /// <summary>The fleet size at the last 19:00 (for the Staff panel); 0 before the first night.</summary>
        public int GroomersLastNight { get; private set; }

        /// <summary>How many groomers had a driver at the last 19:00.</summary>
        public int DriversLastNight { get; private set; }

        /// <summary>The driver of groomer <paramref name="index"/> of garage <paramref name="garageId"/> tonight; null when none.</summary>
        public GroomerDriver DriverOf(int garageId, int index) => _drivers.Find(d => d.GarageId == garageId && d.Index == index);

        /// <summary>The groomer mechanic <paramref name="mechanicId"/> drives tonight; null when none.</summary>
        public GroomerDriver DriverFor(int mechanicId) => _drivers.Find(d => d.MechanicId == mechanicId);

        /// <summary>Where driver <paramref name="mechanicId"/>'s snowmobile is at <paramref name="seconds"/>; null when they don't drive tonight.</summary>
        public DriverPlace? DriverPlaceAt(int mechanicId, double seconds)
        {
            var d = DriverFor(mechanicId);
            var run = CurrentRun;
            if (d == null || run == null)
            {
                return null;
            }

            var route = run.RouteOf(d.GarageId, d.Index);
            return d.PlaceAt(seconds, run.StartSeconds, route?.HomeAtSeconds ?? run.EndSeconds - d.RideBackSeconds);
        }

        /// <summary>The drivers the groomers would get now, from the free mechanics; changes nothing.</summary>
        public List<GroomerDriver> AssignDrivers() => GroomerDriverAssigner.Assign(Fleet(), FreeMechanics());

        /// <summary>Mechanics idle at their garage or riding back to it, with no claimed job.</summary>
        private List<FreeMechanic> FreeMechanics()
        {
            var free = new List<FreeMechanic>();
            foreach (var m in _session.Maintenance.State.Mechanics)
            {
                var idle = m.Activity == MechanicActivity.Idle;
                if ((idle || m.Activity == MechanicActivity.Returning) && m.ClaimedLiftId == 0)
                {
                    free.Add(new FreeMechanic(m.Id, m.GarageId, m.Position.xz, m.Home.xz, idle));
                }
            }

            return free;
        }

        /// <summary>Makes <paramref name="drivers"/> tonight's drivers: busy all night, no lift jobs.</summary>
        private void StartDriving(List<GroomerDriver> drivers, int fleetSize)
        {
            _drivers.Clear();
            _drivers.AddRange(drivers);
            GroomersLastNight = fleetSize;
            DriversLastNight = drivers.Count;
            foreach (var d in drivers)
            {
                var m = _session.Maintenance.State.FindMechanic(d.MechanicId);
                if (m != null)
                {
                    _session.Maintenance.BeginDriving(m);
                }
            }
        }

        /// <summary>The run is over: every driver is idle at their home garage and may claim lift jobs again.</summary>
        private void StopDriving()
        {
            _drivers.Clear();
            foreach (var m in _session.Maintenance.State.Mechanics)
            {
                if (m.Activity == MechanicActivity.DrivingGroomer)
                {
                    _session.Maintenance.EndDriving(m);
                }
            }
        }
    }
}
