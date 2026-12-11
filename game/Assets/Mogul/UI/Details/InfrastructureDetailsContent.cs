using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Mogul.Simulation.Infrastructure;
using Mogul.Simulation.Session;
using Mogul.Simulation.Viewing;
using Mogul.Simulation.Visitors;
using UnityEngine.UIElements;

namespace Mogul.UI.Details
{
    /// <summary>
    /// A parking lot's details (game-play-parking-roads-shuttle 6.4): size, spaces, cars parked, visitors today and
    /// whether a road reaches it.
    /// </summary>
    public sealed class ParkingLotDetailsContent : IDetailsContent
    {
        public const string ConnectedText = "Connected to a road";
        public const string NotConnectedText = "Not connected to a road";
        public const string ParkingFeeButtonText = "Parking fee";

        private readonly Func<GameSession> _session;

        /// <summary>The Demolish and Move buttons and the demolition confirmation (game-play-demolish-move-structures 7.2, 7.3).</summary>
        public StructureActionsBlock Actions { get; }

        public ParkingLotDetailsContent(Func<GameSession> session, int lotId)
        {
            _session = session;
            LotId = lotId;
            Root = new VisualElement { name = "parking-lot-details" };
            Actions = new StructureActionsBlock(Root, session, new Mogul.Simulation.Structures.StructureRef(Mogul.Simulation.Structures.StructureKind.ParkingLot, lotId), true);
            TypeLabel = DetailsRows.Row(Root, "Type", "parking-lot-type");
            SizeLabel = DetailsRows.Row(Root, "Size", "parking-lot-size");
            SpacesLabel = DetailsRows.Row(Root, "Spaces", "parking-lot-spaces");
            ParkedLabel = DetailsRows.Row(Root, "Cars parked", "parking-lot-parked");
            VisitorsLabel = DetailsRows.Row(Root, "Visitors today", "parking-lot-visitors");
            ConnectedLabel = DetailsRows.Row(Root, "Road", "parking-lot-connected");
            FeeIncomeLabel = DetailsRows.Row(Root, "Fee income today", "parking-lot-fee-income");
            DriveOnsLabel = DetailsRows.Row(Root, "Driven on (fee) today", "parking-lot-fee-drive-ons");
            // game-play-parking-lot-upgrade D5: opens the Lift passes panel at its Parking section.
            ParkingFeeButton = DetailsRows.WideButton(Root, ParkingFeeButtonText, "parking-lot-fee", () => Mogul.UI.Hud.ResearchLinks.OpenParkingFee?.Invoke());
        }

        public int LotId { get; }

        public VisualElement Root { get; }

        public Label SizeLabel { get; }

        public Label SpacesLabel { get; }

        public Label ParkedLabel { get; }

        public Label VisitorsLabel { get; }

        public Label ConnectedLabel { get; }

        /// <summary>"Parking lot" or "Large parking lot".</summary>
        public Label TypeLabel { get; }

        /// <summary>The parking fees the lot took today.</summary>
        public Label FeeIncomeLabel { get; }

        /// <summary>Cars that drove on today because of the fee.</summary>
        public Label DriveOnsLabel { get; }

        public Button ParkingFeeButton { get; }

        private BuiltParkingLot Lot => _session()?.ParkingLots.Find(LotId);

        public string Title => Lot?.Type.Name ?? "Parking lot";

        public bool IsValid => Lot != null;

        public void Refresh()
        {
            var session = _session();
            var lot = Lot;
            if (lot == null)
            {
                return;
            }

            var c = CultureInfo.InvariantCulture;
            SizeLabel.text = $"{lot.SizeM.x.ToString("0", c)} × {lot.SizeM.y.ToString("0", c)} m";
            SpacesLabel.text = lot.Spaces.ToString(c);
            ParkedLabel.text = session.Cars.ParkedAt(LotId) + " / " + lot.Spaces;
            VisitorsLabel.text = session.ParkingLotVisitorsToday(LotId).ToString(c);
            ConnectedLabel.text = session.IsLotConnected(lot) ? ConnectedText : NotConnectedText;
            TypeLabel.text = lot.Type.Name;
            var income = session.Finance.Today.Structures.TryGetValue(lot.Structure, out var totals) ? totals.Income : 0;
            FeeIncomeLabel.text = Mogul.UI.Hud.HudFormat.Taler(income);
            DriveOnsLabel.text = session.FeeDriveOnsToday(LotId).ToString(c);
        }
    }

    /// <summary>A bus stop's details (task 6.4): the lines that call there (each opens its line) and the visitors waiting.</summary>
    public sealed class BusStopDetailsContent : IDetailsContent
    {
        public const string NoLinesText = "No line calls here yet";

        private readonly Func<GameSession> _session;
        private readonly VisualElement _lines;
        private string _shownLines;

        public BusStopDetailsContent(Func<GameSession> session, int stopId)
        {
            _session = session;
            StopId = stopId;
            Root = new VisualElement { name = "bus-stop-details" };
            WaitingLabel = DetailsRows.Row(Root, "Visitors waiting", "bus-stop-waiting");
            DetailsRows.Section(Root, "Lines");
            _lines = new VisualElement { name = "bus-stop-lines" };
            Root.Add(_lines);
        }

        public int StopId { get; }

        public VisualElement Root { get; }

        public Label WaitingLabel { get; }

        /// <summary>One button per line calling here; a click or tap opens the line's panel.</summary>
        public IEnumerable<Button> LineButtons => _lines.Query<Button>().ToList();

        private BusStop Stop => _session()?.Shuttle.FindStop(StopId);

        public string Title => Stop?.Name ?? "Bus stop";

        public bool IsValid => Stop != null;

        public void Refresh()
        {
            var session = _session();
            if (Stop == null)
            {
                return;
            }

            WaitingLabel.text = session.Shuttle.WaitingAt(StopId).ToString(CultureInfo.InvariantCulture);
            var lines = session.Shuttle.LinesAt(StopId);
            var key = string.Join(",", lines.Select(l => l.Id));
            if (key == _shownLines)
            {
                return;
            }

            _shownLines = key;
            _lines.Clear();
            if (lines.Count == 0)
            {
                var none = new Label(NoLinesText) { pickingMode = PickingMode.Ignore };
                none.AddToClassList("body");
                _lines.Add(none);
            }

            foreach (var line in lines)
            {
                var id = line.Id;
                DetailsRows.WideButton(_lines, line.Name, "bus-stop-line-" + id,
                    () => WorldSelectionHub.Select(new SelectionTarget(SelectionKind.ShuttleLine, id)));
            }
        }
    }

    /// <summary>
    /// A shuttle line's details (task 6.4): its stops, buses with Add bus and Remove bus, passengers today and Delete line
    /// behind an on-screen confirmation.
    /// </summary>
    public sealed class ShuttleLineDetailsContent : IDetailsContent
    {
        public const string AddBusText = "Add bus";
        public const string RemoveBusText = "Remove bus";
        public const string DeleteLineText = "Delete line";
        public const string DeleteQuestion = "Delete this line? The stops stay; its buses are sold for nothing.";

        private readonly Func<GameSession> _session;
        private readonly ConfirmDialog _confirm;

        public ShuttleLineDetailsContent(Func<GameSession> session, int lineId, ConfirmDialog confirm)
        {
            _session = session;
            _confirm = confirm;
            LineId = lineId;
            Root = new VisualElement { name = "shuttle-line-details" };
            StopsLabel = DetailsRows.Row(Root, "Stops", "shuttle-line-stops");
            BusesLabel = DetailsRows.Row(Root, "Buses", "shuttle-line-buses");
            LoopLabel = DetailsRows.Row(Root, "Bus every", "shuttle-line-headway");
            PassengersLabel = DetailsRows.Row(Root, "Passengers today", "shuttle-line-passengers");
            ReasonLabel = new Label { name = "shuttle-line-reason", pickingMode = PickingMode.Ignore };
            ReasonLabel.AddToClassList("body");
            Root.Add(ReasonLabel);
            AddBusButton = DetailsRows.WideButton(Root, AddBusText, "shuttle-line-add-bus", AddBus);
            RemoveBusButton = DetailsRows.WideButton(Root, RemoveBusText, "shuttle-line-remove-bus", RemoveBus);
            DeleteButton = DetailsRows.WideButton(Root, DeleteLineText, "shuttle-line-delete", AskDelete);
        }

        public int LineId { get; }

        public VisualElement Root { get; }

        public Label StopsLabel { get; }

        public Label BusesLabel { get; }

        public Label LoopLabel { get; }

        public Label PassengersLabel { get; }

        public Label ReasonLabel { get; }

        public Button AddBusButton { get; }

        public Button RemoveBusButton { get; }

        public Button DeleteButton { get; }

        private ShuttleLine Line => _session()?.Shuttle.FindLine(LineId);

        public string Title => Line?.Name ?? "Shuttle line";

        public bool IsValid => Line != null;

        public void AddBus()
        {
            var session = _session();
            if (session == null || Line == null)
            {
                return;
            }

            var paid = new AddBusCommand(LineId, session.QuoteBus()).Execute(session);
            ReasonLabel.text = paid.IsOk ? string.Empty : Mogul.UI.Build.BuildStepBar.AffordabilityText(paid);
            Refresh();
        }

        public void RemoveBus()
        {
            _session()?.RemoveBus(LineId);
            Refresh();
        }

        /// <summary>Asks first; without a dialog (tests) it deletes at once.</summary>
        public void AskDelete()
        {
            if (_confirm == null)
            {
                Delete();
                return;
            }

            _confirm.Ask(DeleteQuestion, DeleteLineText, Delete);
        }

        private void Delete() => _session()?.DeleteShuttleLine(LineId);

        public void Refresh()
        {
            var session = _session();
            var line = Line;
            if (line == null)
            {
                return;
            }

            var c = CultureInfo.InvariantCulture;
            StopsLabel.text = string.Join(" → ", line.StopIds.Select(id => session.Shuttle.FindStop(id)?.Name ?? id.ToString(c)));
            BusesLabel.text = line.Buses.Count + " / " + InfrastructureTuning.MaxBusesPerLine;
            LoopLabel.text = Math.Round(line.Headway / 60.0).ToString(c) + " min";
            PassengersLabel.text = line.PassengersToday.ToString(c);
            AddBusButton.SetEnabled(line.Buses.Count < InfrastructureTuning.MaxBusesPerLine);
            RemoveBusButton.SetEnabled(line.Buses.Count > 1);
        }
    }
}
