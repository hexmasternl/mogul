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
    /// there with their activity (lift jobs and groomer driving), the
    /// wage per mechanic per day, the number of lifts needing a repair or service and Manage mechanics, which opens the
    /// Staff panel where mechanics are hired and dismissed (game-play-mechanic-pool design §4). At night a groomer
    /// without a driver shows "No driver". After the groomers, the Last grooming run section (grooming-run-report).
    /// </summary>
    public sealed class GarageDetailsContent : IDetailsContent
    {
        private readonly Func<GameSession> _session;
        private readonly ConfirmDialog _confirm;
        private readonly VisualElement _list;
        private readonly List<(int Id, Label Activity)> _rows = new List<(int, Label)>();
        private readonly VisualElement _groomerList;
        private readonly List<(Label Name, Label Activity, Button Winch)> _groomerRows = new List<(Label, Label, Button)>();

        /// <summary>The Demolish and Move buttons and the demolition confirmation (game-play-demolish-move-structures 7.2, 7.3).</summary>
        public StructureActionsBlock Actions { get; }

        public GarageDetailsContent(Func<GameSession> session, int garageId, ConfirmDialog confirm)
        {
            _session = session;
            _confirm = confirm;
            GarageId = garageId;
            Root = new VisualElement { name = "garage-details" };
            Actions = new StructureActionsBlock(Root, session, new Mogul.Simulation.Structures.StructureRef(Mogul.Simulation.Structures.StructureKind.ServiceBuilding, garageId), true);
            Facts = new StructureFactsBlock(Root, new Mogul.Simulation.Structures.StructureRef(Mogul.Simulation.Structures.StructureKind.ServiceBuilding, garageId));
            WageLabel = DetailsRows.Row(Root, "Wage", "garage-wage");
            WageLabel.text = HudFormat.Taler(MaintenanceSystem.WageTalerPerDay) + " per mechanic per day";
            NeedingWorkLabel = DetailsRows.Row(Root, "Lifts needing work", "garage-needing-work");
            DetailsRows.Section(Root, "Mechanics");
            _list = new VisualElement { name = "garage-mechanics" };
            Root.Add(_list);
            EmptyLabel = new Label("No mechanics yet") { name = "garage-no-mechanics", pickingMode = PickingMode.Ignore };
            EmptyLabel.AddToClassList("label");
            EmptyLabel.AddToClassList("details-panel__key");
            _list.Add(EmptyLabel);
            ManageButton = DetailsRows.WideButton(Root, ManageText, "garage-manage-mechanics", ManageMechanics);
            ManageButton.AddToClassList("details-panel__control");
            DetailsRows.Section(Root, "Groomers");
            _groomerList = new VisualElement { name = "garage-groomers" };
            Root.Add(_groomerList);
            GroomingReport = new GroomingReportBlock(Root, session);
            DetailsRows.Section(Root, "Vehicles");
            Vehicles = new VehicleListBlock(Root, "garage-vehicles");
        }

        public int GarageId { get; }

        public VisualElement Root { get; }

        public Label WageLabel { get; }

        public Label NeedingWorkLabel { get; }

        public Label EmptyLabel { get; }

        public const string ManageText = "Manage mechanics";

        /// <summary>The groomer activity at night for a groomer without a driver.</summary>
        public const string NoDriverText = "No driver";

        /// <summary>Opens the Staff panel.</summary>
        public Button ManageButton { get; }

        /// <summary>What Manage mechanics does: the HUD's Staff link by default; tests may replace it.</summary>
        public Action OpenStaff { get; set; } = () => ResearchLinks.OpenStaff?.Invoke();

        /// <summary>Type, build date, running cost (wages included) and revenue.</summary>
        public StructureFactsBlock Facts { get; }

        /// <summary>The vehicles based at the garage (its snowmobiles).</summary>
        public VehicleListBlock Vehicles { get; }

        /// <summary>The Last grooming run section: the whole resort's last run report, the same in every garage.</summary>
        public GroomingReportBlock GroomingReport { get; }

        /// <summary>The activity label of each listed mechanic, by mechanic id.</summary>
        public Label ActivityOf(int mechanicId) => _rows.Find(r => r.Id == mechanicId).Activity;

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
            foreach (var (id, activity) in _rows)
            {
                var mechanic = m.State.FindMechanic(id);
                if (mechanic != null)
                {
                    activity.text = ActivityText(session, mechanic);
                }
            }

            Facts.Refresh(session);
            Vehicles.Refresh(Garage);
            RefreshGroomers(session);
            GroomingReport.Refresh(session);
        }

        /// <summary>
        /// The lift activities of <see cref="ActivityText(MaintenanceSystem, Mechanic)"/>, and for a groomer driver
        /// "Driving groomer on Slope 3" while grooming or "Driving groomer" otherwise (game-play-mechanic-pool design §2).
        /// </summary>
        public static string ActivityText(GameSession session, Mechanic mechanic)
        {
            if (mechanic.Activity != MechanicActivity.DrivingGroomer)
            {
                return ActivityText(session.Maintenance, mechanic);
            }

            var driver = session.Grooming.DriverFor(mechanic.Id);
            var route = driver != null ? session.Grooming.CurrentRun?.RouteOf(driver.GarageId, driver.Index) : null;
            if (route != null && route.ActivityAt(session.Calendar.GameSeconds, out var slopeId) == Mogul.Simulation.Grooming.GroomerActivity.Grooming)
            {
                return DrivingGroomerText + " on Slope " + slopeId;
            }

            return DrivingGroomerText;
        }

        public const string DrivingGroomerText = "Driving groomer";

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
                row.Add(text);
                _list.Add(row);
                _rows.Add((id, activity));
            }
        }

        /// <summary>"Standard groomer: Grooming Slope 3" for groomer row <paramref name="index"/>.</summary>
        public string GroomerText(int index) => _groomerRows[index].Name.text + ": " + _groomerRows[index].Activity.text;

        /// <summary>The "Make winch groomer" button of groomer row <paramref name="index"/> (hidden unless offered).</summary>
        public Button WinchButtonOf(int index) => _groomerRows[index].Winch;

        /// <summary>The number of groomer rows.</summary>
        public int GroomerCount => _groomerRows.Count;

        /// <summary>"At the garage", "Driving to Slope 3", "Grooming Slope 3" or "Returning".</summary>
        public static string GroomerActivityText(Mogul.Simulation.Grooming.GroomerActivity activity, int slopeId) => activity switch
        {
            Mogul.Simulation.Grooming.GroomerActivity.Driving => "Driving to Slope " + slopeId,
            Mogul.Simulation.Grooming.GroomerActivity.Grooming => "Grooming Slope " + slopeId,
            Mogul.Simulation.Grooming.GroomerActivity.Returning => "Returning",
            _ => "At the garage",
        };

        /// <summary>The groomer rows (object-details-panel "Groomers in the garage panel", "Make winch groomer").</summary>
        private void RefreshGroomers(GameSession session)
        {
            var grooming = session.Grooming;
            var groomers = grooming.GroomersAt(GarageId);
            while (_groomerRows.Count < groomers.Count)
            {
                var index = _groomerRows.Count;
                var row = new VisualElement { name = "groomer-" + index, pickingMode = PickingMode.Ignore };
                row.AddToClassList(DetailsRows.RowClass);
                row.AddToClassList(DetailsRows.ControlRowClass); // holds the winch button
                var text = new VisualElement { pickingMode = PickingMode.Ignore };
                text.style.flexShrink = 1;
                var name = new Label { name = "groomer-kind-" + index, pickingMode = PickingMode.Ignore };
                name.AddToClassList("body");
                name.AddToClassList("details-panel__value");
                var activity = new Label { name = "groomer-activity-" + index, pickingMode = PickingMode.Ignore };
                activity.AddToClassList("caption");
                activity.AddToClassList("details-panel__key");
                text.Add(name);
                text.Add(activity);
                var winch = new Button(() => AskWinch(index))
                {
                    text = "Make winch groomer · " + HudFormat.Taler(Mogul.Simulation.Grooming.GroomingRules.WinchConversionTaler),
                    name = "groomer-winch-" + index,
                };
                winch.AddToClassList("mogul-button");
                winch.AddToClassList("details-panel__button");
                row.Add(text);
                row.Add(winch);
                _groomerList.Add(row);
                _groomerRows.Add((name, activity, winch));
            }

            for (var i = 0; i < _groomerRows.Count; i++)
            {
                var (name, activity, winch) = _groomerRows[i];
                if (i >= groomers.Count)
                {
                    winch.style.display = DisplayStyle.None;
                    continue;
                }

                var g = groomers[i];
                name.text = Mogul.Simulation.Grooming.GroomerKinds.NameOf(g.Kind);
                var undriven = grooming.CurrentRun != null && grooming.CurrentRun.RouteOf(GarageId, g.Index) == null;
                activity.text = undriven ? NoDriverText : GroomerActivityText(grooming.ActivityOf(GarageId, i, out var slopeId), slopeId);
                var offered = grooming.WinchInvented && g.Kind == Mogul.Simulation.Grooming.GroomerKind.Standard;
                winch.style.display = offered ? DisplayStyle.Flex : DisplayStyle.None;
                winch.SetEnabled(offered && grooming.CanConvert(GarageId, i) == Mogul.Simulation.Grooming.WinchConversionResult.Converted);
            }
        }

        /// <summary>What the "Make winch groomer" button of row <paramref name="index"/> does: asks for Confirm or Cancel.</summary>
        public void AskWinchFor(int index) => AskWinch(index);

        private void AskWinch(int index) =>
            _confirm.Ask("Make this groomer a winch groomer for " + HudFormat.Taler(Mogul.Simulation.Grooming.GroomingRules.WinchConversionTaler)
                         + "? It can groom black slopes but grooms half as fast. This can't be undone.", "Make winch groomer", () =>
            {
                var session = _session();
                if (session != null)
                {
                    session.ConvertToWinchGroomer(GarageId, index);
                    Refresh();
                }
            });

        /// <summary>What Manage mechanics does: opens the Staff panel.</summary>
        public void ManageMechanics() => OpenStaff?.Invoke();
    }

    /// <summary>
    /// A rescue station's or medical centre's details (object-details-panel spec "Other service buildings",
    /// structure-details spec "Service building facts"): the common facts and the vehicles based there, no hire controls.
    /// </summary>
    public sealed class ServiceBuildingDetailsContent : IDetailsContent
    {
        private readonly Func<GameSession> _session;
        private readonly VehicleListBlock _vehicles;

        /// <summary>The Demolish and Move buttons and the demolition confirmation (game-play-demolish-move-structures 7.2, 7.3).</summary>
        public StructureActionsBlock Actions { get; }

        public ServiceBuildingDetailsContent(Func<GameSession> session, int buildingId)
        {
            _session = session;
            BuildingId = buildingId;
            Root = new VisualElement { name = "service-building-details" };
            Actions = new StructureActionsBlock(Root, session, new Mogul.Simulation.Structures.StructureRef(Mogul.Simulation.Structures.StructureKind.ServiceBuilding, buildingId), true);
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
            return label;
        }
    }
}
