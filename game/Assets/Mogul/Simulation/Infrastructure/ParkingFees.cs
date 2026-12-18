using System.Collections.Generic;
using Mogul.Simulation.Economy;

namespace Mogul.Simulation.Infrastructure
{
    /// <summary>
    /// The resort's one parking fee per car per day and the cars that drove on because of it (parking-fees spec,
    /// game-play-parking-lot-upgrade design D4, D6). The fee is a whole number of Taler within the balance file's limits;
    /// a car accepts when the fee is at most the willingness for the number of built lifts times its group's tolerance.
    /// The fee drive-ons count per lot and for the resort for one game day.
    /// </summary>
    public sealed class ParkingFees
    {
        private readonly Dictionary<int, int> _lotDriveOns = new Dictionary<int, int>();
        private ParkingBalance _balance;

        public ParkingFees(ParkingBalance balance = null)
        {
            _balance = balance;
            FeeTaler = Balance.DefaultFeeTaler;
        }

        /// <summary>The parking numbers of the game's balance file (the shipped file when unset).</summary>
        public ParkingBalance Balance
        {
            get => _balance ?? BalanceCatalogue.Shipped.Parking;
            set => _balance = value;
        }

        /// <summary>The fee every car pays when it reaches its bay (0: free parking).</summary>
        public int FeeTaler { get; private set; }

        /// <summary>The game day <see cref="ResortDriveOnsToday"/> and the per-lot counts are of (-1: none yet).</summary>
        public long DriveOnsDay { get; private set; } = -1;

        /// <summary>Cars that drove on because of the fee on <see cref="DriveOnsDay"/>.</summary>
        public int ResortDriveOnsToday { get; private set; }

        /// <summary>The per-lot fee drive-ons of <see cref="DriveOnsDay"/>, by lot id.</summary>
        public IReadOnlyDictionary<int, int> LotDriveOns => _lotDriveOns;

        /// <summary>Sets the fee, limited to the balance file's limits; returns the fee set.</summary>
        public int SetFee(int taler) => FeeTaler = Balance.ClampFee(taler);

        /// <summary>What visitors at tolerance 1 pay for parking at <paramref name="lifts"/> built lifts.</summary>
        public double BaseWillingnessTaler(int lifts) => Balance.WillingnessTaler(lifts);

        /// <summary>What a car of a group with <paramref name="tolerance"/> pays for parking at <paramref name="lifts"/> built lifts.</summary>
        public double WillingnessTaler(int lifts, float tolerance) => Balance.WillingnessTaler(lifts) * tolerance;

        /// <summary>Whether a car of a group with <paramref name="tolerance"/> pays the fee at <paramref name="lifts"/> lifts.</summary>
        public bool Accepts(int lifts, float tolerance) => FeeTaler <= WillingnessTaler(lifts, tolerance) + 1e-6;

        /// <summary>Fee drive-ons at <paramref name="lotId"/> on <paramref name="day"/>.</summary>
        public int DriveOnsAt(int lotId, long day) => day == DriveOnsDay && _lotDriveOns.TryGetValue(lotId, out var n) ? n : 0;

        /// <summary>Fee drive-ons of the resort on <paramref name="day"/>.</summary>
        public int ResortDriveOns(long day) => day == DriveOnsDay ? ResortDriveOnsToday : 0;

        /// <summary>Counts a car that drove on at <paramref name="lotId"/> on <paramref name="day"/>; the counts restart each day.</summary>
        public void CountDriveOn(int lotId, long day)
        {
            Roll(day);
            ResortDriveOnsToday++;
            _lotDriveOns[lotId] = DriveOnsAt(lotId, day) + 1;
        }

        /// <summary>The lot with the most fee drive-ons on <paramref name="day"/> (lowest id on a tie; -1 when none).</summary>
        public int TopLot(long day)
        {
            var best = -1;
            var most = 0;
            if (day != DriveOnsDay)
            {
                return -1;
            }

            foreach (var pair in _lotDriveOns)
            {
                if (pair.Value > most || (pair.Value == most && pair.Value > 0 && pair.Key < best))
                {
                    best = pair.Key;
                    most = pair.Value;
                }
            }

            return best;
        }

        /// <summary>Restores the saved fee and counts (game-play-parking-lot-upgrade D9).</summary>
        public void Restore(int feeTaler, long day, int resortDriveOns, IEnumerable<KeyValuePair<int, int>> lots)
        {
            FeeTaler = Balance.ClampFee(feeTaler);
            DriveOnsDay = day;
            ResortDriveOnsToday = resortDriveOns;
            _lotDriveOns.Clear();
            if (lots != null)
            {
                foreach (var pair in lots)
                {
                    _lotDriveOns[pair.Key] = pair.Value;
                }
            }
        }

        /// <summary>A new game: the default fee and no drive-ons.</summary>
        public void Clear()
        {
            FeeTaler = Balance.DefaultFeeTaler;
            DriveOnsDay = -1;
            ResortDriveOnsToday = 0;
            _lotDriveOns.Clear();
        }

        private void Roll(long day)
        {
            if (day == DriveOnsDay)
            {
                return;
            }

            DriveOnsDay = day;
            ResortDriveOnsToday = 0;
            _lotDriveOns.Clear();
        }
    }
}
