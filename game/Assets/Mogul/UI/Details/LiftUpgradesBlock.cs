using System;
using System.Collections.Generic;
using Mogul.Simulation.Lifts;
using Mogul.Simulation.Session;
using UnityEngine.UIElements;

namespace Mogul.UI.Details
{
    /// <summary>
    /// The Upgrades section of the lift panel (lift-upgrades "Upgrades section in the lift panel", "Buying an upgrade"):
    /// one row per upgrade that fits the lift with its name, effect, price and work days and exactly one state (Fitted,
    /// Locked with Open Research, Needs, Not enough money or Buy), a note when the lift can't take upgrades now, and the
    /// Buy confirmation with Confirm and Cancel. Every control is at least 44×44 px; it refreshes with the panel, so a
    /// research invented while it is open turns Locked into Buy.
    /// </summary>
    public sealed class LiftUpgradesBlock
    {
        public const string SectionText = "Upgrades";
        public const string FittedText = "Fitted";
        public const string BuyText = "Buy";
        public const string NotEnoughMoneyText = "Not enough money";
        public const string OpenResearchText = "Open Research";
        public const float HitTarget = 44f;

        private readonly Func<GameSession> _session;
        private readonly List<Row> _rows = new List<Row>();

        private LiftUpgradesBlock(VisualElement parent, Func<GameSession> session, int liftId, IReadOnlyList<LiftUpgrade> upgrades)
        {
            _session = session;
            LiftId = liftId;
            Root = new VisualElement { name = "lift-upgrades" };
            parent.Add(Root);
            DetailsRows.Section(Root, SectionText);
            Note = new Label { name = "lift-upgrades-note", pickingMode = PickingMode.Ignore };
            Note.AddToClassList("body");
            Note.style.whiteSpace = WhiteSpace.Normal;
            Root.Add(Note);
            foreach (var upgrade in upgrades)
            {
                _rows.Add(new Row(this, upgrade));
            }

            ConfirmRoot = new VisualElement { name = "lift-upgrade-confirm" };
            ConfirmRoot.AddToClassList("details-confirm");
            ConfirmRoot.style.display = DisplayStyle.None;
            ConfirmMessage = new Label { name = "lift-upgrade-confirm-message" };
            ConfirmMessage.AddToClassList("body");
            ConfirmMessage.AddToClassList("details-confirm__message");
            ConfirmRoot.Add(ConfirmMessage);
            var buttons = new VisualElement();
            buttons.AddToClassList("details-confirm__buttons");
            CancelButton = Control("Cancel", "lift-upgrade-cancel", CancelPurchase);
            ConfirmButton = Control("Confirm", "lift-upgrade-ok", ConfirmPurchase);
            buttons.Add(CancelButton);
            buttons.Add(ConfirmButton);
            ConfirmRoot.Add(buttons);
            Root.Add(ConfirmRoot);
        }

        /// <summary>The block for lift <paramref name="liftId"/>; null when no upgrade fits it.</summary>
        public static LiftUpgradesBlock For(VisualElement parent, Func<GameSession> session, int liftId)
        {
            var typeId = session()?.Lifts.TypeIdOf(liftId);
            var upgrades = typeId == null ? new List<LiftUpgrade>() : LiftUpgradeCatalogue.ForType(typeId);
            return upgrades.Count == 0 ? null : new LiftUpgradesBlock(parent, session, liftId, upgrades);
        }

        public int LiftId { get; }

        public VisualElement Root { get; }

        /// <summary>"Repair the lift first" or "Works in progress" while no upgrade can be bought; empty otherwise.</summary>
        public Label Note { get; }

        public VisualElement ConfirmRoot { get; }

        public Label ConfirmMessage { get; }

        public Button ConfirmButton { get; }

        public Button CancelButton { get; }

        /// <summary>The upgrade the confirmation asks about; null when it is closed.</summary>
        public string Asking { get; private set; }

        public bool IsAsking => Asking != null;

        public IReadOnlyList<Row> Rows => _rows;

        public Row RowOf(string upgradeId) => _rows.Find(r => r.Upgrade.Id == upgradeId);

        public void Refresh()
        {
            var session = _session();
            if (session == null)
            {
                return;
            }

            Note.text = session.UpgradesBlockedReason(LiftId) ?? string.Empty;
            Note.style.display = Note.text.Length == 0 ? DisplayStyle.None : DisplayStyle.Flex;
            foreach (var row in _rows)
            {
                row.Refresh(session);
            }

            if (IsAsking && session.UpgradeOfferOf(LiftId, Asking) != LiftUpgradeOffer.Buy)
            {
                CloseConfirm(); // the offer went away (money spent, lift broke down)
            }
        }

        /// <summary>Buy on a row: asks for confirmation with the name, price and the closure for the work time.</summary>
        public void Buy(string upgradeId)
        {
            var session = _session();
            if (session == null || session.UpgradeOfferOf(LiftId, upgradeId) != LiftUpgradeOffer.Buy)
            {
                return;
            }

            var upgrade = LiftUpgradeCatalogue.Get(upgradeId);
            Asking = upgradeId;
            ConfirmMessage.text = ConfirmText(upgrade, session.UpgradePrice(LiftId, upgradeId));
            ConfirmRoot.style.display = DisplayStyle.Flex;
            ConfirmRoot.AddToClassList(ConfirmDialog.OpenClass);
        }

        /// <summary>"Fit Heavy-duty sheaves for Tl 12,000? The lift closes for 1 day of works."</summary>
        public static string ConfirmText(LiftUpgrade upgrade, long price) =>
            "Fit " + upgrade.Name + " for " + Mogul.UI.Hud.HudFormat.Taler(price) + "? The lift closes for " + DaysText(upgrade.WorkDays) + " of works.";

        public static string DaysText(int days) => days == 1 ? "1 day" : days + " days";

        /// <summary>Confirm: charges the price and starts the works (nothing when the offer is gone).</summary>
        public void ConfirmPurchase()
        {
            var session = _session();
            var id = Asking;
            CloseConfirm();
            if (session != null && id != null)
            {
                session.BuyUpgrade(LiftId, id, out _);
                Refresh();
            }
        }

        /// <summary>Cancel: changes nothing.</summary>
        public void CancelPurchase() => CloseConfirm();

        private void CloseConfirm()
        {
            Asking = null;
            ConfirmRoot.style.display = DisplayStyle.None;
            ConfirmRoot.RemoveFromClassList(ConfirmDialog.OpenClass);
        }

        private static Button Control(string text, string name, Action clicked)
        {
            var button = new Button(clicked) { text = text, name = name };
            button.AddToClassList("mogul-button");
            button.AddToClassList("details-panel__button");
            button.style.minWidth = HitTarget;
            button.style.minHeight = HitTarget;
            return button;
        }

        /// <summary>One upgrade row: name, effect, price and work days, and its state.</summary>
        public sealed class Row
        {
            private readonly LiftUpgradesBlock _block;

            internal Row(LiftUpgradesBlock block, LiftUpgrade upgrade)
            {
                _block = block;
                Upgrade = upgrade;
                Root = new VisualElement { name = "lift-upgrade-" + upgrade.Id };
                Root.style.marginBottom = 6;
                Name = Text(upgrade.Name, "name");
                Name.style.unityFontStyleAndWeight = UnityEngine.FontStyle.Bold;
                Effect = Text(upgrade.Effect, "effect");
                Figures = Text(string.Empty, "figures");
                var line = new VisualElement { pickingMode = PickingMode.Ignore };
                line.style.flexDirection = FlexDirection.Row;
                line.style.alignItems = Align.Center;
                line.style.flexWrap = Wrap.Wrap;
                State = new Label { name = "state", pickingMode = PickingMode.Ignore };
                State.AddToClassList("body");
                State.style.whiteSpace = WhiteSpace.Normal;
                State.style.flexShrink = 1;
                BuyButton = Control(BuyText, "buy", () => _block.Buy(Upgrade.Id));
                OpenResearchButton = Control(OpenResearchText, "open-research", () => Mogul.UI.Hud.ResearchLinks.OpenResearch?.Invoke());
                line.Add(State);
                line.Add(BuyButton);
                line.Add(OpenResearchButton);
                Root.Add(line);
                block.Root.Add(Root);
            }

            public LiftUpgrade Upgrade { get; }

            public VisualElement Root { get; }

            public Label Name { get; }

            public Label Effect { get; }

            /// <summary>"Tl 12,000 · 1 day".</summary>
            public Label Figures { get; }

            /// <summary>Fitted, "Requires research: …", "Needs …" or Not enough money; empty when Buy shows.</summary>
            public Label State { get; }

            public Button BuyButton { get; }

            public Button OpenResearchButton { get; }

            public LiftUpgradeOffer Offer { get; private set; }

            public bool ShowsBuy => BuyButton.style.display != DisplayStyle.None;

            public bool ShowsOpenResearch => OpenResearchButton.style.display != DisplayStyle.None;

            internal void Refresh(GameSession session)
            {
                Offer = session.UpgradeOfferOf(_block.LiftId, Upgrade.Id);
                Figures.text = Mogul.UI.Hud.HudFormat.Taler(session.UpgradePrice(_block.LiftId, Upgrade.Id)) + " · " + DaysText(Upgrade.WorkDays);
                State.text = Offer switch
                {
                    LiftUpgradeOffer.Fitted => FittedText,
                    LiftUpgradeOffer.Locked => Mogul.UI.Build.TowLift.TowLiftTypePicker.RequiresText(
                        session.Research.LockingProject(Upgrade.Id)?.Name ?? Upgrade.Name),
                    LiftUpgradeOffer.Needs => "Needs " + LiftUpgradeCatalogue.Get(Upgrade.NeedsId).Name,
                    LiftUpgradeOffer.NotEnoughMoney => NotEnoughMoneyText,
                    _ => string.Empty,
                };
                Show(BuyButton, Offer == LiftUpgradeOffer.Buy);
                Show(OpenResearchButton, Offer == LiftUpgradeOffer.Locked);
            }

            private static void Show(VisualElement e, bool shown) => e.style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;

            private Label Text(string text, string name)
            {
                var label = new Label(text) { name = name, pickingMode = PickingMode.Ignore };
                label.AddToClassList("body");
                label.style.whiteSpace = WhiteSpace.Normal;
                Root.Add(label);
                return label;
            }
        }
    }
}
