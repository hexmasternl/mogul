using System;
using Mogul.Simulation.Lifts.Detachable;
using Mogul.Simulation.Maintenance;
using Mogul.Simulation.Session;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Visitors;
using UnityEngine.UIElements;

namespace Mogul.UI.Details
{
    /// <summary>
    /// A lift's details (object-details-panel spec "Lift details", structure-details spec "Lift facts"): the common
    /// facts, its length along the line, its capacity at the set speed, its line speed (with − / + for detachable
    /// chairlifts and gondolas, lift-speed-control spec), its condition with the band, its status and its last maintenance, and its queue,
    /// wait now and peak wait today (game-play-lift-queues).
    /// Refreshed every frame the panel is open.
    /// </summary>
    public sealed class LiftDetailsContent : IDetailsContent
    {
        private readonly Func<GameSession> _session;

        /// <summary>The Demolish and Move buttons and the demolition confirmation (game-play-demolish-move-structures 7.2, 7.3).</summary>
        public StructureActionsBlock Actions { get; }

        public LiftDetailsContent(Func<GameSession> session, int liftId)
        {
            _session = session;
            LiftId = liftId;
            Root = new VisualElement { name = "lift-details" };
            Actions = new StructureActionsBlock(Root, session, new Mogul.Simulation.Structures.StructureRef(Mogul.Simulation.Structures.StructureKind.Lift, liftId), false);
            // Close lift / Open lift goes first in the action row at the foot of the panel (design system "Details panel":
            // secondary actions on the left), its reason under the row.
            var actionRow = Actions.Root.Q("structure-actions-row");
            CloseOpenButton = DetailsRows.WideButton(actionRow, CloseLiftText, "lift-close-open", ToggleClosed);
            CloseOpenButton.AddToClassList("details-panel__control");
            CloseOpenButton.style.flexGrow = 1f;
            CloseOpenButton.SendToBack();
            CloseNote = new Label { name = "lift-close-note", pickingMode = PickingMode.Ignore };
            CloseNote.AddToClassList("body");
            CloseNote.style.whiteSpace = WhiteSpace.Normal;
            CloseNote.style.display = DisplayStyle.None;
            Actions.Root.Insert(Actions.Root.IndexOf(actionRow) + 1, CloseNote);
            Facts = new StructureFactsBlock(Root, new StructureRef(StructureKind.Lift, liftId));
            LengthLabel = DetailsRows.Row(Root, "Length", "lift-length");
            CapacityLabel = DetailsRows.Row(Root, "Capacity", "lift-capacity");
            SpeedLabel = DetailsRows.Row(Root, "Line speed", "lift-speed");
            var speedControlled = session()?.Lifts.FindSpeedControlled(liftId) != null;
            if (speedControlled)
            {
                var row = SpeedLabel.parent;
                SlowerButton = StepButton("−", "lift-speed-down", () => Step(-SetLiftSpeedCommand.Step));
                FasterButton = StepButton("+", "lift-speed-up", () => Step(SetLiftSpeedCommand.Step));
                var stepper = new VisualElement { name = "lift-speed-stepper", pickingMode = PickingMode.Ignore };
                stepper.style.flexDirection = FlexDirection.Row;
                stepper.style.alignItems = Align.Center;
                row.Remove(SpeedLabel);
                stepper.Add(SlowerButton);
                stepper.Add(SpeedLabel);
                stepper.Add(FasterButton);
                row.Add(stepper);
            }

            MaxSpeedLabel = DetailsRows.Row(Root, "Max speed", "lift-max-speed");
            if (session()?.Lifts.FindDetachableLift(liftId) != null)
            {
                ComfortLabel = DetailsRows.Row(Root, "Comfort", "lift-comfort");
            }

            ConditionLabel = DetailsRows.Row(Root, "Condition", "lift-condition");
            StatusLabel = DetailsRows.Row(Root, "Status", "lift-status");
            LastMaintenanceLabel = DetailsRows.Row(Root, "Last maintenance", "lift-last-maintenance");
            QueueLabel = DetailsRows.Row(Root, "Queue", "lift-queue");
            WaitLabel = DetailsRows.Row(Root, "Wait now", "lift-wait");
            PeakWaitLabel = DetailsRows.Row(Root, "Peak wait today", "lift-peak-wait");
            WindowSoldLabel = DetailsRows.Row(Root, "Passes sold at the window today", "lift-window-sold");
            WindowWaitLabel = DetailsRows.Row(Root, "Average pass wait", "lift-window-wait");
            Gondola = GondolaDetailsBlock.For(Root, session, liftId);
            CableCar = CableCarDetailsBlock.For(Root, session, liftId);
            SummitMark = DetailsRows.Mark(Root, SummitStationText, "lift-summit");
            Certificate = new LiftCertificateBlock(Root, session, liftId);
            Upgrades = LiftUpgradesBlock.For(Root, session, liftId);
            Replace = new LiftReplaceBlock(Root, session, liftId);
        }

        /// <summary>The Certificate section (lift-inspections): state, next inspection, findings, required work and History.</summary>
        public LiftCertificateBlock Certificate { get; }

        /// <summary>The Upgrades section (lift-upgrades); null when no upgrade fits the lift.</summary>
        public LiftUpgradesBlock Upgrades { get; }

        /// <summary>Replace, the type choice and the preview (lift-replacement).</summary>
        public LiftReplaceBlock Replace { get; }

        /// <summary>The lift's maximum line speed with its upgrades (lift-upgrades "Upgrade effects on the lift").</summary>
        public Label MaxSpeedLabel { get; }

        /// <summary>The rider comfort with covers and heated seats; null for lifts other than detachables.</summary>
        public Label ComfortLabel { get; }

        public int LiftId { get; }

        public VisualElement Root { get; }

        public StructureFactsBlock Facts { get; }

        /// <summary>The mid-station, direction and cabin colour rows; null for lifts other than gondolas.</summary>
        public GondolaDetailsBlock Gondola { get; }

        /// <summary>The type, cabin, trip, ride and tower rows; null for lifts other than cable cars.</summary>
        public CableCarDetailsBlock CableCar { get; }

        public const string SummitStationText = "Summit station";

        /// <summary>The "Summit station" row (icon and text), shown while the lift's top station is a summit station (summit-stations).</summary>
        public VisualElement SummitMark { get; }

        public bool ShowsSummitStation => DetailsRows.IsMarkShown(SummitMark);

        public Label LengthLabel { get; }

        public Label CapacityLabel { get; }

        public Label SpeedLabel { get; }

        /// <summary>The − button; null for lifts without a speed control.</summary>
        public Button SlowerButton { get; }

        /// <summary>The + button; null for lifts without a speed control.</summary>
        public Button FasterButton { get; }

        public Label ConditionLabel { get; }

        public Label StatusLabel { get; }

        public const string CloseLiftText = "Close lift";

        public const string OpenLiftText = "Open lift";

        public const string NotDuringWorksText = "Not available during works";

        /// <summary>"Closed": a lift the player closed, once it has stopped (object-details-panel "Player closure status").</summary>
        public const string ClosedByPlayerText = "Closed";

        /// <summary>Close lift / Open lift (object-details-panel "Close lift button"): no confirmation, works while paused.</summary>
        public Button CloseOpenButton { get; }

        /// <summary>Why Close lift is disabled ("Not available during works"); hidden otherwise.</summary>
        public Label CloseNote { get; }

        public Label LastMaintenanceLabel { get; }

        /// <summary>People in the queue (game-play-lift-queues).</summary>
        public Label QueueLabel { get; }

        /// <summary>The wait now in minutes, or Stopped.</summary>
        public Label WaitLabel { get; }

        public Label PeakWaitLabel { get; }

        /// <summary>Lift passes the base station's ticket window sold today (game-play-guest-amenities task 8.1).</summary>
        public Label WindowSoldLabel { get; }

        /// <summary>The average wait at the ticket window today.</summary>
        public Label WindowWaitLabel { get; }

        private LiftCondition Condition => _session()?.Maintenance.ConditionOf(LiftId);

        public string Title => Facts.Name ?? Condition?.Lift.Label ?? "Lift";

        public bool IsValid => Condition != null;

        public void Refresh()
        {
            var session = _session();
            var c = Condition;
            if (session == null || c == null)
            {
                return;
            }

            Facts.Refresh(session);
            Figures(session, out var length, out var capacity, out var speed, out var max);
            LengthLabel.text = Math.Round(length) + " m";
            CapacityLabel.text = Math.Round(capacity).ToString("N0", System.Globalization.CultureInfo.InvariantCulture) + " riders / h";
            SpeedLabel.text = speed.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " m/s";
            MaxSpeedLabel.text = MaxSpeed(session).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " m/s";
            if (ComfortLabel != null)
            {
                ComfortLabel.text = Math.Round(session.Lifts.FindDetachableLift(LiftId)?.Comfort ?? 0f).ToString(System.Globalization.CultureInfo.InvariantCulture);
            }

            SlowerButton?.SetEnabled(speed > SetLiftSpeedCommand.Lowest + 1e-3f);
            FasterButton?.SetEnabled(speed < max - 1e-3f);
            ConditionLabel.text = ConditionText(c);
            var status = StatusText(session.Maintenance, c, session.Inspections);
            var state = session.OperatingStateOf(LiftId);
            StatusLabel.text = WorksText(session.LiftWorks.Find(LiftId)) ?? ClosureText(status, state) ?? HoursStatusText(status, state, session.LiftHours);
            RefreshCloseOpen(session);
            LastMaintenanceLabel.text = TimeAgo.Format(c.LastServicedAt, session.Calendar.GameSeconds);
            var stats = session.Visitors.QueueStats;
            QueueFigures(session, stats, out var queue, out var wait, out var peak);
            QueueLabel.text = queue.ToString(System.Globalization.CultureInfo.InvariantCulture);
            WaitLabel.text = Mogul.Simulation.Visitors.LiftQueueStats.Format(wait);
            PeakWaitLabel.text = Mogul.Simulation.Visitors.LiftQueueStats.Format(peak);
            session.Visitors.PassFigures.TryGetValue(new StructureRef(StructureKind.Lift, LiftId), out var window);
            WindowSoldLabel.text = (window?.ServedToday ?? 0).ToString(System.Globalization.CultureInfo.InvariantCulture);
            WindowWaitLabel.text = Math.Round(window?.AverageWaitMinutes ?? 0).ToString(System.Globalization.CultureInfo.InvariantCulture) + " min";
            Gondola?.Refresh();
            CableCar?.Refresh();
            DetailsRows.ShowMark(SummitMark, session.IsSummitLift(LiftId));
            Certificate.Refresh();
            Upgrades?.Refresh();
            Replace.Refresh();
        }

        /// <summary>
        /// The works status (lift-works "Works status"), which goes before the condition status: "Upgrade works – 2 days
        /// left" or "Being replaced – 14 days left", the days rounded up; null without works.
        /// </summary>
        public static string WorksText(Mogul.Simulation.Lifts.LiftWorksJob job)
        {
            if (job == null)
            {
                return null;
            }

            var days = job.DaysLeft;
            return (job.Kind == Mogul.Simulation.Lifts.LiftWorksKind.Upgrade ? "Upgrade works" : "Being replaced") + " – "
                + (days == 1 ? "1 day" : days + " days") + " left";
        }

        /// <summary>
        /// The player closure status (object-details-panel "Player closure status"): "Closing" while a lift the player
        /// closed winds down, "Closed" once it stopped; null when it is not closed or a fault status applies.
        /// </summary>
        public static string ClosureText(string status, Mogul.Simulation.Visitors.LiftOperatingState state)
        {
            if (status != LiftWearTable.NameOf(LiftStatus.Running))
            {
                return null;
            }

            return state switch
            {
                Mogul.Simulation.Visitors.LiftOperatingState.ClosingByPlayer => ClosingText,
                Mogul.Simulation.Visitors.LiftOperatingState.ClosedByPlayer => ClosedByPlayerText,
                _ => null,
            };
        }

        /// <summary>Close lift or Open lift by the lift's closure; Close lift disabled with its reason during works.</summary>
        private void RefreshCloseOpen(GameSession session)
        {
            var closed = session.IsClosedByPlayer(LiftId);
            var blocked = !closed && session.LiftWorks.HasWorks(LiftId);
            CloseOpenButton.text = closed ? OpenLiftText : CloseLiftText;
            CloseOpenButton.SetEnabled(!blocked);
            CloseNote.text = blocked ? NotDuringWorksText : string.Empty;
            CloseNote.style.display = blocked ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>Closes or opens the lift at once, also while paused (lift-closures).</summary>
        private void ToggleClosed()
        {
            var session = _session();
            if (session == null)
            {
                return;
            }

            if (session.IsClosedByPlayer(LiftId))
            {
                session.OpenLift(LiftId);
            }
            else
            {
                session.CloseLift(LiftId);
            }

            Refresh();
        }

        /// <summary>The lift's maximum line speed with its upgrades.</summary>
        private float MaxSpeed(GameSession session)
        {
            var lifts = session.Lifts;
            return lifts.Find(LiftId)?.MaxSpeed ?? lifts.FindChairLift(LiftId)?.MaxSpeed ?? lifts.FindDetachableLift(LiftId)?.MaxSpeed
                ?? lifts.FindGondolaLift(LiftId)?.MaxSpeed ?? lifts.FindCableCar(LiftId)?.MaxSpeed ?? 0f;
        }

        private void Figures(GameSession session, out float length, out float capacity, out float speed, out float max)
        {
            var lifts = session.Lifts;
            var tow = lifts.Find(LiftId);
            if (tow != null)
            {
                length = tow.Plan.Length;
                capacity = tow.Capacity;
                speed = max = tow.State.TargetSpeed;
                return;
            }

            var chair = lifts.FindChairLift(LiftId);
            if (chair != null)
            {
                length = chair.Figures.Length;
                capacity = chair.Capacity;
                speed = max = chair.State.TargetSpeed;
                return;
            }

            var detachable = lifts.FindDetachableLift(LiftId);
            if (detachable != null)
            {
                length = detachable.Figures.Length;
                capacity = detachable.Capacity;
                speed = detachable.State.TargetSpeed;
                max = detachable.Type.MaxSpeed;
                return;
            }

            var car = lifts.FindCableCar(LiftId);
            if (car != null)
            {
                length = (float)car.Length;
                capacity = car.Capacity;
                speed = car.TargetSpeed;
                max = car.MaxSpeed;
                return;
            }

            var gondola = lifts.FindGondolaLift(LiftId);
            length = GondolaLength(gondola);
            capacity = gondola.Capacity;
            speed = gondola.TargetSpeed;
            max = gondola.MaxSpeed;
        }

        /// <summary>
        /// The queue, wait now and peak wait; a gondola queues per leg (gondola design §6), so its queue is the sum over
        /// its legs and its waits the longest, Stopped while it is stopped.
        /// </summary>
        private void QueueFigures(GameSession session, LiftQueueStats stats, out int queue, out int wait, out int peak)
        {
            var gondola = session.Lifts.FindGondolaLift(LiftId);
            if (gondola == null)
            {
                queue = stats.QueueOf(LiftId);
                wait = Mogul.Simulation.Visitors.LiftOperatingStates.ReadsClosed(session.OperatingStateOf(LiftId))
                    ? LiftQueueStats.Closed // stopped by the lift hours or closed by the player (lift-queues "Closed wait")
                    : stats.WaitOf(LiftId);
                peak = stats.PeakOf(LiftId);
                return;
            }

            queue = wait = peak = 0;
            foreach (var leg in Mogul.Simulation.Lifts.Gondola.GondolaLegs.IdsOf(gondola))
            {
                queue += stats.QueueOf(leg);
                wait = Math.Max(wait, stats.WaitOf(leg));
                peak = Math.Max(peak, stats.PeakOf(leg));
            }

            var state = session.OperatingStateOf(LiftId);
            if (Mogul.Simulation.Visitors.LiftOperatingStates.IsPlayerClosure(state))
            {
                wait = LiftQueueStats.Closed; // also while it winds down
            }
            else if (!gondola.State.Running)
            {
                wait = state == Mogul.Simulation.Visitors.LiftOperatingState.ClosedForHours
                    ? LiftQueueStats.Closed
                    : LiftQueueStats.Stopped;
            }
        }

        /// <summary>Station to station along the slope, as the gondola's line figures measure it.</summary>
        private static float GondolaLength(Mogul.Simulation.Lifts.Gondola.GondolaLift gondola)
        {
            var supports = gondola.Path.Supports;
            var rise = supports[supports.Count - 1].Altitude - supports[0].Altitude;
            var horizontal = gondola.Line.HorizontalLength;
            return (float)Math.Sqrt(horizontal * horizontal + rise * rise);
        }

        private void Step(float delta)
        {
            var session = _session();
            var lift = session?.Lifts.FindSpeedControlled(LiftId);
            if (lift != null)
            {
                new SetLiftSpeedCommand(LiftId, lift.TargetSpeed + delta).Execute(session);
                Refresh();
            }
        }

        private static Button StepButton(string text, string name, Action clicked)
        {
            var button = new Button(clicked) { text = text, name = name };
            button.AddToClassList("mogul-button");
            button.AddToClassList("details-panel__button");
            button.AddToClassList("details-panel__step");
            return button;
        }

        /// <summary><c>86% · Good</c>: the condition rounded down to a whole percent, and the band.</summary>
        public static string ConditionText(LiftCondition c) =>
            (int)Math.Floor(c.Percent) + "% · " + LiftWearTable.NameOf(c.Band);

        /// <summary>
        /// Running, Broken down or Closed for safety; while a mechanic has claimed the lift, "Mechanic on the way" until
        /// they arrive and "Being serviced" while they are at the station.
        /// </summary>
        public static string StatusText(MaintenanceSystem maintenance, LiftCondition c) => StatusText(maintenance, c, null);

        /// <summary>
        /// The status with the certificate (lift-inspections, design §1), in this order: Broken down, Closed for safety,
        /// Mechanic on the way or Being serviced; then "Awaiting inspection" when an inspection is booked and the lift may
        /// not run; then "No certificate" when the certificate is not Valid; else Running.
        /// </summary>
        public static string StatusText(MaintenanceSystem maintenance, LiftCondition c, InspectionSystem inspections)
        {
            var text = StatusTextWithoutCertificate(maintenance, c);
            var cert = inspections?.CertificateOf(c.LiftId);
            if (cert == null || c.Status != LiftStatus.Running || text != LiftWearTable.NameOf(LiftStatus.Running))
            {
                return text;
            }

            if (cert.HasBooking && !inspections.MayRun(c.LiftId))
            {
                return AwaitingInspectionText;
            }

            return cert.State != CertificateState.Valid ? NoCertificateText : text;
        }

        /// <summary>"Closing" while a lift empties after closing (object-details-panel "Lift hours status").</summary>
        public const string ClosingText = "Closing";

        /// <summary>
        /// The lift hours status (object-details-panel "Lift hours status"): a lift that would read Running reads "Closing"
        /// while it empties after closing and "Closed – opens 08:30" (the opening time from the lift hours) while the hours
        /// stop it. Any fault or works status takes precedence and is returned unchanged.
        /// </summary>
        public static string HoursStatusText(string status, Mogul.Simulation.Visitors.LiftOperatingState state, Mogul.Simulation.Visitors.LiftHours hours)
        {
            if (status != LiftWearTable.NameOf(LiftStatus.Running))
            {
                return status;
            }

            return state switch
            {
                Mogul.Simulation.Visitors.LiftOperatingState.Emptying => ClosingText,
                Mogul.Simulation.Visitors.LiftOperatingState.ClosedForHours => ClosedText(hours),
                _ => status,
            };
        }

        /// <summary>"Closed – opens 08:30", the time from <paramref name="hours"/>.</summary>
        public static string ClosedText(Mogul.Simulation.Visitors.LiftHours hours)
        {
            var minutes = (int)Math.Round(hours.OpenHour * 60.0);
            return "Closed – opens " + (minutes / 60).ToString("00", System.Globalization.CultureInfo.InvariantCulture) + ":"
                + (minutes % 60).ToString("00", System.Globalization.CultureInfo.InvariantCulture);
        }

        public const string AwaitingInspectionText = "Awaiting inspection";

        public const string NoCertificateText = "No certificate";

        private static string StatusTextWithoutCertificate(MaintenanceSystem maintenance, LiftCondition c)
        {
            var mechanic = c.ClaimedBy != 0 ? maintenance.State.FindMechanic(c.ClaimedBy) : null;
            if (mechanic != null && mechanic.ClaimedLiftId == c.LiftId)
            {
                if (mechanic.IsAtStation)
                {
                    return "Being serviced";
                }

                if (mechanic.Activity == MechanicActivity.Riding)
                {
                    return "Mechanic on the way";
                }
            }

            return LiftWearTable.NameOf(c.Status);
        }
    }
}
