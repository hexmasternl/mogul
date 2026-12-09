using System.Globalization;
using Mogul.Simulation.Services.Retail;
using Mogul.UI.Hud;

namespace Mogul.UI.Build.Services
{
    /// <summary>
    /// The player-facing texts of retail placement (game-play-ski-rental-and-shop spec retail-placement, "Retail cards
    /// in the Services picker"): the card of each design, the step title and the figures line. The validity reasons are
    /// the service buildings' (<see cref="ServiceIssueText"/>): retail runs on the same placement rules.
    /// </summary>
    public static class RetailIssueText
    {
        private static readonly CultureInfo Figures = CultureInfo.GetCultureInfo("en-GB");

        /// <summary>The picker key of a design: its id without the <c>retail.</c> prefix, e.g. <c>ski-rental</c>.</summary>
        public static string KeyOf(in RetailDesign design)
        {
            const string prefix = "retail.";
            var id = design.Id ?? string.Empty;
            return "retail-" + (id.StartsWith(prefix, System.StringComparison.Ordinal) ? id.Substring(prefix.Length) : id);
        }

        /// <summary>"Place the ski rental", "Place the slope-side shop".</summary>
        public static string Step(in RetailDesign design) => "Place the " + design.Name.ToLowerInvariant();

        public static string FootprintText(in RetailDesign design) =>
            $"{design.FootprintM.x.ToString("0.#", Figures)} × {design.FootprintM.y.ToString("0.#", Figures)} m";

        public static string RegionText(in RetailDesign design) => design.ValleyOnly ? ServicePicker.ValleyOnlyText : ServicePicker.AnywhereText;

        /// <summary>"Rents gear, serves 90 per hour" or "Sells accessories, holds 20 shoppers".</summary>
        public static string DoesText(in RetailDesign design) =>
            design.Kind == RetailKind.Rental
                ? $"Rents gear, serves {design.ServicePerHour.ToString(Figures)} per hour"
                : $"Sells accessories, holds {design.Capacity.ToString(Figures)} shoppers";

        /// <summary>"Tl 250,000".</summary>
        public static string PriceText(long taler) => HudFormat.Taler(taler);

        /// <summary>
        /// The card: name, picture, footprint, region and what it does as facts, and its build price (without trees) in
        /// the card's price row (game-ui-build-cards design §1, §4).
        /// </summary>
        public static ServiceCard Card(in RetailDesign design, long priceTaler) =>
            new ServiceCard(KeyOf(design), design.Name,
                    new ServiceCardLine("footprint", FootprintText(design)),
                    new ServiceCardLine("region", RegionText(design)),
                    new ServiceCardLine(design.Kind == RetailKind.Rental ? "rate" : "capacity", DoesText(design)))
                .WithPicture(design.Id)
                .WithPrice(new Mogul.Simulation.Economy.CardPrice(priceTaler, false));

        /// <summary>The step bar's figures line: the design's name, and how many trees placing removes.</summary>
        public static string FiguresLine(in RetailDesign design, int treesRemoved) =>
            treesRemoved <= 0
                ? design.Name
                : $"{design.Name} · {treesRemoved} {(treesRemoved == 1 ? "tree" : "trees")} removed";
    }
}
