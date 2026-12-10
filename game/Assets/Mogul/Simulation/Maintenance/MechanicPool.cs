using System.Collections.Generic;
using Mogul.Simulation.Services;
using Mogul.Simulation.Session;

namespace Mogul.Simulation.Maintenance
{
    /// <summary>
    /// The resort-wide mechanic pool (game-play-mechanic-pool design §1): mechanics are hired here, not at a garage.
    /// The cap is 4 mechanics per built maintenance garage; a new mechanic's home garage is the garage with the fewest
    /// mechanics based there (lowest garage id on a tie). A mechanic driving a groomer tonight can't be dismissed.
    /// The mechanics themselves live in <see cref="MaintenanceState"/>; wages are unchanged.
    /// </summary>
    public sealed class MechanicPool
    {
        /// <summary>Shown on a disabled Hire mechanic while no garage is built.</summary>
        public const string NoGarageText = "Build a maintenance garage first to hire mechanics";

        /// <summary>Shown on a disabled Hire mechanic at the cap.</summary>
        public const string FullText = "Build another maintenance garage to hire more";

        /// <summary>Shown on a disabled Dismiss for a mechanic driving a groomer.</summary>
        public const string DrivingTonightText = "Driving tonight";

        [Mogul.Simulation.Saving.NotSaved("The owning session, not state.")]
        private readonly GameSession _session;

        public MechanicPool(GameSession session) => _session = session;

        /// <summary>Every mechanic in ascending id.</summary>
        public IReadOnlyList<Mechanic> All => _session.Maintenance.State.Mechanics;

        public int Count => _session.Maintenance.State.MechanicCount;

        /// <summary>The built maintenance garages in ascending id.</summary>
        public List<BuiltServiceBuilding> Garages()
        {
            var list = new List<BuiltServiceBuilding>();
            foreach (var b in _session.ServiceBuildings.All)
            {
                if (b.Design.Kind == ServiceBuildingKind.MaintenanceGarage)
                {
                    list.Add(b);
                }
            }

            list.Sort((a, b) => a.Id.CompareTo(b.Id));
            return list;
        }

        /// <summary>4 mechanics per built maintenance garage.</summary>
        public int Cap => MaintenanceSystem.MaxMechanicsPerGarage * Garages().Count;

        /// <summary>Wage per mechanic per day (Taler).</summary>
        public long WagePerDayTaler => _session.Maintenance.WagePerDayTaler;

        /// <summary>The wages of the whole pool per day (Taler).</summary>
        public long TotalWagePerDayTaler => WagePerDayTaler * Count;

        public bool CanHire => HireBlockedText == null;

        /// <summary>Why Hire mechanic is disabled; null when it is enabled.</summary>
        public string HireBlockedText
        {
            get
            {
                var garages = Garages().Count;
                if (garages == 0)
                {
                    return NoGarageText;
                }

                return Count >= MaintenanceSystem.MaxMechanicsPerGarage * garages ? FullText : null;
            }
        }

        /// <summary>The garage the next hire is based at: fewest mechanics, lowest id on a tie; 0 without a garage.</summary>
        public int NextHomeGarageId()
        {
            var best = 0;
            var bestCount = int.MaxValue;
            foreach (var g in Garages())
            {
                var n = _session.Maintenance.MechanicsAt(g.Id);
                if (n < bestCount)
                {
                    best = g.Id;
                    bestCount = n;
                }
            }

            return best;
        }

        /// <summary>Hires a mechanic at the next home garage; null (nothing changes, nothing charged) when refused.</summary>
        internal Mechanic Hire() => CanHire ? _session.Maintenance.Hire(NextHomeGarageId()) : null;

        public Mechanic Find(int mechanicId) => _session.Maintenance.State.FindMechanic(mechanicId);

        /// <summary>Whether mechanic <paramref name="mechanicId"/> drives a groomer tonight.</summary>
        public bool IsDrivingTonight(int mechanicId) => Find(mechanicId)?.Activity == MechanicActivity.DrivingGroomer;

        /// <summary>Why Dismiss is disabled for <paramref name="mechanicId"/>; null when it is enabled.</summary>
        public string DismissBlockedText(int mechanicId) => IsDrivingTonight(mechanicId) ? DrivingTonightText : null;

        /// <summary>Dismisses a mechanic; false for an unknown id or a mechanic driving a groomer tonight.</summary>
        internal bool Dismiss(int mechanicId) => !IsDrivingTonight(mechanicId) && _session.Maintenance.Dismiss(mechanicId);

        /// <summary>"Mechanic 3".</summary>
        public static string NameOf(Mechanic mechanic) => "Mechanic " + mechanic.Id;
    }
}
