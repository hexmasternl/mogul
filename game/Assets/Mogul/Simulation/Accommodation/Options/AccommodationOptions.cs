using System.Collections.Generic;
using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Structures;

namespace Mogul.Simulation.Accommodation.Options
{
    /// <summary>
    /// One apartment's or hotel's enabled options and the price paid for each (design §4), so a refund is half of what
    /// was actually paid even if the table changes later. Changed only by the option commands.
    /// </summary>
    public sealed class AccommodationOptions
    {
        private readonly long[] _paid = new long[AccommodationOptionTable.All.Count];

        /// <summary>One bit per <see cref="AccommodationOption"/> ordinal.</summary>
        public int Flags { get; private set; }

        public int EnabledCount
        {
            get
            {
                var count = 0;
                for (var f = Flags; f != 0; f &= f - 1)
                {
                    count++;
                }

                return count;
            }
        }

        public bool IsEnabled(AccommodationOption option) => (Flags & (1 << (int)option)) != 0;

        /// <summary>The price paid for <paramref name="option"/>; 0 when it is off.</summary>
        public long PaidTaler(AccommodationOption option) => IsEnabled(option) ? _paid[(int)option] : 0;

        public HotelAddOn HotelAddOns => (HotelAddOn)(Flags & 0xFF);

        public ApartmentAddOn ApartmentAddOns => (ApartmentAddOn)((Flags >> (int)AccommodationOption.SkiRoom) & 0x1F);

        /// <summary>The running cost of the enabled options per game hour, from the table. Allocates nothing.</summary>
        public double RunningCostPerHourTaler()
        {
            double sum = 0;
            for (var i = 0; i < _paid.Length; i++)
            {
                if ((Flags & (1 << i)) != 0)
                {
                    sum += AccommodationOptionTable.Get((AccommodationOption)i).RunningPerHourTaler;
                }
            }

            return sum;
        }

        internal void Enable(AccommodationOption option, long paidTaler)
        {
            Flags |= 1 << (int)option;
            _paid[(int)option] = paidTaler;
        }

        internal void Disable(AccommodationOption option)
        {
            Flags &= ~(1 << (int)option);
            _paid[(int)option] = 0;
        }
    }

    /// <summary>The options of every apartment and hotel, by structure; a building without an entry has none enabled.</summary>
    public sealed class AccommodationOptionsBook
    {
        private static readonly AccommodationOptions None = new AccommodationOptions();
        private readonly Dictionary<StructureRef, AccommodationOptions> _all = new Dictionary<StructureRef, AccommodationOptions>();

        /// <summary>The options of <paramref name="building"/> (an empty set when it has none; never null).</summary>
        public AccommodationOptions Of(StructureRef building) => _all.TryGetValue(building, out var o) ? o : None;

        /// <summary>Forgets a demolished building's options (game-play-demolish-move-structures design §6).</summary>
        internal bool Remove(StructureRef building) => _all.Remove(building);

        /// <summary>The running cost of <paramref name="building"/>'s options per game hour. Allocates nothing.</summary>
        public double RunningCostPerHourTaler(StructureRef building) => _all.TryGetValue(building, out var o) ? o.RunningCostPerHourTaler() : 0;

        /// <summary>Every building with at least one option enabled, in a stable order (kind, then id), for saving.</summary>
        public List<KeyValuePair<StructureRef, AccommodationOptions>> Sorted()
        {
            var list = new List<KeyValuePair<StructureRef, AccommodationOptions>>();
            foreach (var pair in _all)
            {
                if (pair.Value.Flags != 0)
                {
                    list.Add(pair);
                }
            }

            list.Sort((a, b) => a.Key.CompareTo(b.Key));
            return list;
        }

        internal AccommodationOptions For(StructureRef building)
        {
            if (!_all.TryGetValue(building, out var o))
            {
                o = new AccommodationOptions();
                _all[building] = o;
            }

            return o;
        }

        internal void Clear() => _all.Clear();
    }
}
