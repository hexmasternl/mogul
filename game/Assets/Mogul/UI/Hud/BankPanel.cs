using System;
using System.Collections.Generic;
using System.Globalization;
using Mogul.Simulation.Economy.Banking;
using Mogul.Simulation.Session;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.UI.Hud
{
    /// <summary>
    /// The Bank panel (bank-panel spec, game-play-bank-loans design §9), opened from the Finance panel's Bank button and
    /// the Open Bank action of a debt notification: the credit summary, the debt status as icon and text, the loan list
    /// with Repay per row and the New loan form with a live preview. Confirmations are an inline Confirm / Cancel row, so
    /// only one top popup is open. Anchored to the left screen edge, scrolling, closed by Close, a tap outside or Escape;
    /// while open it follows the ledger, the bank and the day change at most once per real second.
    /// </summary>
    public sealed class BankPanel
    {
        public const string InstanceName = "bank-instance";
        public const string HiddenClass = "hud--hidden";
        public const string TermSelectedClass = "bank__term--selected";
        public const string GoneClass = "bank--hidden";
        public const string NoLoansText = "No loans";
        public const string HealthyText = "Healthy";

        /// <summary>The status title in a Sandbox game; the detail is <see cref="Mogul.Simulation.Economy.Banking.Bank.SandboxReason"/>.</summary>
        public const string SandboxTitle = "Sandbox";
        public const string OverdrawnText = "Overdrawn";
        public const string BankruptcyText = "Bankruptcy warning";
        public const string AdministrationText = "In administration";
        public const string HealthyIconClass = "hud-icon--info";
        public const string WarningIconClass = "hud-icon--warning";
        public const string CriticalIconClass = "hud-icon--urgent";

        /// <summary>The least real time between two refreshes while open (ms).</summary>
        public const int RefreshIntervalMs = 1000;

        public const float Gap = 8f;

        public const float MaxWidth = 520f;

        private static readonly CultureInfo English = CultureInfo.GetCultureInfo("en-GB");

        private readonly Func<GameSession> _session;
        private readonly VisualElement _hud;
        private readonly Dictionary<int, Button> _terms = new Dictionary<int, Button>();
        private readonly List<LoanRow> _rows = new List<LoanRow>();
        private GameSession _open;
        private bool _dirty;
        private bool _scheduled;
        private double _lastRefresh = double.MinValue;
        private int? _repayConfirm;

        /// <param name="root">The HUD document root.</param>
        /// <param name="session">The running game.</param>
        public BankPanel(VisualElement root, Func<GameSession> session)
        {
            _hud = root;
            _session = session;
            Container = root.Q(InstanceName);
            Frame = Container.Q("bank-frame");
            Panel = Container.Q("bank-panel");
            CloseButton = Container.Q<Button>("bank-close");
            Body = Container.Q<ScrollView>("bank-body");
            CollateralLabel = Container.Q<Label>("bank-collateral");
            OwedLabel = Container.Q<Label>("bank-owed");
            CreditLabel = Container.Q<Label>("bank-credit");
            NextPaymentLabel = Container.Q<Label>("bank-next-payment");
            StatusIcon = Container.Q("bank-status-icon");
            StatusTitle = Container.Q<Label>("bank-status-title");
            StatusDetail = Container.Q<Label>("bank-status-detail");
            StatusBlocked = Container.Q<Label>("bank-status-blocked");
            LoanList = Container.Q("bank-loans");
            MinusButton = Container.Q<Button>("bank-amount-minus");
            PlusButton = Container.Q<Button>("bank-amount-plus");
            AmountLabel = Container.Q<Label>("bank-amount");
            RateLabel = Container.Q<Label>("bank-rate");
            PaymentLabel = Container.Q<Label>("bank-payment");
            InterestLabel = Container.Q<Label>("bank-interest");
            ReasonLabel = Container.Q<Label>("bank-reason");
            TakeButton = Container.Q<Button>("bank-take");
            TakeConfirm = Container.Q("bank-take-confirm");
            TakeConfirmText = Container.Q<Label>("bank-take-confirm-text");
            TakeConfirmButton = Container.Q<Button>("bank-take-ok");
            TakeCancelButton = Container.Q<Button>("bank-take-cancel");

            var terms = Container.Q("bank-terms");
            foreach (var term in BankTuning.Default.TermRatesBp.Keys)
            {
                var t = term;
                var button = new Button(() => SelectTerm(t)) { name = "bank-term-" + t };
                button.AddToClassList("mogul-button");
                button.AddToClassList("bank__term");
                terms.Add(button);
                _terms[t] = button;
            }

            CloseButton.clicked += Close;
            MinusButton.clicked += () => StepAmount(-1);
            PlusButton.clicked += () => StepAmount(1);
            TakeButton.clicked += RequestTake;
            TakeConfirmButton.clicked += ConfirmTake;
            TakeCancelButton.clicked += CancelTake;
            Panel.RegisterCallback<NavigationCancelEvent>(OnCancel);
            Panel.RegisterCallback<KeyDownEvent>(OnKey, TrickleDown.TrickleDown);
            Container.RegisterCallback<PointerDownEvent>(OnPointerDown); // a tap outside the frame closes
            Container.RegisterCallback<GeometryChangedEvent>(_ => Layout());
            Container.style.display = DisplayStyle.None;
            TakeConfirm.AddToClassList(GoneClass);
        }

        public VisualElement Container { get; }

        public VisualElement Frame { get; }

        public VisualElement Panel { get; }

        public Button CloseButton { get; }

        public ScrollView Body { get; }

        public Label CollateralLabel { get; }

        public Label OwedLabel { get; }

        public Label CreditLabel { get; }

        public Label NextPaymentLabel { get; }

        public VisualElement StatusIcon { get; }

        public Label StatusTitle { get; }

        public Label StatusDetail { get; }

        public Label StatusBlocked { get; }

        public VisualElement LoanList { get; }

        public Button MinusButton { get; }

        public Button PlusButton { get; }

        public Label AmountLabel { get; }

        public Label RateLabel { get; }

        public Label PaymentLabel { get; }

        public Label InterestLabel { get; }

        /// <summary>Why Take loan is disabled; empty when a loan can be taken.</summary>
        public Label ReasonLabel { get; }

        public Button TakeButton { get; }

        public VisualElement TakeConfirm { get; }

        public Label TakeConfirmText { get; }

        public Button TakeConfirmButton { get; }

        public Button TakeCancelButton { get; }

        public bool IsOpen { get; private set; }

        /// <summary>The amount of the New loan form.</summary>
        public long Amount { get; private set; } = BankTuning.Default.AmountStepTaler;

        /// <summary>The term of the New loan form in seasons.</summary>
        public int Term { get; private set; } = 1;

        /// <summary>Whether the Take loan confirmation is showing.</summary>
        public bool ConfirmingTake => !TakeConfirm.ClassListContains(GoneClass);

        /// <summary>The loan whose repayment waits for Confirm, or null.</summary>
        public int? ConfirmingRepay => _repayConfirm;

        /// <summary>Times the content was refreshed (for tests: live updates).</summary>
        public int Refreshes { get; private set; }

        /// <summary>The loan rows in the order shown.</summary>
        public IReadOnlyList<LoanRow> Rows => _rows;

        /// <summary>The term button of <paramref name="seasons"/>, or null.</summary>
        public Button TermButton(int seasons) => _terms.TryGetValue(seasons, out var b) ? b : null;

        /// <summary>The row of loan <paramref name="loanId"/>, or null.</summary>
        public LoanRow Row(int loanId) => _rows.Find(r => r.LoanId == loanId);

        public event Action Opened;

        public event Action Closed;

        public void Open()
        {
            var session = _session();
            if (IsOpen || session == null)
            {
                return;
            }

            IsOpen = true;
            _open = session;
            _open.Ledger.BalanceChanged += OnBalanceChanged;
            _open.Bank.Changed += MarkDirty;
            _open.Finance.DayChanged += MarkDirty;
            _repayConfirm = null;
            TakeConfirm.AddToClassList(GoneClass);
            Refresh();
            Container.RemoveFromClassList(HiddenClass);
            Container.style.display = DisplayStyle.Flex;
            Body.scrollOffset = Vector2.zero;
            Layout();
            Panel.Focus();
            Opened?.Invoke();
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            IsOpen = false;
            if (_open != null)
            {
                _open.Ledger.BalanceChanged -= OnBalanceChanged;
                _open.Bank.Changed -= MarkDirty;
                _open.Finance.DayChanged -= MarkDirty;
                _open = null;
            }

            _dirty = false;
            Container.style.display = DisplayStyle.None;
            Closed?.Invoke();
        }

        private Bank CurrentBank => (_open ?? _session())?.Bank;

        /// <summary>The highest amount the form allows: the available credit in whole steps (at least one step).</summary>
        private long MaxAmount(Bank bank)
        {
            var step = bank.Tuning.AmountStepTaler;
            return Math.Max(step, bank.CreditLimitTaler / step * step);
        }

        /// <summary>Sets the form's amount, kept to whole steps within one step and the available credit.</summary>
        public void SetAmount(long taler)
        {
            var bank = CurrentBank;
            if (bank == null)
            {
                return;
            }

            var step = bank.Tuning.AmountStepTaler;
            Amount = Math.Min(MaxAmount(bank), Math.Max(step, taler / step * step));
            CancelTake();
            RefreshForm(bank);
        }

        /// <summary>The − (-1) and + (+1) buttons: one step down or up.</summary>
        public void StepAmount(int direction)
        {
            var bank = CurrentBank;
            if (bank != null)
            {
                SetAmount(Amount + direction * bank.Tuning.AmountStepTaler);
            }
        }

        public void SelectTerm(int seasons)
        {
            if (!_terms.ContainsKey(seasons))
            {
                return;
            }

            Term = seasons;
            CancelTake();
            var bank = CurrentBank;
            if (bank != null)
            {
                RefreshForm(bank);
            }
        }

        /// <summary>Take loan: shows the confirmation with the loan's figures; nothing is taken yet.</summary>
        public void RequestTake()
        {
            var bank = CurrentBank;
            if (bank == null || !bank.CanTakeLoan(Amount, Term).IsOk)
            {
                return;
            }

            bank.Tuning.TryGetRate(Term, out var rate);
            var payments = Term * Annuity.PaymentsPerSeason;
            TakeConfirmText.text = $"Take {HudFormat.Taler(Amount)} over {SeasonsText(Term)} at {Bank.Percent(rate)} a year: "
                + $"{HudFormat.Taler(Annuity.Payment(Amount, rate, payments))} a month, {HudFormat.Taler(Annuity.TotalInterest(Amount, rate, payments))} interest in total.";
            TakeConfirm.RemoveFromClassList(GoneClass);
            TakeButton.SetEnabled(false);
        }

        /// <summary>Confirm: the loan is taken and listed; the form keeps its term.</summary>
        public void ConfirmTake()
        {
            var bank = CurrentBank;
            if (bank == null || !ConfirmingTake)
            {
                return;
            }

            TakeConfirm.AddToClassList(GoneClass);
            bank.TakeLoan(Amount, Term);
            Refresh();
        }

        /// <summary>Cancel: no loan is taken and the form keeps its values.</summary>
        public void CancelTake()
        {
            if (!ConfirmingTake)
            {
                return;
            }

            TakeConfirm.AddToClassList(GoneClass);
            var bank = CurrentBank;
            if (bank != null)
            {
                RefreshForm(bank);
            }
        }

        /// <summary>Repay on a row: shows that row's Confirm / Cancel with the amount needed.</summary>
        public void RequestRepay(int loanId)
        {
            var bank = CurrentBank;
            if (bank == null || !bank.CanRepay(loanId).IsOk)
            {
                return;
            }

            _repayConfirm = loanId;
            RefreshLoans(bank);
        }

        public void ConfirmRepay()
        {
            var bank = CurrentBank;
            if (bank == null || _repayConfirm == null)
            {
                return;
            }

            var id = _repayConfirm.Value;
            _repayConfirm = null;
            bank.Repay(id);
            Refresh();
        }

        public void CancelRepay()
        {
            _repayConfirm = null;
            var bank = CurrentBank;
            if (bank != null)
            {
                RefreshLoans(bank);
            }
        }

        /// <summary>Shows the latest figures: summary, status, loans and the form.</summary>
        public void Refresh()
        {
            var session = _open ?? _session();
            if (session == null)
            {
                return;
            }

            Refreshes++;
            _dirty = false;
            _lastRefresh = Time.realtimeSinceStartupAsDouble;
            var bank = session.Bank;
            CollateralLabel.text = "Collateral value " + HudFormat.Taler(bank.Collateral.TotalTaler);
            OwedLabel.text = "Owed " + HudFormat.Taler(bank.OwedTaler);
            CreditLabel.text = "Available credit " + HudFormat.Taler(bank.CreditLimitTaler);
            NextPaymentLabel.text = bank.Loans.Count == 0
                ? "Next payment: none"
                : "Next payment " + bank.NextPaymentDate.ToString("d MMM", English) + " · " + HudFormat.Taler(bank.NextPaymentTotalTaler);
            RefreshStatus(session);
            RefreshLoans(bank);
            if (Amount > MaxAmount(bank))
            {
                Amount = MaxAmount(bank);
            }

            RefreshForm(bank);
        }

        private void RefreshStatus(GameSession session)
        {
            var bank = session.Bank;
            string icon, title, detail;
            var blocked = session.BalanceTaler < 0;
            if (session.IsSandbox)
            {
                // Sandbox: no debt rules and no loans (sandbox-mode "No debt in Sandbox").
                ShowStatus(HealthyIconClass, SandboxTitle, Mogul.Simulation.Economy.Banking.Bank.SandboxReason, false);
                return;
            }

            switch (bank.Status)
            {
                case DebtStatus.BankruptcyWarning:
                    icon = CriticalIconClass;
                    title = BankruptcyText;
                    detail = $"{bank.WarningDaysLeft} days left to get above zero";
                    blocked = true;
                    break;
                case DebtStatus.Administration:
                    icon = CriticalIconClass;
                    title = AdministrationText;
                    detail = "No new loans until the administration loan is repaid.";
                    break;
                default:
                    if (session.BalanceTaler < 0 || bank.NegativeDays > 0)
                    {
                        icon = WarningIconClass;
                        title = OverdrawnText;
                        detail = $"Days below zero: {bank.NegativeDays} of {bank.Tuning.ForcedLoanDay}";
                        blocked = true;
                    }
                    else
                    {
                        icon = HealthyIconClass;
                        title = HealthyText;
                        detail = "The balance is above zero.";
                    }

                    break;
            }

            ShowStatus(icon, title, detail, blocked);
        }

        private void ShowStatus(string icon, string title, string detail, bool blocked)
        {
            foreach (var c in new[] { HealthyIconClass, WarningIconClass, CriticalIconClass })
            {
                StatusIcon.EnableInClassList(c, c == icon);
            }

            StatusTitle.text = title;
            StatusDetail.text = detail;
            StatusBlocked.EnableInClassList(GoneClass, !blocked);
        }

        private void RefreshLoans(Bank bank)
        {
            LoanList.Clear();
            _rows.Clear();
            if (bank.Loans.Count == 0)
            {
                var none = new Label(NoLoansText) { name = "bank-no-loans", pickingMode = PickingMode.Ignore };
                none.AddToClassList("body");
                LoanList.Add(none);
                return;
            }

            foreach (var loan in bank.Loans)
            {
                var row = new LoanRow(this, bank, loan, _repayConfirm == loan.Id);
                _rows.Add(row);
                LoanList.Add(row.Root);
            }
        }

        private void RefreshForm(Bank bank)
        {
            var step = bank.Tuning.AmountStepTaler;
            AmountLabel.text = HudFormat.Taler(Amount);
            MinusButton.SetEnabled(Amount - step >= step);
            PlusButton.SetEnabled(Amount + step <= bank.CreditLimitTaler);
            foreach (var pair in _terms)
            {
                var selected = pair.Key == Term;
                pair.Value.text = (selected ? "✓ " : string.Empty) + SeasonsText(pair.Key); // marked by more than colour
                pair.Value.EnableInClassList(TermSelectedClass, selected);
            }

            bank.Tuning.TryGetRate(Term, out var rate);
            var payments = Term * Annuity.PaymentsPerSeason;
            RateLabel.text = "Rate " + Bank.Percent(rate) + " a year";
            PaymentLabel.text = "Monthly payment " + HudFormat.Taler(Annuity.Payment(Amount, rate, payments));
            InterestLabel.text = "Total interest " + HudFormat.Taler(Annuity.TotalInterest(Amount, rate, payments));
            var check = bank.CanTakeLoan(Amount, Term);
            ReasonLabel.text = check.Reason;
            ReasonLabel.EnableInClassList(GoneClass, check.IsOk);
            TakeButton.SetEnabled(check.IsOk && !ConfirmingTake);
        }

        public static string SeasonsText(int seasons) => seasons == 1 ? "1 season" : seasons + " seasons";

        public static string KindText(LoanKind kind) =>
            kind == LoanKind.Rescue ? "Rescue loan" : kind == LoanKind.Administration ? "Administration" : "Loan";

        /// <summary>
        /// Keeps the panel left-anchored below the top HUD row, above the bottom bar, the Main menu button and the debug
        /// toggles, and left of the camera controls, at any window shape and UI scale.
        /// </summary>
        public void Layout()
        {
            var area = Container.worldBound;
            if (float.IsNaN(area.width) || area.width <= 0f)
            {
                return;
            }

            var top = area.yMin + 24f;
            var bottom = area.yMax - 24f;
            var right = area.xMax - 24f;
            top = Mathf.Max(top, Bottom("hud-top-area"), Bottom("notification-line"));
            bottom = Mathf.Min(bottom, Top("build"));
            var strip = _hud.Q("camera-controls-strip");
            if (strip != null && strip.resolvedStyle.display != DisplayStyle.None && strip.worldBound.width > 0f)
            {
                right = Mathf.Min(right, strip.worldBound.xMin - Gap);
            }

            var debug = _hud.Q("debug-stack");
            if (debug != null && debug.worldBound.width > 0f && debug.worldBound.yMin < bottom)
            {
                right = Mathf.Min(right, debug.worldBound.xMin - Gap);
            }

            Frame.style.top = top - area.yMin;
            Frame.style.bottom = area.yMax - bottom;
            Frame.style.left = 24f;
            Frame.style.width = Mathf.Max(0f, Mathf.Min(MaxWidth, right - area.xMin - 24f));
        }

        /// <summary>Runs a refresh that was waiting for the next second (tests call it instead of waiting).</summary>
        public void FlushPending()
        {
            _scheduled = false;
            if (IsOpen && _dirty)
            {
                Refresh();
            }
        }

        private void OnBalanceChanged(long balance) => MarkDirty();

        /// <summary>Notes that the figures changed; they are shown at most once per real second.</summary>
        private void MarkDirty()
        {
            _dirty = true;
            if (_scheduled || !IsOpen)
            {
                return;
            }

            _scheduled = true;
            var wait = RefreshIntervalMs - (long)((Time.realtimeSinceStartupAsDouble - _lastRefresh) * 1000d);
            Container.schedule.Execute(FlushPending).StartingIn(Math.Max(0L, wait));
        }

        private void OnPointerDown(PointerDownEvent evt)
        {
            if (IsOpen && evt.target == Container)
            {
                evt.StopPropagation();
                Close();
            }
        }

        private void OnCancel(NavigationCancelEvent evt)
        {
            evt.StopPropagation();
            Close();
        }

        private void OnKey(KeyDownEvent evt)
        {
            if (evt.keyCode == KeyCode.Escape)
            {
                evt.StopPropagation();
                Close();
            }
        }

        private float Bottom(string name)
        {
            var e = _hud.Q(name);
            return e != null && e.worldBound.height > 0f && !float.IsNaN(e.worldBound.yMax) ? e.worldBound.yMax + Gap : float.MinValue;
        }

        private float Top(string name)
        {
            var e = _hud.Q(name);
            return e != null && e.worldBound.height > 0f && !float.IsNaN(e.worldBound.yMin) ? e.worldBound.yMin - Gap : float.MaxValue;
        }

        /// <summary>One loan in the list: kind, amount, rate, monthly payment, remaining principal, payments left and Repay.</summary>
        public sealed class LoanRow
        {
            internal LoanRow(BankPanel panel, Bank bank, Loan loan, bool confirming)
            {
                LoanId = loan.Id;
                Root = new VisualElement { name = "bank-loan-" + loan.Id };
                Root.AddToClassList("bank__loan");
                Title = new Label(KindText(loan.Kind) + " · " + HudFormat.Taler(loan.AmountTaler) + " at " + Bank.Percent(loan.RateBp)) { pickingMode = PickingMode.Ignore };
                Title.AddToClassList("body");
                Title.AddToClassList("bank__status-title");
                Figures = new Label(HudFormat.Taler(loan.MonthlyPaymentTaler) + " a month · " + HudFormat.Taler(loan.RemainingTaler) + " remaining · "
                    + loan.PaymentsLeft + " of " + loan.PaymentsTotal + " payments left") { pickingMode = PickingMode.Ignore };
                Figures.AddToClassList("caption");
                Figures.AddToClassList("bank__line");
                var cost = bank.RepaymentCostTaler(loan);
                var can = bank.CanRepay(loan.Id);
                RepayButton = new Button(() => panel.RequestRepay(loan.Id)) { name = "bank-repay-" + loan.Id, text = "Repay " + HudFormat.Taler(cost) };
                RepayButton.AddToClassList("mogul-button");
                RepayButton.AddToClassList("bank__action");
                RepayButton.SetEnabled(can.IsOk && !confirming);
                Needed = new Label(can.IsOk ? string.Empty : HudFormat.Taler(cost) + " is needed.") { pickingMode = PickingMode.Ignore };
                Needed.AddToClassList("caption");
                Needed.AddToClassList("bank__reason");
                Needed.EnableInClassList(GoneClass, can.IsOk);
                Root.Add(Title);
                Root.Add(Figures);
                Root.Add(RepayButton);
                Root.Add(Needed);
                if (confirming)
                {
                    Confirm = new VisualElement { name = "bank-repay-confirm-" + loan.Id };
                    Confirm.AddToClassList("bank__confirm");
                    var text = new Label("Repay " + HudFormat.Taler(cost) + " now? No more interest is charged on this loan.") { pickingMode = PickingMode.Ignore };
                    text.AddToClassList("body");
                    text.AddToClassList("bank__line");
                    var buttons = new VisualElement();
                    buttons.AddToClassList("bank__confirm-row");
                    CancelButton = new Button(panel.CancelRepay) { name = "bank-repay-cancel", text = "Cancel" };
                    CancelButton.AddToClassList("mogul-button");
                    CancelButton.AddToClassList("bank__action");
                    ConfirmButton = new Button(panel.ConfirmRepay) { name = "bank-repay-ok", text = "Confirm" };
                    ConfirmButton.AddToClassList("mogul-button");
                    ConfirmButton.AddToClassList("bank__action");
                    buttons.Add(CancelButton);
                    buttons.Add(ConfirmButton);
                    Confirm.Add(text);
                    Confirm.Add(buttons);
                    Root.Add(Confirm);
                }
            }

            public int LoanId { get; }

            public VisualElement Root { get; }

            public Label Title { get; }

            public Label Figures { get; }

            public Button RepayButton { get; }

            /// <summary>"Tl … is needed." when the balance is too low; empty otherwise.</summary>
            public Label Needed { get; }

            public VisualElement Confirm { get; }

            public Button ConfirmButton { get; }

            public Button CancelButton { get; }
        }
    }
}
