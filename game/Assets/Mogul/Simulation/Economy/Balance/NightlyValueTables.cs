using System;
using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Accommodation.Lodging;

namespace Mogul.Simulation.Economy
{
    /// <summary>
    /// The nightly value per guest per night by accommodation type, chalet size and stars (balance file section
    /// <c>accommodation.nightlyValuePerGuest</c>; game-economy-accommodation-income design D3). Hotels and apartments use
    /// one table each for both variants; chalets one table per size. A star the table lacks clamps to the nearest star
    /// present.
    /// </summary>
    public sealed class NightlyValueTables
    {
        public const string Hotel = "hotel";
        public const string Apartment = "apartment";
        public const string Guesthouse = "guesthouse";
        public const string Hostel = "hostel";
        public const string ChaletSmall = "chalet.small";
        public const string ChaletMedium = "chalet.medium";
        public const string ChaletLarge = "chalet.large";

        /// <summary>Every table the balance file must hold.</summary>
        public static readonly IReadOnlyList<string> Keys = new[] { Hotel, Apartment, Guesthouse, Hostel, ChaletSmall, ChaletMedium, ChaletLarge };

        private readonly Dictionary<string, SortedDictionary<int, long>> _tables;

        public NightlyValueTables(IDictionary<string, IDictionary<int, long>> tables)
        {
            if (tables == null)
            {
                throw new ArgumentNullException(nameof(tables));
            }

            _tables = new Dictionary<string, SortedDictionary<int, long>>(StringComparer.Ordinal);
            foreach (var pair in tables)
            {
                _tables[pair.Key] = new SortedDictionary<int, long>(pair.Value ?? new Dictionary<int, long>());
            }
        }

        /// <summary>The tables by key; each maps stars to Taler per guest per night, in star order.</summary>
        public IReadOnlyDictionary<string, SortedDictionary<int, long>> Tables => _tables;

        /// <summary>The table key of a lodging type, and for chalets its size.</summary>
        public static string KeyOf(LodgingType type, LodgingSize size) => type switch
        {
            LodgingType.Chalet => size switch
            {
                LodgingSize.Medium => ChaletMedium,
                LodgingSize.Large => ChaletLarge,
                _ => ChaletSmall,
            },
            LodgingType.Guesthouse => Guesthouse,
            _ => Hostel,
        };

        /// <summary>The table key of a hotel (true) or an apartment (false).</summary>
        public static string KeyOf(bool hotel) => hotel ? Hotel : Apartment;

        /// <summary>
        /// Taler per guest per night from table <paramref name="key"/> at <paramref name="stars"/>; a star the table
        /// lacks takes the nearest star present (the lower one on a tie). Throws for an unknown or empty table.
        /// </summary>
        public double PerGuest(string key, int stars)
        {
            if (key == null || !_tables.TryGetValue(key, out var table) || table.Count == 0)
            {
                throw new KeyNotFoundException($"No nightly value table '{key}' in the balance file.");
            }

            if (table.TryGetValue(stars, out var exact))
            {
                return exact;
            }

            var best = table.First();
            foreach (var pair in table)
            {
                if (Math.Abs(pair.Key - stars) < Math.Abs(best.Key - stars))
                {
                    best = pair;
                }
            }

            return best.Value;
        }

        /// <summary>The highest value of table <paramref name="key"/>.</summary>
        public long TopValue(string key) => _tables.TryGetValue(key, out var t) && t.Count > 0 ? t.Values.Max() : 0;
    }
}
