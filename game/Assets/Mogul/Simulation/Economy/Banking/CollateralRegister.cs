using System;
using System.Collections.Generic;
using Mogul.Simulation.Economy.Finance;
using Mogul.Simulation.Structures;

namespace Mogul.Simulation.Economy.Banking
{
    /// <summary>
    /// What the bank lends against (bank-loans "Collateral value", design §3): the lifetime build cost per standing
    /// structure (upgrades and options included) and everything paid for land. Fed by the ledger's Construction and
    /// Land &amp; permits bookings; a refund lowers it; demolishing or replacing a structure drops its entry. No depreciation.
    /// </summary>
    public sealed class CollateralRegister
    {
        private readonly SortedDictionary<StructureRef, long> _structures = new SortedDictionary<StructureRef, long>();

        /// <summary>A register that follows <paramref name="ledger"/>'s bookings; none when null (tests, restore).</summary>
        public CollateralRegister(Ledger ledger = null)
        {
            if (ledger != null)
            {
                ledger.Booked += OnBooked;
            }
        }

        /// <summary>Everything paid for land and permits.</summary>
        public long LandTaler { get; private set; }

        /// <summary>The build cost per standing structure.</summary>
        public IReadOnlyDictionary<StructureRef, long> Structures => _structures;

        /// <summary>The collateral value: every structure's build cost plus land.</summary>
        public long TotalTaler
        {
            get
            {
                var sum = LandTaler;
                foreach (var pair in _structures)
                {
                    sum += pair.Value;
                }

                return sum;
            }
        }

        /// <summary>The build cost counted for <paramref name="structure"/>; 0 when none.</summary>
        public long Of(StructureRef structure) => _structures.TryGetValue(structure, out var v) ? v : 0;

        /// <summary>Adds <paramref name="taler"/> to <paramref name="structure"/> (negative: a refund).</summary>
        public void Add(StructureRef structure, long taler)
        {
            if (taler == 0)
            {
                return;
            }

            var v = Of(structure) + taler;
            if (v == 0)
            {
                _structures.Remove(structure);
            }
            else
            {
                _structures[structure] = v;
            }
        }

        /// <summary>Moves a build cost booked resort-wide onto the structure that was built (like <see cref="FinanceRecords.AssignBuildCost"/>).</summary>
        public void AssignBuildCost(StructureRef structure, long amount) => Add(structure, amount);

        /// <summary>A structure was demolished or replaced: its build cost leaves the collateral value at once.</summary>
        public bool Remove(StructureRef structure) => _structures.Remove(structure);

        /// <summary>Adds land and permits paid (a restored save or a migration).</summary>
        public void AddLand(long taler) => LandTaler += taler;

        public void Clear()
        {
            _structures.Clear();
            LandTaler = 0;
        }

        private void OnBooked(FinanceBooking booking)
        {
            switch (booking.Category)
            {
                case FinanceCategory.Construction:
                    if (booking.Structure.HasValue)
                    {
                        Add(booking.Structure.Value, -booking.Amount); // an expense is a negative amount; a refund positive
                    }

                    break;
                case FinanceCategory.LandAndPermits:
                    LandTaler -= booking.Amount;
                    break;
            }
        }
    }
}
