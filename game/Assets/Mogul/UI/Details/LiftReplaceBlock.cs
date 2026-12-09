using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Lifts;
using Mogul.Simulation.Lifts.CableCar;
using Mogul.Simulation.Lifts.Gondola;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Session;
using UnityEngine.UIElements;

namespace Mogul.UI.Details
{
    /// <summary>
    /// Where the in-world preview of a replacement is drawn (lift-replacement "Preview on the existing line"): the
    /// presentation sets <see cref="ShowPreview"/>, the lift panel calls it with the preview shown, and with null when
    /// it closes. The preview is never part of the world.
    /// </summary>
    public static class LiftReplaceLinks
    {
        public static Action<LiftReplacePreview> ShowPreview { get; set; }
    }

    /// <summary>
    /// Replacing a lift from its panel (lift-replacement spec): the Replace button (disabled with "Works in progress"
    /// under works), the type choice with a card per eligible type (name, capacity, price and work time; locked types
    /// with a lock, the reason and Open Research) and Cancel, then the preview on the existing stations with its price,
    /// work time and reasons, and Confirm, Back and Cancel. Controls are at least 44×44 px.
    /// </summary>
    public sealed class LiftReplaceBlock
    {
        public const string ReplaceText = "Replace";
        public const string ChoiceTitle = "Replace with";
        public const string LockIcon = "\U0001F512";
        public const float HitTarget = 44f;

        private readonly Func<GameSession> _session;
        private readonly List<Card> _cards = new List<Card>();

        public LiftReplaceBlock(VisualElement parent, Func<GameSession> session, int liftId)
        {
            _session = session;
            LiftId = liftId;
            Root = new VisualElement { name = "lift-replace" };
            parent.Add(Root);
            ReplaceButton = Control(Root, ReplaceText, "lift-replace-button", Open, true);

            Choice = Panel("lift-replace-choice");
            var title = new Label(ChoiceTitle) { pickingMode = PickingMode.Ignore };
            title.AddToClassList("body");
            title.AddToClassList("details-panel__section");
            Choice.Add(title);
            Cards = new VisualElement { name = "lift-replace-cards" };
            Choice.Add(Cards);
            ChoiceCancelButton = Control(Choice, "Cancel", "lift-replace-choice-cancel", Cancel, true);

            Preview = Panel("lift-replace-preview");
            PreviewTitle = Text(Preview, "lift-replace-preview-title");
            PreviewTitle.AddToClassList("details-panel__section");
            PreviewFigures = Text(Preview, "lift-replace-preview-figures");
            PreviewReasons = Text(Preview, "lift-replace-preview-reasons");
            var buttons = new VisualElement();
            buttons.AddToClassList("details-confirm__buttons");
            Preview.Add(buttons);
            CancelButton = Control(buttons, "Cancel", "lift-replace-cancel", Cancel, false);
            BackButton = Control(buttons, "Back", "lift-replace-back", Back, false);
            ConfirmButton = Control(buttons, "Confirm", "lift-replace-ok", Confirm, false);
        }

        public int LiftId { get; }

        public VisualElement Root { get; }

        /// <summary>Replace, or "Works in progress" and disabled while the lift has works.</summary>
        public Button ReplaceButton { get; }

        /// <summary>The type choice; shown after Replace.</summary>
        public VisualElement Choice { get; }

        public VisualElement Cards { get; }

        public Button ChoiceCancelButton { get; }

        /// <summary>The preview of the chosen type; shown after a card is chosen.</summary>
        public VisualElement Preview { get; }

        public Label PreviewTitle { get; }

        /// <summary>Price, work time and capacity.</summary>
        public Label PreviewFigures { get; }

        /// <summary>Why Confirm is disabled, in words; empty when it is enabled.</summary>
        public Label PreviewReasons { get; }

        public Button ConfirmButton { get; }

        public Button BackButton { get; }

        public Button CancelButton { get; }

        public IReadOnlyList<Card> CardList => _cards;

        public Card CardOf(string typeId) => _cards.Find(c => c.TypeId == typeId);

        public bool IsChoosing => Shown(Choice);

        public bool IsPreviewing => Shown(Preview);

        /// <summary>The preview shown; null when none is.</summary>
        public LiftReplacePreview ShownPreview { get; private set; }

        public void Refresh()
        {
            var session = _session();
            if (session == null)
            {
                return;
            }

            var works = session.LiftWorks.HasWorks(LiftId);
            ReplaceButton.text = works ? GameSession.WorksInProgressText : ReplaceText;
            ReplaceButton.SetEnabled(!works && session.ReplacementTargets(LiftId).Count > 0);
            if (works && (IsChoosing || IsPreviewing))
            {
                Cancel();
            }

            foreach (var card in _cards)
            {
                card.Refresh(session);
            }

            if (IsPreviewing && ShownPreview != null)
            {
                ShowFigures(session, ShownPreview);
            }
        }

        /// <summary>Replace: opens the type choice with a card per eligible type.</summary>
        public void Open()
        {
            var session = _session();
            if (session == null || session.LiftWorks.HasWorks(LiftId))
            {
                return;
            }

            Cards.Clear();
            _cards.Clear();
            foreach (var typeId in session.ReplacementTargets(LiftId))
            {
                var card = new Card(this, typeId, session.PlanReplacement(LiftId, typeId));
                _cards.Add(card);
                Cards.Add(card.Root);
                card.Refresh(session);
            }

            Show(Choice, true);
            Show(Preview, false);
            Show(ReplaceButton, false);
        }

        /// <summary>Chooses a type (an unlocked card): shows its preview on the existing stations.</summary>
        public void Choose(string typeId)
        {
            var session = _session();
            if (session == null || !session.IsLiftUnlocked(typeId))
            {
                return;
            }

            var preview = session.PlanReplacement(LiftId, typeId);
            if (preview == null)
            {
                return;
            }

            ShownPreview = preview;
            PreviewTitle.text = TypeName(typeId);
            ShowFigures(session, preview);
            Show(Choice, false);
            Show(Preview, true);
            LiftReplaceLinks.ShowPreview?.Invoke(preview);
        }

        /// <summary>Back: from the preview to the type choice.</summary>
        public void Back()
        {
            HidePreview();
            Show(Preview, false);
            Show(Choice, true);
        }

        /// <summary>Cancel: closes the choice or preview; nothing changes.</summary>
        public void Cancel()
        {
            HidePreview();
            Show(Choice, false);
            Show(Preview, false);
            Show(ReplaceButton, true);
        }

        /// <summary>Confirm: charges the price and starts the replacement works.</summary>
        public void Confirm()
        {
            var session = _session();
            var preview = ShownPreview;
            if (session == null || preview == null || BlockedReason(session, preview) != null)
            {
                return;
            }

            if (session.ConfirmReplacement(LiftId, preview.TargetTypeId, out _))
            {
                Cancel();
                Refresh();
            }
        }

        /// <summary>Why the preview can't be confirmed: the line's reasons, Locked, or Not enough money; null when it can.</summary>
        public static string BlockedReason(GameSession session, LiftReplacePreview preview)
        {
            if (!preview.IsUnlocked)
            {
                return Mogul.UI.Build.TowLift.TowLiftTypePicker.RequiresText(session.Research.LockingProject(preview.TargetTypeId)?.Name ?? TypeName(preview.TargetTypeId));
            }

            if (!preview.IsLineValid)
            {
                return string.Join("\n", Reasons(preview).Distinct());
            }

            return session.BalanceTaler < preview.Price ? LiftUpgradesBlock.NotEnoughMoneyText : null;
        }

        /// <summary>The line's problems in words, by the target's family.</summary>
        public static IEnumerable<string> Reasons(LiftReplacePreview preview)
        {
            if (preview.TowPlan != null)
            {
                var type = TowLiftCatalogue.Get(preview.TargetTypeId);
                return preview.TowPlan.Issues.Select(i => Mogul.UI.Build.TowLift.TowLineIssueText.Format(i, type));
            }

            if (preview.GondolaPlan != null)
            {
                var type = GondolaLiftCatalogue.Get(preview.TargetTypeId);
                return preview.GondolaPlan.Issues.Select(i => Mogul.UI.Build.Gondola.GondolaLineIssueText.Format(i, type));
            }

            return preview.CableCarPlan != null
                ? preview.CableCarPlan.Issues.Select(i => Mogul.UI.Build.CableCar.CableCarLineIssueText.Format(i))
                : Enumerable.Empty<string>();
        }

        /// <summary>"Tl 1,200,000 · 3 days of works · 1,200 riders / h".</summary>
        public static string FiguresText(LiftReplacePreview preview) =>
            Mogul.UI.Hud.HudFormat.Taler(preview.Price) + " · " + LiftUpgradesBlock.DaysText(preview.WorkDays) + " of works · "
            + Math.Round(preview.Capacity).ToString("N0", CultureInfo.InvariantCulture) + " riders / h";

        public static string TypeName(string typeId)
        {
            if (TowLiftCatalogue.TryGet(typeId, out var tow))
            {
                return tow.DisplayName;
            }

            if (GondolaLiftCatalogue.TryGet(typeId, out var gondola))
            {
                return gondola.DisplayName;
            }

            return CableCarCatalogue.TryGet(typeId, out var car) ? car.DisplayName : typeId;
        }

        private void ShowFigures(GameSession session, LiftReplacePreview preview)
        {
            PreviewFigures.text = FiguresText(preview);
            var reason = BlockedReason(session, preview);
            PreviewReasons.text = reason ?? string.Empty;
            ConfirmButton.SetEnabled(reason == null);
        }

        private void HidePreview()
        {
            if (ShownPreview != null)
            {
                ShownPreview = null;
                LiftReplaceLinks.ShowPreview?.Invoke(null);
            }
        }

        private VisualElement Panel(string name)
        {
            var panel = new VisualElement { name = name };
            panel.style.display = DisplayStyle.None;
            Root.Add(panel);
            return panel;
        }

        private static Label Text(VisualElement parent, string name)
        {
            var label = new Label { name = name, pickingMode = PickingMode.Ignore };
            label.AddToClassList("body");
            label.style.whiteSpace = WhiteSpace.Normal;
            parent.Add(label);
            return label;
        }

        private static Button Control(VisualElement parent, string text, string name, Action clicked, bool wide)
        {
            var button = new Button(clicked) { text = text, name = name };
            button.AddToClassList("mogul-button");
            button.AddToClassList(wide ? "details-panel__wide-button" : "details-panel__button");
            button.style.minWidth = HitTarget;
            button.style.minHeight = HitTarget;
            parent.Add(button);
            return button;
        }

        private static void Show(VisualElement e, bool shown) => e.style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;

        private static bool Shown(VisualElement e) => e.style.display != DisplayStyle.None;

        /// <summary>One type card: name, capacity, price and work time; a lock with the reason and Open Research when locked.</summary>
        public sealed class Card
        {
            private readonly LiftReplacePreview _preview;

            internal Card(LiftReplaceBlock block, string typeId, LiftReplacePreview preview)
            {
                TypeId = typeId;
                _preview = preview;
                Root = new VisualElement { name = "lift-replace-card-" + typeId };
                Root.style.marginBottom = 6;
                Name = Text(Root, "name");
                Name.text = TypeName(typeId);
                Name.style.unityFontStyleAndWeight = UnityEngine.FontStyle.Bold;
                Figures = Text(Root, "figures");
                Figures.text = preview != null ? FiguresText(preview) : string.Empty;
                LockRow = Text(Root, "lock");
                var line = new VisualElement();
                line.style.flexDirection = FlexDirection.Row;
                Root.Add(line);
                ChooseButton = Control(line, "Choose", "choose", () => block.Choose(TypeId), false);
                OpenResearchButton = Control(line, LiftUpgradesBlock.OpenResearchText, "open-research",
                    () => Mogul.UI.Hud.ResearchLinks.OpenResearch?.Invoke(), false);
            }

            public string TypeId { get; }

            public VisualElement Root { get; }

            public Label Name { get; }

            public Label Figures { get; }

            /// <summary>The lock icon and "Requires research: …"; empty when unlocked.</summary>
            public Label LockRow { get; }

            public Button ChooseButton { get; }

            public Button OpenResearchButton { get; }

            public bool IsLocked { get; private set; }

            internal void Refresh(GameSession session)
            {
                IsLocked = !session.IsLiftUnlocked(TypeId);
                LockRow.text = IsLocked
                    ? LockIcon + " " + Mogul.UI.Build.TowLift.TowLiftTypePicker.RequiresText(session.Research.LockingProject(TypeId)?.Name ?? TypeName(TypeId))
                    : string.Empty;
                Show(LockRow, IsLocked);
                ChooseButton.SetEnabled(!IsLocked);
                Show(OpenResearchButton, IsLocked);
            }
        }
    }
}
