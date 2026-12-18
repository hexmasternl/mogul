using System;
using Mogul.Simulation.Services;
using Unity.Mathematics;

namespace Mogul.Simulation.Maintenance
{
    /// <summary>Hiring and dismissing mechanics, their snowmobiles and their wages (design §4).</summary>
    public sealed partial class MaintenanceSystem
    {
        /// <summary>Wage per mechanic per game day (Taler) in the shipped balance file; a session pays <see cref="WagePerDayTaler"/>.</summary>
        public static long WageTalerPerDay => Mogul.Simulation.Economy.BalanceCatalogue.Shipped.Staff.MechanicWagePerDayTaler;

        /// <summary>Wage per mechanic per game day (Taler) from the session's balance (balance-parameters "Wage from the file").</summary>
        public long WagePerDayTaler => _session.Balance.Staff.MechanicWagePerDayTaler;

        /// <summary>The most mechanics one garage holds.</summary>
        public const int MaxMechanicsPerGarage = 4;

        [Mogul.Simulation.Saving.NotSaved("A service wired to the calendar; the day last paid is saved in State.LastWageDay.")]
        private IDayClock _dayClock;
        [Mogul.Simulation.Saving.NotSaved("A service wired to the ledger, not state.")]
        private IWageSink _wages;

        /// <summary>When a new game day starts: the calendar's date by default. Tests and scenarios may replace it.</summary>
        public IDayClock DayClock
        {
            get => _dayClock ??= new CalendarDayClock(_session.Calendar);
            set => _dayClock = value;
        }

        /// <summary>Where wages go: the session's ledger by default.</summary>
        public IWageSink Wages
        {
            get => _wages ??= new LedgerWageSink(_session.Ledger);
            set => _wages = value;
        }

        /// <summary>Raised with the mechanic id after a hire.</summary>
        public event Action<int> MechanicHired;

        /// <summary>Raised with the mechanic id after a dismissal.</summary>
        public event Action<int> MechanicDismissed;

        /// <summary>The mechanics based at garage <paramref name="garageId"/>.</summary>
        public int MechanicsAt(int garageId)
        {
            var n = 0;
            foreach (var m in State.Mechanics)
            {
                if (m.GarageId == garageId)
                {
                    n++;
                }
            }

            return n;
        }

        /// <summary>Whether a mechanic can be hired at <paramref name="garageId"/>: a maintenance garage with fewer than 4.</summary>
        public bool CanHire(int garageId)
        {
            var garage = _session.ServiceBuildings.Find(garageId);
            return garage != null && garage.Design.Kind == ServiceBuildingKind.MaintenanceGarage && MechanicsAt(garageId) < MaxMechanicsPerGarage;
        }

        /// <summary>See <see cref="HireMechanicCommand"/>.</summary>
        internal Mechanic Hire(int garageId)
        {
            if (!CanHire(garageId))
            {
                return null;
            }

            var garage = _session.ServiceBuildings.Find(garageId);
            var spot = FreeMechanicSpot(garage);
            var vehicle = _session.ServiceBuildings.AddVehicle(garage, ServiceVehicleKind.Snowmobile, spot);
            var home = HomeOf(garage, spot, out var heading);
            var mechanic = new Mechanic(State.NextMechanicId++, garageId, vehicle.Id, home, heading);
            State.AddMechanic(mechanic);
            Wages.PayWages(WagePerDayTaler); // the first day's wage
            MechanicHired?.Invoke(mechanic.Id);
            return mechanic;
        }

        /// <summary>
        /// Moves mechanic <paramref name="mechanicId"/> to garage <paramref name="garageId"/> under the same id, with a
        /// snowmobile there and no new first-day wage (game-play-demolish-move-structures design §7). False when the
        /// mechanic is unknown or the garage has no room.
        /// </summary>
        internal bool Transfer(int mechanicId, int garageId)
        {
            var mechanic = State.FindMechanic(mechanicId);
            if (mechanic == null || mechanic.GarageId == garageId || !CanHire(garageId))
            {
                return false;
            }

            Release(mechanic);
            _session.ServiceBuildings.Find(mechanic.GarageId)?.RemoveVehicle(mechanic.SnowmobileVehicleId);
            State.RemoveMechanic(mechanic);
            MechanicDismissed?.Invoke(mechanicId);

            var garage = _session.ServiceBuildings.Find(garageId);
            var spot = FreeMechanicSpot(garage);
            var vehicle = _session.ServiceBuildings.AddVehicle(garage, ServiceVehicleKind.Snowmobile, spot);
            var home = HomeOf(garage, spot, out var heading);
            State.AddMechanic(new Mechanic(mechanicId, garageId, vehicle.Id, home, heading));
            MechanicHired?.Invoke(mechanicId);
            return true;
        }

        /// <summary>See <see cref="DismissMechanicCommand"/>.</summary>
        internal bool Dismiss(int mechanicId)
        {
            var mechanic = State.FindMechanic(mechanicId);
            if (mechanic == null)
            {
                return false;
            }

            Release(mechanic);
            _session.ServiceBuildings.Find(mechanic.GarageId)?.RemoveVehicle(mechanic.SnowmobileVehicleId);
            State.RemoveMechanic(mechanic);
            if (State.MechanicCount == 0)
            {
                State.NoMechanicsWarned = false; // all dismissed: the warning may come again
            }

            MechanicDismissed?.Invoke(mechanicId);
            return true;
        }

        /// <summary>Frees the job <paramref name="mechanic"/> claimed; the lift keeps its condition and status.</summary>
        private void Release(Mechanic mechanic)
        {
            var claimed = mechanic.ClaimedLiftId != 0 ? State.Find(mechanic.ClaimedLiftId) : null;
            if (claimed != null && claimed.ClaimedBy == mechanic.Id)
            {
                claimed.ClaimedBy = 0;
            }

            mechanic.ClaimedLiftId = 0;
            mechanic.Job = MechanicJob.None;
        }

        /// <summary>Pays every employed mechanic's wage once for each game day that started since the last step.</summary>
        private void PayWagesForNewDays()
        {
            var day = DayClock.DayIndex;
            if (State.LastWageDay < 0)
            {
                State.LastWageDay = day; // the first step of a game: today's wages were paid at hiring
                return;
            }

            if (day <= State.LastWageDay)
            {
                return;
            }

            var days = day - State.LastWageDay;
            State.LastWageDay = day;
            if (State.MechanicCount > 0)
            {
                Wages.PayWages(days * State.MechanicCount * WagePerDayTaler);
            }
        }

        private static int FreeMechanicSpot(BuiltServiceBuilding garage)
        {
            var own = garage.Design.Vehicles.Count;
            for (var k = 0; k < ServiceBuildingCatalogue.MechanicSpots.Length; k++)
            {
                var spot = own + k;
                var taken = false;
                foreach (var v in garage.Vehicles)
                {
                    taken |= v.ParkingSpot == spot;
                }

                if (!taken)
                {
                    return spot;
                }
            }

            throw new InvalidOperationException("No free mechanic parking spot at garage " + garage.Id);
        }

        /// <summary>Where a snowmobile parked in <paramref name="spot"/> of <paramref name="garage"/> stands (floor altitude).</summary>
        private static float3 HomeOf(BuiltServiceBuilding garage, int spot, out float heading)
        {
            var p = garage.SpotPosition(spot, out heading);
            return new float3(p.x, garage.FloorAltitude, p.y);
        }

        /// <summary>Re-derives a mechanic's home from their garage and snowmobile (a restored save).</summary>
        private void RefreshHome(Mechanic mechanic)
        {
            var garage = _session.ServiceBuildings.Find(mechanic.GarageId);
            var vehicle = garage?.FindVehicle(mechanic.SnowmobileVehicleId);
            if (vehicle == null)
            {
                return;
            }

            mechanic.Home = HomeOf(garage, vehicle.ParkingSpot, out var heading);
            mechanic.HomeHeading = heading;
        }
    }
}
