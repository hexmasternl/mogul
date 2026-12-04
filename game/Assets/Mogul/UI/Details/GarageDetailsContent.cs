using System;
using System.Collections.Generic;
using Mogul.Simulation.Maintenance;
using Mogul.Simulation.Services;
using Mogul.Simulation.Session;
using Mogul.UI.Hud;
using UnityEngine.UIElements;

namespace Mogul.UI.Details
{
    /// <summary>
    /// A maintenance garage's details (object-details-panel spec "Maintenance garage details"): each mechanic based
    /// there with their activity and a Dismiss button (confirmed through the panel's <see cref="ConfirmDialog"/>), the
    /// wage per mechanic per day, the number of lifts needing a repair or service, and Hire mechanic (disabled at 4).
    /// </summary>
    public sealed class GarageDetailsContent : IDetailsContent
    {
        private readonly Func<GameSession> _session;
        private readonly ConfirmDialog _confirm;
        private readonly VisualElement _list;
        private readonly List<(int Id, Label Activity, Button Dismiss)> _rows = new List<(int, Label, Button)>();

        public GarageDetailsContent(Func<GameSession> session, int garageId, ConfirmDialog confirm)
        {
            _session = session;
            _confirm = confirm;
            GarageId = garageId;
            Root = new VisualElement { name = "garage-details" };
            Facts = new StructureFactsBlock(Root, new Mogul.Simulation.Structures.StructureRef(Mogul.Simulation.Structures.StructureKind.ServiceBuilding, garageId));
            WageLabel = DetailsRows.Row(Root, "Wage", "garage-wage");
            WageLabel.text = HudFormat.Taler(MaintenanceSystem.WageTalerPerDay) + " per mechanic per day";
            NeedingWorkLabel = DetailsRows.Row(Root, "Lifts needing work", "garage-needing-work");
            DetailsRows.Section(Root, "Mechanics");
            _list = new VisualElement { name = "garage-mechanics" };
            Root.Add(_list);
            EmptyLabel = new Label("No mechanics yet") { name = "garage-no-mechanics", pickingMode = PickingMode.Ignore };
            EmptyLabel.AddToClassList("body");
            EmptyLabel.AddToClassList("details-panel__key");
            _list.Add(EmptyLabel);
            HireButton = DetailsRows.WideButton(Root, "Hire mechanic", "garage-hire", Hire);
            DetailsRows.Section(Root, "Vehicles");
            Vehicles = new VehicleListBlock(Root, "garage-vehicles");
        }

        public int GarageId { get; }

        public VisualElement Root { get; }

        public Label WageLabel { get; }

        public Label NeedingWorkLabel { get; }

        public Label EmptyLabel { get; }

        public Button HireButton { get; }

        /// <summary>Type, build date, running cost (wages included) and revenue.</summary>
        public StructureFactsBlock Facts { get; }

        /// <summary>The vehicles based at the garage (its snowmobiles).</summary>
        public VehicleListBlock Vehicles { get; }

        /// <summary>The activity label of each listed mechanic, by mechanic id.</summary>
        public Label ActivityOf(int mechanicId) => _rows.Find(r => r.Id == mechanicId).Activity;

        /// <summary>The Dismiss button of mechanic <paramref name="mechanicId"/>.</summary>
        public Button DismissOf(int mechanicId) => _rows.Find(r => r.Id == mechanicId).Dismiss;

        public string Title => Garage?.Design.Name ?? "Maintenance garage";

        public bool IsValid => Garage != null;

        private BuiltServiceBuilding Garage => _session()?.ServiceBuildings.Find(GarageId);

        public void Refresh()
        {
            var session = _session();
            if (session == null || Garage == null)
            {
                return;
            }

            var m = session.Maintenance;
            var needing = 0;
            foreach (var c in m.Conditions)
            {
                needing += c.NeedsWork ? 1 : 0;
            }

            NeedingWorkLabel.text = needing.ToString();
            SyncRows(m);
            foreach (var (id, activity, _) in _rows)
            {
                var mechanic = m.State.FindMechanic(id);
                if (mechanic != null)
                {
                    activity.text = ActivityText(m, mechanic);
                }
            }

            HireButton.SetEnabled(m.CanHire(GarageId));
            Facts.Refresh(session);
            Vehicles.Refresh(Garage);
        }

        /// <summary>"At the garage", "Riding to &lt;lift&gt;", "Servicing &lt;lift&gt;", "Repairing &lt;lift&gt;" or "Returning".</summary>
        public static string ActivityText(MaintenanceSystem maintenance, Mechanic mechanic)
        {
            var lift = mechanic.ClaimedLiftId != 0 ? maintenance.ConditionOf(mechanic.ClaimedLiftId)?.Lift.Label : null;
            switch (mechanic.Activity)
            {
                case MechanicActivity.Riding:
                    return "Riding to " + (lift ?? "a lift");
                case MechanicActivity.SteppingOff:
                case MechanicActivity.Working:
                case MechanicActivity.SteppingOn when lift != null:
                    return (mechanic.Job == MechanicJob.Repair ? "Repairing " : "Servicing ") + (lift ?? "a lift");
                case MechanicActivity.Returning:
                case MechanicActivity.SteppingOn:
                    return "Returning";
                default:
                    return "At the garage";
            }
        }

        private void SyncRows(MaintenanceSystem m)
        {
            var ids = new List<int>();
            foreach (var mechanic in m.State.Mechanics)
            {
                if (mechanic.GarageId == GarageId)
                {
                    ids.Add(mechanic.Id);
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
                var row = new VisualElement { name = "mechanic-" + id, pickingMode = PickingMode.Ignore };
                row.AddToClassList(DetailsRows.RowClass);
                var text = new VisualElement { pickingMode = PickingMode.Ignore };
                text.style.flexShrink = 1;
                var name = new Label("Mechanic " + id) { pickingMode = PickingMode.Ignore };
                name.AddToClassList("body");
                name.AddToClassList("details-panel__value");
                var activity = new Label { name = "mechanic-activity-" + id, pickingMode = PickingMode.Ignore };
                activity.AddToClassList("caption");
                activity.AddToClassList("details-panel__key");
                text.Add(name);
                text.Add(activity);
                var mechanicId = id;
                var dismiss = new Button(() => AskDismiss(mechanicId)) { text = "Dismiss", name = "mechanic-dismiss-" + id };
                dismiss.AddToClassList("mogul-button");
                dismiss.AddToClassList("details-panel__button");
                row.Add(text);
                row.Add(dismiss);
                _list.Add(row);
                _rows.Add((id, activity, dismiss));
            }
        }

        private void Hire()
        {
            var session = _session();
            if (session != null)
            {
                new HireMechanicCommand(GarageId).Execute(session);
                Refresh();
            }
        }

        private void AskDismiss(int mechanicId) =>
            _confirm.Ask("Dismiss mechanic " + mechanicId + "? They leave at once with their snowmobile.", "Dismiss", () =>
            {
                var session = _session();
                if (session != null)
                {
                    new DismissMechanicCommand(mechanicId).Execute(session);
                    Refresh();
                }
            });
    }

    /// <summary>
    /// A rescue station's or medical centre's details (object-details-panel spec "Other service buildings",
    /// structure-details spec "Service building facts"): the common facts and the vehicles based there, no hire controls.
    /// </summary>
    public sealed class ServiceBuildingDetailsContent : IDetailsContent
    {
        private readonly Func<GameSession> _session;
        private readonly VehicleListBlock _vehicles;

        public ServiceBuildingDetailsContent(Func<GameSession> session, int buildingId)
        {
            _session = session;
            BuildingId = buildingId;
            Root = new VisualElement { name = "service-building-details" };
            Facts = new StructureFactsBlock(Root, new Mogul.Simulation.Structures.StructureRef(Mogul.Simulation.Structures.StructureKind.ServiceBuilding, buildingId));
            DetailsRows.Section(Root, "Vehicles");
            _vehicles = new VehicleListBlock(Root, "service-building-vehicles");
        }

        public int BuildingId { get; }

        public VisualElement Root { get; }

        public StructureFactsBlock Facts { get; }

        public VisualElement VehicleList => _vehicles.Root;

        private BuiltServiceBuilding Building => _session()?.ServiceBuildings.Find(BuildingId);

        public string Title => Building?.Design.Name ?? "Service building";

        public bool IsValid => Building != null;

        /// <summary>The vehicle names listed, in parking order.</summary>
        public IEnumerable<string> VehicleNames => _vehicles.Names;

        public void Refresh()
        {
            var building = Building;
            if (building == null)
            {
                return;
            }

            Facts.Refresh(_session());
            _vehicles.Refresh(building);
        }
    }

    /// <summary>The vehicles based at a service building, by name in parking order ("None" when it has none).</summary>
    public sealed class VehicleListBlock
    {
        public VehicleListBlock(VisualElement parent, string name)
        {
            Root = new VisualElement { name = name, pickingMode = PickingMode.Ignore };
            parent.Add(Root);
        }

        public VisualElement Root { get; }

        public IEnumerable<string> Names
        {
            get
            {
                foreach (var e in Root.Children())
                {
                    yield return ((Label)e).text;
                }
            }
        }

        public void Refresh(BuiltServiceBuilding building)
        {
            if (building == null || Root.childCount == Math.Max(1, building.Vehicles.Count))
            {
                return;
            }

            Root.Clear();
            foreach (var v in building.Vehicles)
            {
                Root.Add(Item(ServiceVehicles.NameOf(v.Kind)));
            }

            if (building.Vehicles.Count == 0)
            {
                Root.Add(Item("None"));
            }
        }

        private static Label Item(string text)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.AddToClassList("body");
            label.style.minHeight = 28;
            return label;
        }
    }
}
