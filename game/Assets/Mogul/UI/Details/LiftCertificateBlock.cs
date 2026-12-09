using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Mogul.Simulation.Maintenance;
using Mogul.Simulation.Session;
using Mogul.Simulation.Time;
using Mogul.UI.Hud;
using UnityEngine.UIElements;

namespace Mogul.UI.Details
{
    /// <summary>
    /// The Certificate section of the lift panel (lift-inspections "Certificate section in the lift panel", design §8):
    /// the state, the next inspection, the findings and required work of a failed inspection, and a History button
    /// (at least 44×44 px) that opens an inline list of the 5 newest inspections. Nothing needs hover; it refreshes with
    /// the panel, so a passed re-inspection turns "Withdrawn" into "Valid until ..." without reopening it.
    /// </summary>
    public sealed class LiftCertificateBlock
    {
        public const string SectionText = "Certificate";
        public const string HistoryText = "History";
        public const float HitTarget = 44f;

        private readonly Func<GameSession> _session;
        private readonly List<Label> _historyRows = new List<Label>();

        public LiftCertificateBlock(VisualElement parent, Func<GameSession> session, int liftId)
        {
            _session = session;
            LiftId = liftId;
            Root = new VisualElement { name = "lift-certificate" };
            parent.Add(Root);
            DetailsRows.Section(Root, SectionText);
            StateLabel = DetailsRows.Row(Root, "State", "lift-certificate-state");
            NextLabel = DetailsRows.Row(Root, "Next inspection", "lift-certificate-next");
            FindingsLabel = Text("lift-certificate-findings");
            WorkLabel = Text("lift-certificate-work");
            HistoryButton = new Button(ToggleHistory) { text = HistoryText, name = "lift-certificate-history" };
            HistoryButton.AddToClassList("mogul-button");
            HistoryButton.AddToClassList("details-panel__button");
            HistoryButton.style.minWidth = HitTarget;
            HistoryButton.style.minHeight = HitTarget;
            Root.Add(HistoryButton);
            HistoryList = new VisualElement { name = "lift-certificate-history-list", pickingMode = PickingMode.Ignore };
            HistoryList.style.display = DisplayStyle.None;
            Root.Add(HistoryList);
        }

        public int LiftId { get; }

        public VisualElement Root { get; }

        /// <summary>"Valid until 31 Oct 2027", "Withdrawn" or "Expired".</summary>
        public Label StateLabel { get; }

        /// <summary>The booked inspection with its kind, date and time, or the yearly date.</summary>
        public Label NextLabel { get; }

        /// <summary>The findings of the last failed inspection, one per line; hidden while Valid.</summary>
        public Label FindingsLabel { get; }

        /// <summary>"Full service: in progress"; hidden while Valid.</summary>
        public Label WorkLabel { get; }

        /// <summary>The History button, at least 44×44 px.</summary>
        public Button HistoryButton { get; }

        public VisualElement HistoryList { get; }

        public bool IsHistoryOpen => HistoryList.style.display != DisplayStyle.None;

        /// <summary>The history rows shown, newest first (empty while the history is closed).</summary>
        public IReadOnlyList<string> HistoryRows
        {
            get
            {
                var rows = new List<string>();
                if (IsHistoryOpen)
                {
                    foreach (var row in _historyRows)
                    {
                        rows.Add(row.text);
                    }
                }

                return rows;
            }
        }

        /// <summary>Opens or closes the history (the History button's action, by click or tap).</summary>
        public void ToggleHistory()
        {
            HistoryList.style.display = IsHistoryOpen ? DisplayStyle.None : DisplayStyle.Flex;
            Refresh();
        }

        public void Refresh()
        {
            var session = _session();
            var cert = session?.Inspections.CertificateOf(LiftId);
            if (cert == null)
            {
                return;
            }

            StateLabel.text = StateText(cert);
            NextLabel.text = NextText(cert);
            var failed = cert.State != CertificateState.Valid;
            var findings = new StringBuilder();
            foreach (var f in cert.Findings)
            {
                findings.Append(findings.Length > 0 ? "\n" : string.Empty).Append("• ").Append(f);
            }

            FindingsLabel.text = findings.ToString();
            FindingsLabel.style.display = failed && cert.Findings.Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            var claimed = session.Maintenance.ConditionOf(LiftId)?.ClaimedBy ?? 0;
            WorkLabel.text = WorkText(cert, claimed != 0);
            WorkLabel.style.display = failed && cert.Work != RequiredWork.None ? DisplayStyle.Flex : DisplayStyle.None;
            RefreshHistory(cert);
        }

        private void RefreshHistory(LiftCertificate cert)
        {
            if (!IsHistoryOpen)
            {
                return;
            }

            var count = cert.History.Count;
            while (_historyRows.Count < count)
            {
                var row = Text("lift-certificate-history-row");
                HistoryList.Add(row);
                _historyRows.Add(row);
            }

            for (var i = 0; i < _historyRows.Count; i++)
            {
                var show = i < count;
                _historyRows[i].style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
                if (show)
                {
                    _historyRows[i].text = HistoryLine(cert.History[count - 1 - i]); // newest first
                }
            }
        }

        private static Label Text(string name)
        {
            var label = new Label { name = name, pickingMode = PickingMode.Ignore };
            label.AddToClassList("body");
            label.style.whiteSpace = WhiteSpace.Normal;
            return label;
        }

        /// <summary>"d MMM yyyy" of a calendar time, in the game's local date.</summary>
        public static string DateText(long gameSeconds) =>
            GameCalendar.LocalDateTimeAt(gameSeconds).ToString("d MMM yyyy", CultureInfo.InvariantCulture);

        /// <summary>"d MMM yyyy HH:mm" of a calendar time.</summary>
        public static string DateTimeText(long gameSeconds) =>
            GameCalendar.LocalDateTimeAt(gameSeconds).ToString("d MMM yyyy HH:mm", CultureInfo.InvariantCulture);

        /// <summary>"Valid until 31 Oct 2027" (the last day it holds), "Withdrawn" or "Expired".</summary>
        public static string StateText(LiftCertificate cert) =>
            cert.State == CertificateState.Valid ? "Valid until " + DateText(cert.ExpiresAt - GameCalendar.SecondsPerDay) : InspectionTable.NameOf(cert.State);

        /// <summary>The booked inspection with its kind, date and time; the yearly date when nothing else is booked and the lift is Valid.</summary>
        public static string NextText(LiftCertificate cert)
        {
            if (cert.HasBooking)
            {
                return InspectionTable.NameOf(cert.BookedKind) + " · " + DateTimeText(cert.BookedAt);
            }

            if (cert.State == CertificateState.Valid && !cert.IncidentRaised)
            {
                var year = GameCalendar.LocalDateTimeAt(cert.ExpiresAt - 1).Year;
                var day = 1 + cert.LiftId % InspectionTable.YearlyDays;
                return "Yearly · " + new DateTime(year, 10, day, InspectionTable.InspectionHour, 0, 0).ToString("d MMM yyyy HH:mm", CultureInfo.InvariantCulture);
            }

            return "None booked";
        }

        /// <summary>"Full service: to do", "Repair: in progress" or "Full service: done".</summary>
        public static string WorkText(LiftCertificate cert, bool mechanicAssigned) =>
            InspectionTable.NameOf(cert.Work) + ": " + (cert.WorkDone ? "done" : mechanicAssigned ? "in progress" : "to do");

        /// <summary>"2 Oct 2027 07:00 · Yearly · Passed · Tl 2,500".</summary>
        public static string HistoryLine(InspectionRecord r) =>
            DateTimeText(r.At) + " · " + InspectionTable.NameOf(r.Kind) + " · " + (r.Passed ? "Passed" : "Failed") + " · " + HudFormat.Taler(r.FeeTaler);
    }
}
