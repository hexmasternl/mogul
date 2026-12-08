using System;
using System.Collections.Generic;
using Unity.Mathematics;

namespace Mogul.Simulation.Accommodation.Lodging
{
    /// <summary>
    /// The 9 lodging designs (game-play-chalets-guesthouses-hostels design §1, lodging-catalogue spec): Small, Medium
    /// and Large chalets, guesthouses and hostels, in that order.
    /// </summary>
    public static class LodgingCatalogue
    {
        public const LodgingService ChaletServices = LodgingService.PrivateKitchen | LodgingService.Fireplace;
        public const LodgingService GuesthouseServices = LodgingService.Breakfast;
        public const LodgingService HostelServices = LodgingService.SharedKitchen | LodgingService.CommonRoom;

        public static readonly BudgetMix ChaletBudgets = new BudgetMix(0, 0, 50, 50);
        public static readonly BudgetMix GuesthouseBudgets = new BudgetMix(40, 60, 0, 0);
        public static readonly BudgetMix HostelBudgets = new BudgetMix(100, 0, 0, 0);

        private static readonly LodgingDesign[] Designs = Build();
        private static readonly Dictionary<string, LodgingDesign> ById = Index(Designs);

        public static IReadOnlyList<LodgingDesign> All => Designs;

        public static LodgingDesign Get(string id) =>
            TryGet(id, out var design) ? design : throw new KeyNotFoundException($"No lodging design '{id}'.");

        public static bool TryGet(string id, out LodgingDesign design)
        {
            if (id != null && ById.TryGetValue(id, out design))
            {
                return true;
            }

            design = default;
            return false;
        }

        public static LodgingDesign Get(LodgingType type, LodgingSize size) => Get(IdOf(type, size));

        /// <summary><c>chalet.small</c>, <c>guesthouse.medium</c>, <c>hostel.large</c>, …</summary>
        public static string IdOf(LodgingType type, LodgingSize size) =>
            $"{type.ToString().ToLowerInvariant()}.{size.ToString().ToLowerInvariant()}";

        public static LodgingService ServicesOf(LodgingType type) => type switch
        {
            LodgingType.Chalet => ChaletServices,
            LodgingType.Guesthouse => GuesthouseServices,
            _ => HostelServices,
        };

        public static LodgingRegions RegionsOf(LodgingType type) =>
            type == LodgingType.Chalet ? LodgingRegions.Valley | LodgingRegions.Mountain : LodgingRegions.Valley;

        public static BudgetMix BudgetsOf(LodgingType type) => type switch
        {
            LodgingType.Chalet => ChaletBudgets,
            LodgingType.Guesthouse => GuesthouseBudgets,
            _ => HostelBudgets,
        };

        private static LodgingDesign[] Build()
        {
            var rows = new (LodgingType Type, LodgingSize Size, int Units, int Guests, float2 Footprint, int Levels)[]
            {
                (LodgingType.Chalet, LodgingSize.Small, 1, 6, new float2(10f, 8f), 2),
                (LodgingType.Chalet, LodgingSize.Medium, 1, 8, new float2(12f, 9f), 2),
                (LodgingType.Chalet, LodgingSize.Large, 1, 12, new float2(14f, 11f), 3),
                (LodgingType.Guesthouse, LodgingSize.Small, 6, 12, new float2(12f, 10f), 2),
                (LodgingType.Guesthouse, LodgingSize.Medium, 10, 20, new float2(14f, 11f), 3),
                (LodgingType.Guesthouse, LodgingSize.Large, 15, 30, new float2(18f, 12f), 3),
                (LodgingType.Hostel, LodgingSize.Small, 24, 24, new float2(14f, 10f), 2),
                (LodgingType.Hostel, LodgingSize.Medium, 48, 48, new float2(18f, 12f), 3),
                (LodgingType.Hostel, LodgingSize.Large, 80, 80, new float2(24f, 12f), 4),
            };

            var list = new LodgingDesign[rows.Length];
            for (var i = 0; i < rows.Length; i++)
            {
                var r = rows[i];
                list[i] = new LodgingDesign(IdOf(r.Type, r.Size), r.Type, r.Size, r.Units, r.Guests, r.Footprint, r.Levels,
                    ServicesOf(r.Type), RegionsOf(r.Type), BudgetsOf(r.Type));
            }

            return list;
        }

        private static Dictionary<string, LodgingDesign> Index(IEnumerable<LodgingDesign> designs)
        {
            var map = new Dictionary<string, LodgingDesign>(StringComparer.Ordinal);
            foreach (var d in designs)
            {
                map.Add(d.Id, d);
            }

            return map;
        }
    }
}
