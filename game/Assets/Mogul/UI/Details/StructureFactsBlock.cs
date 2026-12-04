using System;
using Mogul.Simulation.Session;
using Mogul.Simulation.Structures;
using Mogul.UI.Hud;
using UnityEngine.UIElements;

namespace Mogul.UI.Details
{
    /// <summary>
    /// The common facts at the top of every structure's details (structure-details spec "Common facts", design §2):
    /// type, build date ("Before records" when unknown), running cost per game hour and revenue today and this season.
    /// The name is the panel's title. Refreshed with its content every frame the panel is open.
    /// </summary>
    public sealed class StructureFactsBlock
    {
        public const string BeforeRecords = "Before records";

        public StructureFactsBlock(VisualElement parent, StructureRef structure)
        {
            Structure = structure;
            Root = new VisualElement { name = "structure-facts", pickingMode = PickingMode.Ignore };
            parent.Add(Root);
            TypeLabel = DetailsRows.Row(Root, "Type", "facts-type");
            BuiltLabel = DetailsRows.Row(Root, "Built", "facts-built");
            RunningCostLabel = DetailsRows.Row(Root, "Running cost", "facts-running-cost");
            RevenueTodayLabel = DetailsRows.Row(Root, "Revenue today", "facts-revenue-today");
            RevenueSeasonLabel = DetailsRows.Row(Root, "Revenue this season", "facts-revenue-season");
        }

        public StructureRef Structure { get; }

        public VisualElement Root { get; }

        public Label TypeLabel { get; }

        public Label BuiltLabel { get; }

        public Label RunningCostLabel { get; }

        public Label RevenueTodayLabel { get; }

        public Label RevenueSeasonLabel { get; }

        /// <summary>The structure's name from the last refresh (the panel title); null when it is gone.</summary>
        public string Name { get; private set; }

        public void Refresh(GameSession session)
        {
            var facts = session?.Facts.For(Structure);
            if (facts == null)
            {
                return;
            }

            Name = facts.Name;
            TypeLabel.text = facts.TypeName;
            BuiltLabel.text = BuildDateText(facts.BuiltOnGameSeconds);
            RunningCostLabel.text = PerHour(facts.RunningCostPerHourTaler);
            RevenueTodayLabel.text = HudFormat.Taler(facts.RevenueTodayTaler);
            RevenueSeasonLabel.text = HudFormat.Taler(facts.RevenueSeasonTaler);
        }

        /// <summary><c>3 December 2026</c>, or "Before records" for a structure from an older save.</summary>
        public static string BuildDateText(long? gameSeconds)
        {
            if (gameSeconds == null)
            {
                return BeforeRecords;
            }

            var date = Mogul.Simulation.Time.GameCalendar.LocalDateTimeAt(gameSeconds.Value);
            return date.Day + " " + System.Globalization.CultureInfo.InvariantCulture.DateTimeFormat.GetMonthName(date.Month) + " " + date.Year;
        }

        /// <summary><c>Tl 5 / h</c>: Taler per game hour, rounded to whole Taler.</summary>
        public static string PerHour(double talerPerHour) =>
            HudFormat.Taler((long)Math.Round(talerPerHour, MidpointRounding.AwayFromZero)) + " / h";
    }
}
