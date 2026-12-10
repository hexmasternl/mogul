using System.Globalization;
using Mogul.Simulation.Services.Amenities;
using Mogul.UI.Hud;

namespace Mogul.UI.Build.Services
{
    /// <summary>
    /// The player-facing texts of amenity placement (amenity-placement spec, "Amenity cards in the Services picker"): the
    /// card of each design, the step title and the figures line. The validity reasons are the service buildings'
    /// (<see cref="ServiceIssueText"/>): amenities run on the slope-side retail rules.
    /// </summary>
    public static class AmenityIssueText
    {
        private static readonly CultureInfo Figures = CultureInfo.GetCultureInfo("en-GB");

        /// <summary>The picker key of a design: <c>amenity-pass-office</c>, <c>amenity-lockers</c>, <c>amenity-toilets</c>.</summary>
        public static string KeyOf(in AmenityDesign design)
        {
            const string prefix = "amenity.";
            var id = design.Id ?? string.Empty;
            return "amenity-" + (id.StartsWith(prefix, System.StringComparison.Ordinal) ? id.Substring(prefix.Length) : id);
        }

        /// <summary>"Place the lift pass office".</summary>
        public static string Step(in AmenityDesign design) => "Place the " + design.Name.ToLowerInvariant();

        public static string FootprintText(in AmenityDesign design) =>
            $"{design.FootprintM.x.ToString("0.#", Figures)} × {design.FootprintM.y.ToString("0.#", Figures)} m";

        /// <summary>"Sells 120 passes per hour", "80 lockers", "6 at once".</summary>
        public static string CapacityText(in AmenityDesign design) => design.Kind switch
        {
            AmenityKind.PassOffice => $"Sells {design.Capacity.ToString(Figures)} passes per hour",
            AmenityKind.Lockers => $"{design.Capacity.ToString(Figures)} lockers",
            _ => $"{design.Capacity.ToString(Figures)} at once",
        };

        /// <summary>
        /// The card: name, footprint, capacity, "Anywhere" and the build price (without trees). No picture yet: the build
        /// thumbnails are rendered from the art models, which are still placeholders.
        /// </summary>
        public static ServiceCard Card(in AmenityDesign design, long priceTaler) =>
            new ServiceCard(KeyOf(design), design.Name,
                    new ServiceCardLine("footprint", FootprintText(design)),
                    new ServiceCardLine("capacity", CapacityText(design)),
                    new ServiceCardLine("region", ServicePicker.AnywhereText))
                .WithPrice(new Mogul.Simulation.Economy.CardPrice(priceTaler, false));

        /// <summary>The step bar's figures line: the design's name, and how many trees placing removes.</summary>
        public static string FiguresLine(in AmenityDesign design, int treesRemoved) =>
            treesRemoved <= 0
                ? design.Name
                : $"{design.Name} · {treesRemoved} {(treesRemoved == 1 ? "tree" : "trees")} removed";

        /// <summary>HudFormat for the price row.</summary>
        public static string PriceText(long taler) => HudFormat.Taler(taler);
    }
}
