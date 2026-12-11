using System;
using System.Text;
using Mogul.Simulation.Demolition;
using Mogul.Simulation.Session;
using Mogul.Simulation.Structures;
using Mogul.UI.Hud;
using UnityEngine.UIElements;

namespace Mogul.UI.Details
{
    /// <summary>
    /// The Demolish and Move buttons at the foot of every structure's details content, and the demolition confirmation
    /// (structure-demolition "Demolish in every details panel", "Demolition confirmation"; building-relocation "Move in
    /// building panels"; game-play-demolish-move-structures tasks 7.2, 7.3). Both buttons are at least 44 × 44 px and work
    /// with one tap or click; the confirmation shows the name, refund, fee, net, warnings and the guests and staff affected,
    /// all as text, with on-screen Confirm and Cancel. Cancel changes nothing; Confirm books the net and closes the panel.
    /// </summary>
    public sealed class StructureActionsBlock
    {
        public const string DemolishText = "Demolish";
        public const string MoveText = "Move";
        public const string ConfirmText = "Demolish";
        public const string CancelText = "Cancel";
        public const float MinTargetPx = 44f;

        private readonly Func<GameSession> _session;

        public StructureActionsBlock(VisualElement parent, Func<GameSession> session, StructureRef structure, bool canMove)
        {
            _session = session;
            Structure = structure;
            Root = new VisualElement { name = "structure-actions" };
            Root.style.marginTop = 8f;
            parent.Add(Root);
            // Kept at the foot of the content when rows are added after it.
            parent.RegisterCallback<GeometryChangedEvent>(_ =>
            {
                if (Root.parent == parent && parent.IndexOf(Root) != parent.childCount - 1)
                {
                    Root.BringToFront();
                }
            });

            var row = new VisualElement { name = "structure-actions-row" };
            row.style.flexDirection = FlexDirection.Row;
            Root.Add(row);
            if (canMove)
            {
                MoveButton = Touchable(DetailsRows.WideButton(row, MoveText, "structure-move", () => StructureActions.StartMove(Structure)));
            }

            DemolishButton = Touchable(DetailsRows.WideButton(row, DemolishText, "structure-demolish", Open));

            Dialog = new VisualElement { name = "demolition-confirm" };
            Dialog.AddToClassList("panel");
            Dialog.style.display = DisplayStyle.None;
            Root.Add(Dialog);
            NameLabel = Line("demolition-name");
            RefundLabel = Line("demolition-refund");
            FeeLabel = Line("demolition-fee");
            NetLabel = Line("demolition-net");
            WarningsLabel = Line("demolition-warnings");
            PeopleLabel = Line("demolition-people");
            BlockedLabel = Line("demolition-blocked");
            var buttons = new VisualElement { name = "demolition-buttons" };
            buttons.style.flexDirection = FlexDirection.Row;
            Dialog.Add(buttons);
            ConfirmButton = Touchable(DetailsRows.WideButton(buttons, ConfirmText, "demolition-ok", Confirm));
            CancelButton = Touchable(DetailsRows.WideButton(buttons, CancelText, "demolition-cancel", Cancel));
        }

        public StructureRef Structure { get; }

        public VisualElement Root { get; }

        /// <summary>Null for lifts and slopes (they cannot be moved).</summary>
        public Button MoveButton { get; }

        public Button DemolishButton { get; }

        public VisualElement Dialog { get; }

        public Label NameLabel { get; }

        public Label RefundLabel { get; }

        public Label FeeLabel { get; }

        public Label NetLabel { get; }

        public Label WarningsLabel { get; }

        public Label PeopleLabel { get; }

        /// <summary>"Not enough money: Tl 5,000 needed." while Confirm is disabled; empty otherwise.</summary>
        public Label BlockedLabel { get; }

        public Button ConfirmButton { get; }

        public Button CancelButton { get; }

        public bool IsOpen => Dialog.style.display == DisplayStyle.Flex;

        /// <summary>The figures the open confirmation shows; null while it is closed.</summary>
        public DemolitionQuote Quote { get; private set; }

        private static Button Touchable(Button button)
        {
            button.style.minWidth = MinTargetPx;
            button.style.minHeight = MinTargetPx;
            button.style.flexGrow = 1f;
            return button;
        }

        private Label Line(string name)
        {
            var label = new Label { name = name };
            label.style.whiteSpace = WhiteSpace.Normal;
            Dialog.Add(label);
            return label;
        }

        /// <summary>Opens the confirmation (structure-demolition "Demolish a bar"): nothing changes yet.</summary>
        public void Open()
        {
            var session = _session();
            if (session == null)
            {
                return;
            }

            Dialog.style.display = DisplayStyle.Flex;
            DemolishButton.SetEnabled(false);
            Refresh();
        }

        /// <summary>Reads the quote again while open (the balance may change while it is open).</summary>
        public void Refresh()
        {
            var session = _session();
            if (!IsOpen || session == null)
            {
                return;
            }

            Quote = session.QuoteDemolition(Structure);
            NameLabel.text = "Demolish " + Quote.Name + "?";
            RefundLabel.text = "Refund: " + HudFormat.Taler(Quote.RefundTaler);
            FeeLabel.text = "Demolition fee: " + HudFormat.Taler(Quote.FeeTaler);
            FeeLabel.style.display = Quote.FeeTaler > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            NetLabel.text = (Quote.NetTaler >= 0 ? "Net to receive: " : "Net to pay: ") + HudFormat.Taler(Math.Abs(Quote.NetTaler));
            WarningsLabel.text = string.Join("\n", Quote.Warnings);
            WarningsLabel.style.display = Quote.Warnings.Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            PeopleLabel.text = PeopleText(Quote);
            PeopleLabel.style.display = PeopleLabel.text.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            var blocked = Quote.BlockedText(session.BalanceTaler);
            BlockedLabel.text = blocked ?? string.Empty;
            BlockedLabel.style.display = blocked != null ? DisplayStyle.Flex : DisplayStyle.None;
            ConfirmButton.SetEnabled(blocked == null);
        }

        /// <summary>"12 guests move to another accommodation. 4 guests get Tl 720 back and leave. 2 mechanics will be dismissed."</summary>
        public static string PeopleText(DemolitionQuote quote)
        {
            var text = new StringBuilder();
            if (quote.GuestsRehoused > 0)
            {
                text.Append(quote.GuestsRehoused).Append(quote.GuestsRehoused == 1 ? " guest moves" : " guests move").Append(" to another accommodation. ");
            }

            if (quote.GuestsRefunded > 0)
            {
                text.Append(quote.GuestsRefunded).Append(quote.GuestsRefunded == 1 ? " guest gets " : " guests get ")
                    .Append(HudFormat.Taler(quote.GuestRefundTaler)).Append(" back and leave. ");
            }

            if (quote.StaffNoun != null && quote.StaffMoved > 0)
            {
                text.Append(quote.StaffMoved).Append(' ').Append(quote.StaffNoun).Append(" will move to another base. ");
            }

            if (quote.StaffNoun != null && quote.StaffDismissed > 0)
            {
                text.Append(quote.StaffDismissed).Append(' ').Append(quote.StaffNoun).Append(" will be dismissed. ");
            }

            return text.ToString().TrimEnd();
        }

        /// <summary>Demolishes at the shown figures and closes the panel (structure-demolition "Panel closes").</summary>
        public void Confirm()
        {
            var session = _session();
            if (!IsOpen || session == null)
            {
                return;
            }

            Refresh();
            if (Quote == null || !Quote.CanConfirm(session.BalanceTaler))
            {
                return;
            }

            var outcome = session.Demolish(Structure);
            Close();
            if (outcome == DemolitionOutcome.Removed || outcome == DemolitionOutcome.Emptying)
            {
                StructureActions.RaiseDemolished(Structure);
            }
        }

        /// <summary>Closes the confirmation; nothing changes (structure-demolition "Cancelled").</summary>
        public void Cancel() => Close();

        private void Close()
        {
            Dialog.style.display = DisplayStyle.None;
            DemolishButton.SetEnabled(true);
            Quote = null;
        }
    }
}
