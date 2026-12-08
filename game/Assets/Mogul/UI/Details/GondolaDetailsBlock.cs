using System;
using Mogul.Simulation.Lifts.Gondola;
using Mogul.Simulation.Session;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.UI.Details
{
    /// <summary>
    /// The gondola rows of a lift panel (object-details-panel spec "Gondola details"): whether it has a mid-station, that
    /// it carries riders up and down, and the six cabin colours as swatches of at least 44×44 px, each with its name, the
    /// current one marked with a check mark (not by colour alone). Tapping a swatch recolours every cabin at once.
    /// </summary>
    public sealed class GondolaDetailsBlock
    {
        public const float SwatchSize = 44f;
        public const string CheckMark = "✓";
        public const string CurrentClass = "details-panel__swatch--current";
        public const string BothWaysText = "Riders up and down";

        private readonly Func<GameSession> _session;
        private readonly int _liftId;

        private GondolaDetailsBlock(VisualElement root, Func<GameSession> session, int liftId)
        {
            _session = session;
            _liftId = liftId;
            MidStationLabel = DetailsRows.Row(root, "Mid-station", "gondola-mid-station");
            DirectionLabel = DetailsRows.Row(root, "Carries", "gondola-direction");
            DirectionLabel.text = BothWaysText;
            DetailsRows.Section(root, "Cabin colour");
            var swatches = new VisualElement { name = "gondola-colours", pickingMode = PickingMode.Ignore };
            swatches.style.flexDirection = FlexDirection.Row;
            swatches.style.flexWrap = Wrap.Wrap;
            root.Add(swatches);
            Swatches = new Button[GondolaCabinColours.Count];
            Checks = new Label[GondolaCabinColours.Count];
            for (var i = 0; i < GondolaCabinColours.Count; i++)
            {
                var colour = i;
                var button = new Button(() => Choose(colour)) { name = "gondola-colour-" + i, text = string.Empty };
                button.AddToClassList("mogul-button");
                button.AddToClassList("details-panel__swatch");
                button.tooltip = GondolaCabinColours.Names[i];
                button.style.minWidth = SwatchSize;
                button.style.minHeight = SwatchSize;
                button.style.flexDirection = FlexDirection.Column;
                button.style.alignItems = Align.Center;
                button.style.marginRight = 4;
                button.style.marginBottom = 4;
                var chip = new VisualElement { name = "chip", pickingMode = PickingMode.Ignore };
                var rgb = GondolaCabinColours.Rgb[i];
                chip.style.backgroundColor = new Color(rgb.x, rgb.y, rgb.z);
                chip.style.width = 28;
                chip.style.height = 20;
                chip.style.justifyContent = Justify.Center;
                chip.style.alignItems = Align.Center;
                var check = new Label { name = "check", pickingMode = PickingMode.Ignore };
                check.style.color = rgb.x + rgb.y + rgb.z > 1.8f ? Color.black : Color.white;
                check.style.unityFontStyleAndWeight = FontStyle.Bold;
                chip.Add(check);
                var name = new Label(GondolaCabinColours.Names[i]) { name = "name", pickingMode = PickingMode.Ignore };
                name.AddToClassList("body");
                button.Add(chip);
                button.Add(name);
                swatches.Add(button);
                Swatches[i] = button;
                Checks[i] = check;
            }
        }

        /// <summary>The block for a gondola, or null for any other lift.</summary>
        public static GondolaDetailsBlock For(VisualElement root, Func<GameSession> session, int liftId) =>
            session()?.Lifts.FindGondolaLift(liftId) != null ? new GondolaDetailsBlock(root, session, liftId) : null;

        public Label MidStationLabel { get; }

        public Label DirectionLabel { get; }

        /// <summary>One per cabin colour, in <see cref="GondolaCabinColours"/> order.</summary>
        public Button[] Swatches { get; }

        /// <summary>The check mark on each swatch: "✓" on the current colour, empty otherwise.</summary>
        public Label[] Checks { get; }

        /// <summary>The index of the swatch marked as current, or -1.</summary>
        public int Current { get; private set; } = -1;

        public void Refresh()
        {
            var gondola = _session()?.Lifts.FindGondolaLift(_liftId);
            if (gondola == null)
            {
                return;
            }

            MidStationLabel.text = gondola.HasMidStation ? "Yes, riders can get on and off there" : "No";
            Current = gondola.CabinColour;
            for (var i = 0; i < Swatches.Length; i++)
            {
                var current = i == Current;
                Checks[i].text = current ? CheckMark : string.Empty;
                Swatches[i].EnableInClassList(CurrentClass, current);
            }
        }

        private void Choose(int colour)
        {
            var gondola = _session()?.Lifts.FindGondolaLift(_liftId);
            if (gondola != null && gondola.SetCabinColour(colour))
            {
                Refresh();
            }
        }

        /// <summary>Taps a swatch, as the player would.</summary>
        public void Tap(int colour) => Choose(colour);
    }
}
