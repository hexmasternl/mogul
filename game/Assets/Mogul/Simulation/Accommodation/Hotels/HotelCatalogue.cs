using System;
using System.Collections.Generic;

namespace Mogul.Simulation.Accommodation.Hotels
{
    /// <summary>The 6 hotel designs (design §1): 3 sizes × Regular/Luxurious.</summary>
    public static class HotelCatalogue
    {
        public const HotelAddOn RegularAddOns = HotelAddOn.SwimmingPool | HotelAddOn.Sauna | HotelAddOn.Bar | HotelAddOn.Restaurant;

        public const HotelAddOn LuxuriousAddOns =
            RegularAddOns | HotelAddOn.Spa | HotelAddOn.MassageSalon | HotelAddOn.Nightclub | HotelAddOn.SushiRestaurant;

        private static readonly HotelDesign[] Designs = Build();
        private static readonly Dictionary<string, HotelDesign> ById = Index(Designs);

        public static IReadOnlyList<HotelDesign> All => Designs;

        public static HotelDesign Get(string id) =>
            TryGet(id, out var design) ? design : throw new KeyNotFoundException($"No hotel design '{id}'.");

        public static bool TryGet(string id, out HotelDesign design)
        {
            if (id != null && ById.TryGetValue(id, out design))
            {
                return true;
            }

            design = default;
            return false;
        }

        public static HotelDesign Get(HotelSize size, HotelVariant variant) => Get(IdOf(size, variant));

        public static string IdOf(HotelSize size, HotelVariant variant) =>
            $"hotel.{size.ToString().ToLowerInvariant()}.{variant.ToString().ToLowerInvariant()}";

        private static HotelDesign[] Build()
        {
            var sizes = new (HotelSize Size, int Stories, int MaxSections)[]
            {
                (HotelSize.Small, 4, 4),
                (HotelSize.Medium, 8, 6),
                (HotelSize.Large, 20, 8),
            };

            var list = new List<HotelDesign>(6);
            foreach (var s in sizes)
            {
                foreach (HotelVariant variant in Enum.GetValues(typeof(HotelVariant)))
                {
                    var addOns = variant == HotelVariant.Luxurious ? LuxuriousAddOns : RegularAddOns;
                    list.Add(new HotelDesign(IdOf(s.Size, variant), s.Size, variant, s.Stories, s.MaxSections, addOns));
                }
            }

            return list.ToArray();
        }

        private static Dictionary<string, HotelDesign> Index(IEnumerable<HotelDesign> designs)
        {
            var map = new Dictionary<string, HotelDesign>(StringComparer.Ordinal);
            foreach (var d in designs)
            {
                map.Add(d.Id, d);
            }

            return map;
        }
    }

    /// <summary>Switching add-ons on a hotel within what its design allows (design §1).</summary>
    public static class HotelAddOns
    {
        /// <summary>
        /// Switches one add-on on or off. Returns false, with <paramref name="next"/> equal to
        /// <paramref name="current"/>, when <paramref name="addOn"/> is not a single flag the design allows.
        /// </summary>
        public static bool TrySet(in HotelDesign design, HotelAddOn current, HotelAddOn addOn, bool on, out HotelAddOn next)
        {
            var single = addOn != HotelAddOn.None && ((int)addOn & ((int)addOn - 1)) == 0;
            if (!single || (design.AllowedAddOns & addOn) == 0)
            {
                next = current;
                return false;
            }

            next = on ? current | addOn : current & ~addOn;
            return true;
        }

        /// <summary>True when every add-on in <paramref name="addOns"/> is allowed on the design.</summary>
        public static bool AreAllowed(in HotelDesign design, HotelAddOn addOns) => (addOns & ~design.AllowedAddOns) == 0;
    }
}
