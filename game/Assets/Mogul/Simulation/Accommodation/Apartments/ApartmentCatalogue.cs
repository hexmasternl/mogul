using System;
using System.Collections.Generic;
using Unity.Mathematics;

namespace Mogul.Simulation.Accommodation.Apartments
{
    /// <summary>The 8 apartment designs (design §1): 4 sizes × Regular/Luxurious.</summary>
    public static class ApartmentCatalogue
    {
        public const ApartmentService RegularServices =
            ApartmentService.Sauna | ApartmentService.ExtraBathroom | ApartmentService.Breakfast;

        public const ApartmentService LuxuriousServices =
            RegularServices | ApartmentService.Whirlpool | ApartmentService.IndoorPool | ApartmentService.Butler;

        private static readonly ApartmentDesign[] Designs = Build();
        private static readonly Dictionary<string, ApartmentDesign> ById = Index(Designs);

        public static IReadOnlyList<ApartmentDesign> All => Designs;

        public static ApartmentDesign Get(string id) =>
            TryGet(id, out var design) ? design : throw new KeyNotFoundException($"No apartment design '{id}'.");

        public static bool TryGet(string id, out ApartmentDesign design)
        {
            if (id != null && ById.TryGetValue(id, out design))
            {
                return true;
            }

            design = default;
            return false;
        }

        public static ApartmentDesign Get(ApartmentSize size, ApartmentVariant variant) => Get(IdOf(size, variant));

        public static string IdOf(ApartmentSize size, ApartmentVariant variant) =>
            $"apartment.{size.ToString().ToLowerInvariant()}.{variant.ToString().ToLowerInvariant()}";

        private static ApartmentDesign[] Build()
        {
            var sizes = new (ApartmentSize Size, float2 Footprint, int Levels, int Units, int Guests)[]
            {
                (ApartmentSize.Small, new float2(9f, 8f), 1, 1, 6),
                (ApartmentSize.Medium, new float2(12f, 9f), 1, 1, 8),
                (ApartmentSize.Double, new float2(12f, 9f), 2, 2, 8),
                (ApartmentSize.Large, new float2(15f, 11f), 3, 1, 18),
            };

            var list = new List<ApartmentDesign>(8);
            foreach (var s in sizes)
            {
                foreach (ApartmentVariant variant in Enum.GetValues(typeof(ApartmentVariant)))
                {
                    var luxurious = variant == ApartmentVariant.Luxurious;
                    list.Add(new ApartmentDesign(IdOf(s.Size, variant), s.Size, variant, s.Levels, luxurious, s.Footprint,
                        s.Units, s.Guests, luxurious ? LuxuriousServices : RegularServices));
                }
            }

            return list.ToArray();
        }

        private static Dictionary<string, ApartmentDesign> Index(IEnumerable<ApartmentDesign> designs)
        {
            var map = new Dictionary<string, ApartmentDesign>(StringComparer.Ordinal);
            foreach (var d in designs)
            {
                map.Add(d.Id, d);
            }

            return map;
        }
    }
}
