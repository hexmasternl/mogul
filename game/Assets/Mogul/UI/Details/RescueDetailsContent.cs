using System;
using System.Collections.Generic;
using Mogul.Simulation.Rescue;
using Mogul.Simulation.Services;
using Mogul.Simulation.Session;
using Mogul.UI.Hud;
using UnityEngine.UIElements;

namespace Mogul.UI.Details
{
    /// <summary>
    /// A rescue station's details (object-details-panel "Rescue station details", "Rescue statistics in the rescue station
    /// panel", "Confirming patroller dismissal"; game-play-ski-patrol-rescue design §9): each patroller based there with
    /// their activity and a Dismiss button (Confirm / Cancel), the wage, Hire patroller (disabled at 2), the rescues waiting
    /// resort-wide, today's injuries, rescues and average response (a dash without rescues), then the vehicles.
    /// </summary>
    public sealed class RescueStationDetailsContent : IDetailsContent
    {
        public const string HireText = "Hire patroller";
        public const string NoResponseText = "–";

        /// <summary>Why Hire patroller is disabled at a full station (design review: never a greyed button without a reason).</summary>
        public static readonly string FullText = "Full: " + RescueSystem.MaxPatrollersPerStation + " patrollers per station";

        /// <summary>The reason line under Hire patroller, shown only while the station is full.</summary>
        public Label FullLabel { get; }

        private readonly Func<GameSession> _session;
        private readonly ConfirmDialog _confirm;
        private readonly VisualElement _list;
        private readonly List<(int Id, Label Activity, Button Dismiss)> _rows = new List<(int, Label, Button)>();

        public RescueStationDetailsContent(Func<GameSession> session, int stationId, ConfirmDialog confirm)
        {
            _session = session;
            _confirm = confirm;
            StationId = stationId;
            var structure = new Mogul.Simulation.Structures.StructureRef(Mogul.Simulation.Structures.StructureKind.ServiceBuilding, stationId);
            Root = new VisualElement { name = "rescue-station-details" };
            Actions = new StructureActionsBlock(Root, session, structure, true);
            Facts = new StructureFactsBlock(Root, structure);
            WageLabel = DetailsRows.Row(Root, "Wage", "rescue-wage");
            WageLabel.text = HudFormat.Taler(session()?.Rescue.WagePerDayTaler ?? RescueSystem.WageTalerPerDay) + " per patroller per day";
            DetailsRows.Section(Root, "Patrollers");
            _list = new VisualElement { name = "rescue-patrollers" };
            Root.Add(_list);
            EmptyLabel = new Label("No patrollers yet") { name = "rescue-no-patrollers", pickingMode = PickingMode.Ignore };
            EmptyLabel.AddToClassList("label");
            EmptyLabel.AddToClassList("details-panel__key");
            _list.Add(EmptyLabel);
            HireButton = DetailsRows.WideButton(Root, HireText, "rescue-hire", Hire);
            HireButton.AddToClassList("details-panel__control");
            FullLabel = new Label(FullText) { name = "rescue-full", pickingMode = PickingMode.Ignore };
            FullLabel.AddToClassList("caption");
            FullLabel.AddToClassList("details-panel__note");
            FullLabel.style.display = DisplayStyle.None;
            Root.Add(FullLabel);
            DetailsRows.Section(Root, "Today");
            WaitingLabel = DetailsRows.Row(Root, "Waiting for a patroller", "rescue-waiting");
            InjuriesLabel = DetailsRows.Row(Root, "Injuries", "rescue-injuries");
            RescuesLabel = DetailsRows.Row(Root, "Rescues", "rescue-rescues");
            ResponseLabel = DetailsRows.Row(Root, "Average response", "rescue-response");
            DetailsRows.Section(Root, "Vehicles");
            Vehicles = new VehicleListBlock(Root, "rescue-vehicles");
        }

        public int StationId { get; }

        public VisualElement Root { get; }

        public StructureActionsBlock Actions { get; }

        public StructureFactsBlock Facts { get; }

        public VehicleListBlock Vehicles { get; }

        public Label WageLabel { get; }

        public Label EmptyLabel { get; }

        public Button HireButton { get; }

        public Label WaitingLabel { get; }

        public Label InjuriesLabel { get; }

        public Label RescuesLabel { get; }

        public Label ResponseLabel { get; }

        public string Title => Station?.Design.Name ?? "Rescue station";

        public bool IsValid => Station != null;

        private BuiltServiceBuilding Station => _session()?.ServiceBuildings.Find(StationId);

        /// <summary>The activity label of each listed patroller, by patroller id.</summary>
        public Label ActivityOf(int patrollerId) => _rows.Find(r => r.Id == patrollerId).Activity;

        /// <summary>The Dismiss button of each listed patroller, by patroller id.</summary>
        public Button DismissOf(int patrollerId) => _rows.Find(r => r.Id == patrollerId).Dismiss;

        public void Refresh()
        {
            var session = _session();
            if (session == null || Station == null)
            {
                return;
            }

            var rescue = session.Rescue;
            SyncRows(rescue);
            foreach (var (id, activity, _) in _rows)
            {
                var p = rescue.State.FindPatroller(id);
                if (p != null)
                {
                    activity.text = rescue.ActivityText(p);
                }
            }

            var canHire = rescue.CanHire(StationId);
            HireButton.SetEnabled(canHire);
            FullLabel.style.display = canHire ? DisplayStyle.None : DisplayStyle.Flex;
            WaitingLabel.text = rescue.WaitingRescues.ToString();
            InjuriesLabel.text = (session.Visitors.MinorInjuriesToday + session.Visitors.ModerateInjuriesToday).ToString();
            RescuesLabel.text = rescue.RescuesToday.ToString();
            var average = rescue.AverageResponseMinutesToday;
            ResponseLabel.text = average.HasValue ? average.Value + " min" : NoResponseText;
            Facts.Refresh(session);
            Vehicles.Refresh(Station);
        }

        /// <summary>What Hire patroller does.</summary>
        public void Hire()
        {
            var session = _session();
            if (session?.Rescue.Hire(StationId) != null)
            {
                Refresh();
            }
        }

        /// <summary>What Dismiss next to patroller <paramref name="patrollerId"/> does: asks for Confirm or Cancel.</summary>
        public void AskDismiss(int patrollerId) =>
            _confirm.Ask("Dismiss Patroller " + patrollerId + "? A rescue they are on goes to another patroller.", "Dismiss", () =>
            {
                var session = _session();
                if (session != null && session.Rescue.Dismiss(patrollerId))
                {
                    Refresh();
                }
            });

        private void SyncRows(RescueSystem rescue)
        {
            var ids = new List<int>();
            foreach (var p in rescue.Patrollers)
            {
                if (p.StationId == StationId)
                {
                    ids.Add(p.Id);
                }
            }

            var same = ids.Count == _rows.Count;
            for (var i = 0; same && i < ids.Count; i++)
            {
                same = ids[i] == _rows[i].Id;
            }

            if (same)
            {
                return;
            }

            _list.Clear();
            _rows.Clear();
            if (ids.Count == 0)
            {
                _list.Add(EmptyLabel);
            }

            foreach (var id in ids)
            {
                var row = DetailsRows.ControlRow(new VisualElement { name = "patroller-" + id, pickingMode = PickingMode.Ignore });
                row.AddToClassList("details-panel__row--spaced");
                var text = new VisualElement { pickingMode = PickingMode.Ignore };
                text.style.flexShrink = 1;
                var name = new Label("Patroller " + id) { pickingMode = PickingMode.Ignore };
                name.AddToClassList("body");
                name.AddToClassList("details-panel__value");
                var activity = new Label { name = "patroller-activity-" + id, pickingMode = PickingMode.Ignore };
                activity.AddToClassList("caption");
                activity.AddToClassList("details-panel__key");
                text.Add(name);
                text.Add(activity);
                var patrollerId = id;
                var dismiss = new Button(() => AskDismiss(patrollerId)) { text = "Dismiss", name = "patroller-dismiss-" + id };
                dismiss.AddToClassList("mogul-button");
                dismiss.AddToClassList("details-panel__button");
                row.Add(text);
                row.Add(dismiss);
                _list.Add(row);
                _rows.Add((id, activity, dismiss));
            }
        }
    }

    /// <summary>
    /// A medical centre's details (object-details-panel "Medical centre details"): the patients in treatment, the patients
    /// treated today and the insurance fees booked today; no hire controls.
    /// </summary>
    public sealed class MedicalCentreDetailsContent : IDetailsContent
    {
        private readonly Func<GameSession> _session;

        public MedicalCentreDetailsContent(Func<GameSession> session, int clinicId)
        {
            _session = session;
            ClinicId = clinicId;
            var structure = new Mogul.Simulation.Structures.StructureRef(Mogul.Simulation.Structures.StructureKind.ServiceBuilding, clinicId);
            Root = new VisualElement { name = "medical-centre-details" };
            Actions = new StructureActionsBlock(Root, session, structure, true);
            Facts = new StructureFactsBlock(Root, structure);
            DetailsRows.Section(Root, "Treatment");
            InTreatmentLabel = DetailsRows.Row(Root, "Patients in treatment", "clinic-in-treatment");
            PatientsTodayLabel = DetailsRows.Row(Root, "Patients today", "clinic-patients-today");
            FeesTodayLabel = DetailsRows.Row(Root, "Insurance fees today", "clinic-fees-today");
            DetailsRows.Section(Root, "Vehicles");
            Vehicles = new VehicleListBlock(Root, "clinic-vehicles");
        }

        public int ClinicId { get; }

        public VisualElement Root { get; }

        public StructureActionsBlock Actions { get; }

        public StructureFactsBlock Facts { get; }

        public VehicleListBlock Vehicles { get; }

        public Label InTreatmentLabel { get; }

        public Label PatientsTodayLabel { get; }

        public Label FeesTodayLabel { get; }

        public string Title => Clinic?.Design.Name ?? "Medical centre";

        public bool IsValid => Clinic != null;

        private BuiltServiceBuilding Clinic => _session()?.ServiceBuildings.Find(ClinicId);

        public void Refresh()
        {
            var session = _session();
            if (session == null || Clinic == null)
            {
                return;
            }

            var (patients, fees) = session.Rescue.ClinicToday(ClinicId);
            InTreatmentLabel.text = session.Rescue.PatientsAt(ClinicId).ToString();
            PatientsTodayLabel.text = patients.ToString();
            FeesTodayLabel.text = HudFormat.Taler(fees);
            Facts.Refresh(session);
            Vehicles.Refresh(Clinic);
        }
    }
}
