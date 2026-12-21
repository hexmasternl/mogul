using Mogul.Simulation.Resort;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.Simulation.Viewing;
using Mogul.Simulation.Views;
using Mogul.UI.Build;
using Mogul.UI.Hud;
using Mogul.UI.Saving;
using Mogul.UI.Shell;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.UI.Game
{
    /// <summary>
    /// The Game scene's UI: the HUD (status pills, notification drawer, Main menu button bottom left), the Build
    /// menu, the on-screen camera controls and, in development builds, the debug panels. It also tells the camera
    /// which screen points are over the HUD.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    [DefaultExecutionOrder(-1000)] // attach the shared panel before UIDocument enables
    public sealed partial class GameSceneController : MonoBehaviour
    {
        private UIDocument _document;
        private AppRoot _app;
        private GameSession _game;

        /// <summary>Keeps one top popup open at a time: Resort menu, notification drawer, build row.</summary>
        public HudPopups Popups { get; private set; }

        /// <summary>The Resort pill and its drop-down menu (game-hud-resort-menu).</summary>
        public ResortMenuController ResortMenu { get; private set; }

        /// <summary>The speed control group below the money pill (game-hud-time-controls).</summary>
        public SpeedControlsController SpeedControls { get; private set; }

        /// <summary>The Resort settings panel, opened from the Resort menu.</summary>
        public ResortSettingsPanel ResortSettings { get; private set; }

        /// <summary>The Lift passes panel (game-play-economy design §6), opened from the Resort menu.</summary>
        public LiftPassesPanel LiftPasses { get; private set; }

        /// <summary>The Resort value panel (game-resort-value), opened from the Resort menu.</summary>
        public ResortValuePanel ResortValue { get; private set; }

        /// <summary>The Milestones panel the Goals pill opens (game-play-milestones design §6).</summary>
        public Mogul.UI.Hud.MilestonesPanel Milestones { get; private set; }

        /// <summary>The weather panel the weather pill opens (game-play-weather design §7).</summary>
        public WeatherPanel WeatherPanel { get; private set; }

        /// <summary>The Research panel (game-play-research-panel), opened from the Resort menu, a locked build card or a notification.</summary>
        public Mogul.UI.Hud.ResearchPanel Research { get; private set; }

        public Mogul.UI.Hud.FinancePanel Finance { get; private set; }

        /// <summary>The Statistics panel (game-play-statistics-panel), opened from the Resort menu after Finances.</summary>
        public Mogul.UI.Hud.StatisticsPanel Statistics { get; private set; }

        /// <summary>The Bank panel (game-play-bank-loans), opened from the Finance panel's Bank button and Open Bank.</summary>
        public Mogul.UI.Hud.BankPanel Bank { get; private set; }

        /// <summary>
        /// Opens the Lift passes panel with its Parking section in view (game-play-parking-lot-upgrade D5): from a lot's
        /// Parking fee button or the "Parking too expensive" warning. A build tool or popup in the way gives way first.
        /// </summary>
        public void OpenParkingFee()
        {
            Session?.Tools.Active?.End();
            BuildMenu?.Close();
            ResortMenu?.Close();
            Finance?.Close();
            Statistics?.Close();
            Bank?.Close();
            LiftPasses?.OpenAtParking();
        }

        /// <summary>Opens the Bank panel; a build tool or popup in the way gives way first (one top popup at a time).</summary>
        private void OpenBank()
        {
            Session?.Tools.Active?.End();
            BuildMenu?.Close();
            ResortMenu?.Close();
            Finance?.Close();
            Statistics?.Close();
            Bank?.Open();
        }

        /// <summary>Following a visitor with the camera and its chip (game-play-visitor-inspect).</summary>
        public Mogul.UI.Hud.VisitorFollow Follow { get; private set; }

        /// <summary>The What visitors say panel, opened from the Resort menu (game-play-visitor-inspect).</summary>
        public Mogul.UI.Hud.VisitorFeedPanel VisitorFeed { get; private set; }

        public Mogul.UI.Hud.GuestReviewsPanel GuestReviews { get; private set; }

        /// <summary>The Expansion panel (game-play-area-unlocks), opened from Land in the Resort menu and the map's lock marker.</summary>
        public Mogul.UI.Hud.ExpansionPanel Expansion { get; private set; }

        /// <summary>The map's lock marker at the play-area edge nearest the offered area.</summary>
        public Mogul.UI.Hud.LandLockMarker LockMarker { get; private set; }

        /// <summary>The Staff panel (game-play-mechanic-pool), opened from Staff in the Resort menu, Open Staff and Manage mechanics.</summary>
        public Mogul.UI.Hud.StaffPanel Staff { get; private set; }

        /// <summary>Opens the Staff panel; a build tool or popup in the way gives way first.</summary>
        private void OpenStaff()
        {
            Session?.Tools.Active?.End();
            BuildMenu?.Close();
            ResortMenu?.Close();
            Staff?.Open();
        }

        /// <summary>Opens the Research panel; a build tool or popup in the way gives way first.</summary>
        private void OpenResearch()
        {
            Session?.Tools.Active?.End();
            BuildMenu?.Close();
            ResortMenu?.Close();
            Research?.Open();
        }

        /// <summary>The running game (published by the simulation runner); null until the base map is loaded.</summary>
        public GameSession Game => _game;

        public VisualElement Root => _document != null ? _document.rootVisualElement : null;

        /// <summary>The in-game HUD: status pills, notification drawer and bottom bar (game-player-hud).</summary>
        public HudController Hud { get; private set; }

        /// <summary>This game's HUD data: the placeholder sources until the simulation exists (game-player-hud design §7).</summary>
        public HudSession Session { get; private set; }

        /// <summary>The Build button and its row of categories; tools register with <see cref="HudSession.Tools"/>.</summary>
        public BuildMenuController BuildMenu { get; private set; }

        /// <summary>The on-screen camera controls (navigation design §10).</summary>
        public CameraControlsPanel CameraControlsPanel { get; private set; }

        /// <summary>The details panel of the selected object (game-play-lift-maintenance design §6).</summary>
        public Mogul.UI.Details.DetailsPanel Details { get; private set; }

        /// <summary>The wait badges over busy lifts (game-play-lift-queues).</summary>
        public LiftWaitBadges WaitBadges { get; private set; }

        /// <summary>The running game's maintenance notifications, listened to next to the HUD's own feed.</summary>
        public MaintenanceNotificationFeed MaintenanceNotifications { get; private set; }

        private System.Action _stopMaintenanceNotifications;

        private System.Action _stopVisitorNotifications;

        private System.Action _stopResearchNotifications;
        private System.Action _stopUnlockNotifications;
        private System.Action _stopMilestoneNotifications;

        /// <summary>Opens the build row (a notification's Show in build menu): any open tool or popup gives way first.</summary>
        private void OpenBuildMenu()
        {
            Session?.Tools.Active?.End();
            BuildMenu?.Open();
        }

        /// <summary>
        /// Open Build menu on an expanded requirement row (game-ui-expansion-requirement-help design §3): the Expansion
        /// panel closes and the build row opens. The category is not started: <see cref="BuildMenuController.Choose"/>
        /// would start its placing tool and close the row, so the player picks the tile themselves.
        /// </summary>
        private void OpenBuildMenuFromExpansion(BuildCategory? category)
        {
            Expansion?.Close();
            ResortMenu?.Close();
            Statistics?.Close();
            OpenBuildMenu();
        }

        /// <summary>Open Statistics on an expanded requirement row: the Expansion panel closes and Statistics opens on <paramref name="tab"/>.</summary>
        private void OpenStatisticsFromExpansion(Mogul.UI.Hud.StatisticsTab tab)
        {
            Expansion?.Close();
            Session?.Tools.Active?.End();
            BuildMenu?.Close();
            ResortMenu?.Close();
            if (Statistics == null)
            {
                return;
            }

            Statistics.Open();
            Statistics.SelectTab(tab);
        }

        /// <summary>The HUD's answer to "is this screen point over the UI?" for camera input.</summary>
        public HudPointerQuery PointerQuery { get; private set; }

        /// <summary>The map overlays of this scene (game-ui-map-overlays): the service, its HUD control and its world labels.</summary>
        public Mogul.Simulation.Viewing.MapOverlayService Overlays { get; private set; }

        public MapOverlayControl OverlayControl { get; private set; }

        public OverlayLabelLayer OverlayLabels { get; private set; }

        public QueueTimesOverlay QueueTimes { get; private set; }

        public LockedAreaLabels LockedAreaLabels { get; private set; }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>The development snow controls (absent from release builds).</summary>
        public SnowDebugPanel SnowDebug { get; private set; }

        /// <summary>The development camera read-out (absent from release builds).</summary>
        public CameraDebugPanel CameraDebug { get; private set; }

        /// <summary>The development HUD controls: sample notifications and balance nudges (absent from release builds).</summary>
        public HudDebugPanel HudDebug { get; private set; }

        /// <summary>The development performance overlay, shown while the camera read-out is open (absent from release builds).</summary>
        public PerformanceOverlay PerformanceOverlay { get; private set; }
#endif

        private void Awake()
        {
            _document = GetComponent<UIDocument>();
            _app = AppRoot.Instance;
            _app.Ui.Attach(_document);
        }

        private void Start()
        {
            _app.Ui.Register(_document);
            Session = new HudSession(() => _game);
            Hud = new HudController(_document.rootVisualElement);
            Hud.Bind(Session);
            BuildMenu = new BuildMenuController(_document.rootVisualElement, Session.Tools);
            BuildToolRegistry.Publish(Session.Tools);
            Mogul.Simulation.Viewing.WorldSelectionHub.Blocked = () => Session.Tools.Active != null; // no selecting while building
            Popups = new HudPopups();
            Hud.Drawer.Popups = Popups;
            BuildMenu.Popups = Popups;
            Mogul.UI.Hud.ResearchLinks.OpenBuildMenu = OpenBuildMenu;
            SpeedControls = new SpeedControlsController(_document.rootVisualElement.Q("speed-controls"));
            ResortMenu = new ResortMenuController(_document.rootVisualElement, Popups);
            ResortSettings = new ResortSettingsPanel(_document.rootVisualElement, () => _game, () => _app.SaveCatalog.Slugs);
            ResortMenu.AddEntry(new ResortMenuEntry(ResortMenuController.SettingsId, "Settings", "hud-icon--settings", ResortSettings.Open));
            CameraControlsPanel = CameraControlsPanel.Attach(_document.rootVisualElement);
            PointerQuery = new HudPointerQuery(_document.rootVisualElement);
            PointerOverUi.Current = PointerQuery;
            CurrentGame.Changed += UseGame;
            UseGame(CurrentGame.Session);
            SetUpSaving();
            SetUpScenarioOutcome();
            LiftPasses = new LiftPassesPanel(_document.rootVisualElement, () => _game); // below Settings and Save
            SetUpDetails();
            WaitBadges = new LiftWaitBadges(_document.rootVisualElement, () => _game);
            ResortMenu.AddEntry(new ResortMenuEntry(LiftPassesPanel.EntryId, LiftPassesPanel.EntryLabel, LiftPassesPanel.IconClass, LiftPasses.Open));
            Mogul.UI.Hud.ResearchLinks.OpenParkingFee = OpenParkingFee;
            // Last, so it stays below Settings (resort-value-panel spec) without moving Save or Lift passes.
            ResortValue = new ResortValuePanel(_document.rootVisualElement, () => _game);
            Milestones = new Mogul.UI.Hud.MilestonesPanel(_document.rootVisualElement, () => _game);
            SetUpMilestones();
            WeatherPanel = new WeatherPanel(_document.rootVisualElement, () => _game, Popups);
            Hud.Weather.Clicked += WeatherPanel.Toggle;
            ResortMenu.AddEntry(new ResortMenuEntry(ResortValuePanel.EntryId, ResortValuePanel.EntryLabel, ResortValuePanel.IconClass, ResortValue.Open));
            // After Resort value (game-play-research-panel design §8).
            Research = new Mogul.UI.Hud.ResearchPanel(_document.rootVisualElement, () => _game);
            ResortMenu.AddEntry(new ResortMenuEntry(Mogul.UI.Hud.ResearchPanel.EntryId, Mogul.UI.Hud.ResearchPanel.EntryLabel,
                Mogul.UI.Hud.ResearchPanel.IconClass, Research.Open));
            Mogul.UI.Hud.ResearchLinks.OpenResearch = OpenResearch;
            // After Research (game-play-finance-panel design §5).
            Finance = new Mogul.UI.Hud.FinancePanel(_document.rootVisualElement, () => _game);
            ResortMenu.AddEntry(new ResortMenuEntry(Mogul.UI.Hud.FinancePanel.EntryId, Mogul.UI.Hud.FinancePanel.EntryLabel,
                Mogul.UI.Hud.FinancePanel.IconClass, Finance.Open));
            Bank = new Mogul.UI.Hud.BankPanel(_document.rootVisualElement, () => _game);
            Finance.OpenBank = OpenBank;
            Mogul.UI.Hud.ResearchLinks.OpenBank = OpenBank;
            // After Finances (game-play-statistics-panel design §6): the resort's history of visitors, satisfaction, lifts and slopes.
            Statistics = new Mogul.UI.Hud.StatisticsPanel(_document.rootVisualElement, () => _game);
            ResortMenu.AddEntry(new ResortMenuEntry(Mogul.UI.Hud.StatisticsPanel.EntryId, Mogul.UI.Hud.StatisticsPanel.EntryLabel,
                Mogul.UI.Hud.StatisticsPanel.IconClass, Statistics.Open));
            // After Finances (game-play-visitor-inspect): what the visitors in the resort say.
            VisitorFeed = new Mogul.UI.Hud.VisitorFeedPanel(_document.rootVisualElement, () => _game);
            ResortMenu.AddEntry(new ResortMenuEntry(Mogul.UI.Hud.VisitorFeedPanel.EntryId, Mogul.UI.Hud.VisitorFeedPanel.EntryLabel,
                Mogul.UI.Hud.VisitorFeedPanel.IconClass, VisitorFeed.Open));
            // After What visitors say (game-play-guest-reviews design §5): the reviews of the groups that left.
            GuestReviews = new Mogul.UI.Hud.GuestReviewsPanel(_document.rootVisualElement, () => _game);
            ResortMenu.AddEntry(new ResortMenuEntry(Mogul.UI.Hud.GuestReviewsPanel.EntryId, Mogul.UI.Hud.GuestReviewsPanel.EntryLabel,
                Mogul.UI.Hud.GuestReviewsPanel.IconClass, GuestReviews.Open));
            // Land: below Settings (game-play-area-unlocks design §8).
            Expansion = new Mogul.UI.Hud.ExpansionPanel(_document.rootVisualElement, () => _game);
            ResortMenu.AddEntry(new ResortMenuEntry(Mogul.UI.Hud.ExpansionPanel.EntryId, Mogul.UI.Hud.ExpansionPanel.EntryLabel,
                Mogul.UI.Hud.ExpansionPanel.IconClass, Expansion.Open), 1);
            // Staff: directly below Land (game-play-mechanic-pool design §4).
            Staff = new Mogul.UI.Hud.StaffPanel(_document.rootVisualElement.Q(Mogul.UI.Hud.StaffPanel.InstanceName), () => _game);
            ResortMenu.AddEntry(new ResortMenuEntry(Mogul.UI.Hud.StaffPanel.EntryId, Mogul.UI.Hud.StaffPanel.EntryLabel,
                Mogul.UI.Hud.StaffPanel.IconClass, Staff.Open), 2);
            Mogul.UI.Hud.ResearchLinks.OpenStaff = OpenStaff;
            ResortMenu.RefreshLevel();
            var safeArea = _document.rootVisualElement.Q("safe-area") ?? _document.rootVisualElement;
            LockMarker = new Mogul.UI.Hud.LandLockMarker(safeArea, () => _game, Expansion.Open);
            LockMarker.Button.SendToBack(); // under the HUD controls
            SetUpOverlays();
            Mogul.Simulation.Progression.ExpansionLinks.OpenPanel = Expansion.Open;
            Mogul.Simulation.Progression.ExpansionLinks.IsPanelOpen = () => Expansion.IsOpen;
            Expansion.OpenChanged += open => Mogul.Simulation.Progression.ExpansionLinks.RaisePanelOpenChanged(open);
            Expansion.ShowOnMapRequested += id => Mogul.Simulation.Progression.ExpansionLinks.RaiseShowOnMap(id);
            Expansion.Bought += id => Mogul.Simulation.Progression.ExpansionLinks.RaiseBought(id);
            Expansion.OpenBuildMenuRequested += OpenBuildMenuFromExpansion;
            Expansion.OpenStatisticsRequested += OpenStatisticsFromExpansion;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            var stack = DebugStack(_document.rootVisualElement.Q("safe-area"));
            CameraDebug = CameraDebugPanel.Attach(stack);
            // Top-left of the safe area, below the top bar; it follows the camera read-out (game-ui-performance-overlay design §1).
            PerformanceOverlay = PerformanceOverlay.Attach(stack.parent, Hud.TopBar);
            PerformanceOverlay.IsVisible = CameraDebug.IsOpen;
            CameraDebug.OpenChanged += open => PerformanceOverlay.IsVisible = open;
            SnowDebug = SnowDebugPanel.Attach(stack);
            HudDebug = HudDebugPanel.Attach(stack, Session, () => Time.timeSinceLevelLoadAsDouble, () => _game?.ResortValue.Night(), () => _game?.SpawnTestVisitors(),
                () => _game?.InjureRandomSkier());
#endif
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>The bottom-right row the development panels sit in, each a toggle with its panel above it.</summary>
        private static VisualElement DebugStack(VisualElement host)
        {
            var stack = new VisualElement { name = "debug-stack", pickingMode = PickingMode.Ignore };
            stack.style.position = Position.Absolute;
            stack.style.right = 24;
            stack.style.bottom = 24;
            stack.style.flexDirection = FlexDirection.Row;
            stack.style.alignItems = Align.FlexEnd;
            host.Add(stack);
            return stack;
        }
#endif

        private void Update()
        {
            Hud?.Tick(Time.unscaledTimeAsDouble);
            if (!IsAskingToLeave)
            {
                SpeedShortcuts.Tick(_game?.Speed, UnityEngine.InputSystem.Keyboard.current); // the game stays paused while Home asks
            }
            Details?.Tick();
            Follow?.Tick();
            WaitBadges?.Tick(Time.unscaledDeltaTime, Camera.main);
            OverlayControl?.Tick(Time.unscaledDeltaTime);
            OverlayLabels?.Tick(Time.unscaledDeltaTime, Camera.main);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            PerformanceOverlay?.Tick(Time.unscaledDeltaTime);
#endif
        }

        private void OnDestroy()
        {
            Mogul.UI.Details.StructureActions.Demolished -= CloseDetailsOnDemolish;
            CurrentGame.Changed -= UseGame;
            TearDownOverlays();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            PerformanceOverlay?.Dispose(); // stops the profiler recorders
#endif
            Follow?.Dispose();
            TearDownSaving();
            Mogul.Simulation.Viewing.WorldSelectionHub.Reset();
            UseMaintenanceNotifications(null);
            if (Mogul.UI.Hud.ResearchLinks.OpenBuildMenu == (System.Action)OpenBuildMenu)
            {
                Mogul.UI.Hud.ResearchLinks.OpenBuildMenu = null;
            }

            if (Mogul.UI.Hud.ResearchLinks.OpenStaff == (System.Action)OpenStaff)
            {
                Mogul.UI.Hud.ResearchLinks.OpenStaff = null;
            }

            if (Mogul.UI.Hud.ResearchLinks.OpenParkingFee == (System.Action)OpenParkingFee)
            {
                Mogul.UI.Hud.ResearchLinks.OpenParkingFee = null;
            }

            if (Mogul.UI.Hud.ResearchLinks.OpenBank == (System.Action)OpenBank)
            {
                Mogul.UI.Hud.ResearchLinks.OpenBank = null;
            }

            if (Mogul.UI.Hud.ResearchLinks.OpenResearch == (System.Action)OpenResearch)
            {
                Mogul.UI.Hud.ResearchLinks.OpenResearch = null;
            }

            if (Session != null && BuildToolRegistry.Current == Session.Tools)
            {
                BuildToolRegistry.Publish(null);
            }

            if (PointerQuery != null && PointerOverUi.Current == PointerQuery)
            {
                PointerOverUi.Current = null;
            }

            if (_app != null && _app.Ui != null)
            {
                _app.Ui.Unregister(_document);
            }
        }

        /// <summary>A new game starts as "New Resort", with its slug made unique among the saved resorts (resort-identity spec).</summary>
        private void UseGame(GameSession game)
        {
            if (game == null || game == _game)
            {
                return;
            }

            _game = game;
            Hud.UseClock(game.ClockView);
            SpeedControls?.Use(game);
            ResortMenu?.Use(game);
            Hud.Goals.Use(game.Milestones);
            UseMaintenanceNotifications(game);
            UseScenarioOutcome(game);
            Details?.Close();
            ResortValue?.Close();
            Milestones?.Close();
            WeatherPanel?.Close();
            Research?.Close();
            Finance?.Close();
            Statistics?.Close();
            Bank?.Close();
            VisitorFeed?.Close();
            GuestReviews?.Close();
            Follow?.Stop();
            Overlays?.Clear(); // a new or continued game starts with no overlay (map-overlays spec "The active overlay is not saved")
            if (SaveHub.PendingLoad == null) // a continued game gets its saved identity from the restore
            {
                // The name chosen on the New game screen, or "New Resort"; the slug made unique among the saved resorts.
                var name = Mogul.Simulation.Setup.GameSetupChoice.TakeResortName();
                var taken = _app.SaveCatalog.Slugs;
                game.SetResort(ResortName.Validate(name) == ResortNameIssue.Ok
                    ? new ResortIdentity(ResortName.Normalise(name), ResortSlug.MakeUnique(ResortSlug.From(ResortName.Normalise(name)), taken, null))
                    : ResortIdentity.NewGame(taken));
                game.UseWeatherSeed(Mogul.Simulation.Weather.WeatherService.NewSeed()); // a new game's own weather (game-play-weather design §2)
            }

            // The player's achievements: one evaluation now unlocks what a continued game already meets (game-play-achievements design §4).
            game.Achievements.Attach(_app?.Achievements);
        }

        /// <summary>
        /// The details panel: selecting a lift, apartment, hotel, chalet, guesthouse, hostel, venue or service building in the world opens its content (a garage gets the
        /// mechanics, other service buildings their vehicles).
        /// </summary>
        private void CloseDetailsOnDemolish(Mogul.Simulation.Structures.StructureRef _) => Details?.Close();

        private void SetUpDetails()
        {
            Details = new Mogul.UI.Details.DetailsPanel(_document.rootVisualElement);
            // A replacement preview belongs to the lift panel that showed it (lift-replacement): gone with the panel.
            Details.Opened += () => Mogul.UI.Details.LiftReplaceLinks.ShowPreview?.Invoke(null);
            Details.Closed += () => Mogul.UI.Details.LiftReplaceLinks.ShowPreview?.Invoke(null);
            // A confirmed demolition closes the panel (game-play-demolish-move-structures 7.3, "Panel closes").
            Mogul.UI.Details.StructureActions.Demolished += CloseDetailsOnDemolish;
            Details.Register(Mogul.Simulation.Viewing.SelectionKind.Lift, id => new Mogul.UI.Details.LiftDetailsContent(() => _game, id));
            Details.Register(Mogul.Simulation.Viewing.SelectionKind.Apartment, id => new Mogul.UI.Details.AccommodationDetailsContent(() => _game,
                new Mogul.Simulation.Structures.StructureRef(Mogul.Simulation.Structures.StructureKind.Apartment, id), Details.Confirm));
            Details.Register(Mogul.Simulation.Viewing.SelectionKind.Hotel, id => new Mogul.UI.Details.AccommodationDetailsContent(() => _game,
                new Mogul.Simulation.Structures.StructureRef(Mogul.Simulation.Structures.StructureKind.Hotel, id), Details.Confirm));
            Details.Register(Mogul.Simulation.Viewing.SelectionKind.Lodging, id => new Mogul.UI.Details.AccommodationDetailsContent(() => _game,
                new Mogul.Simulation.Structures.StructureRef(Mogul.Simulation.Structures.StructureKind.Lodging, id), Details.Confirm));
            Details.Register(Mogul.Simulation.Viewing.SelectionKind.Venue, id => new Mogul.UI.Details.FoodAndDrinkDetailsContent(() => _game, id));
            Details.Register(Mogul.Simulation.Viewing.SelectionKind.Retail, id =>
                _game?.Retail.Find(id) != null ? new Mogul.UI.Details.RetailDetailsContent(() => _game, id) : null);
            Details.Register(Mogul.Simulation.Viewing.SelectionKind.ServiceBuilding, id =>
            {
                var building = _game?.ServiceBuildings.Find(id);
                if (building == null)
                {
                    return null;
                }

                return building.Design.Kind == Mogul.Simulation.Services.ServiceBuildingKind.MaintenanceGarage
                    ? new Mogul.UI.Details.GarageDetailsContent(() => _game, id, Details.Confirm)
                    : building.Design.Kind == Mogul.Simulation.Services.ServiceBuildingKind.RescueStation
                        ? new Mogul.UI.Details.RescueStationDetailsContent(() => _game, id, Details.Confirm)
                        : building.Design.Kind == Mogul.Simulation.Services.ServiceBuildingKind.MedicalCentre
                            ? new Mogul.UI.Details.MedicalCentreDetailsContent(() => _game, id)
                            : new Mogul.UI.Details.ServiceBuildingDetailsContent(() => _game, id);
            });
            Details.Register(Mogul.Simulation.Viewing.SelectionKind.Slope, id =>
                _game?.SlopeNetwork.FindSlope(id) != null ? new Mogul.UI.Details.SlopeDetailsContent(() => _game, id) : null); // slope-details
            Details.Register(Mogul.Simulation.Viewing.SelectionKind.Amenity, id =>
                _game?.Amenities.Find(id) != null ? new Mogul.UI.Details.AmenityDetailsContent(() => _game, id) : null);
            Details.Register(Mogul.Simulation.Viewing.SelectionKind.SkiSchool, id =>
                _game?.SkiSchools.Find(id) != null ? new Mogul.UI.Details.SkiSchoolDetailsContent(() => _game, id, Details.Confirm) : null);
            Details.Register(Mogul.Simulation.Viewing.SelectionKind.ParkingLot, id =>
                _game?.ParkingLots.Find(id) != null ? new Mogul.UI.Details.ParkingLotDetailsContent(() => _game, id) : null); // game-play-parking-roads-shuttle 6.4
            Details.Register(Mogul.Simulation.Viewing.SelectionKind.BusStop, id =>
                _game?.Shuttle.FindStop(id) != null ? new Mogul.UI.Details.BusStopDetailsContent(() => _game, id) : null);
            Details.Register(Mogul.Simulation.Viewing.SelectionKind.ShuttleLine, id =>
                _game?.Shuttle.FindLine(id) != null ? new Mogul.UI.Details.ShuttleLineDetailsContent(() => _game, id, Details.Confirm) : null);
            Follow = new Mogul.UI.Hud.VisitorFollow(_document.rootVisualElement, () => _game, AnyPanelOpen);
            Details.Register(Mogul.Simulation.Viewing.SelectionKind.Visitor, id =>
                _game?.Visitors.Registry.Find(id) != null ? new Mogul.UI.Details.VisitorDetailsContent(() => _game, id, Follow) : null);
            Mogul.Simulation.Viewing.WorldSelectionHub.Selected += OnSelected;
        }

        /// <summary>
        /// The map overlays (game-ui-map-overlays design §1, §3, §5): the scene's <see cref="Mogul.Simulation.Viewing.MapOverlayService"/>
        /// (the presentation side registers the terrain tints), the label-only Queue times overlay, the world labels of
        /// snow depth, queue times and locked areas, and the Overlays button with its column and legend. The palettes follow
        /// the theme.
        /// </summary>
        private void SetUpOverlays()
        {
            Overlays = Mogul.Simulation.Viewing.MapOverlayService.Current;
            QueueTimes = new QueueTimesOverlay(() => _game, () => WaitBadges);
            Overlays.Register(QueueTimes);
            OverlayLabels = new OverlayLabelLayer(_document.rootVisualElement, () => _game, Overlays);
            OverlayLabels.AddSource(new SnowDepthLabels());
            OverlayLabels.AddSource(QueueTimes);
            LockedAreaLabels = new LockedAreaLabels(() => Expansion?.Open());
            OverlayLabels.AddSource(LockedAreaLabels);
            OverlayControl = new MapOverlayControl(_document.rootVisualElement, Overlays);
            if (_app?.Theme != null)
            {
                Overlays.Night = _app.Theme.Current == Mogul.UI.Settings.Theme.Night;
                _app.Theme.Changed += OnThemeChanged;
            }
        }

        private void OnThemeChanged(Mogul.UI.Settings.Theme theme)
        {
            if (Overlays != null)
            {
                Overlays.Night = theme == Mogul.UI.Settings.Theme.Night;
            }
        }

        private void TearDownOverlays()
        {
            if (_app?.Theme != null)
            {
                _app.Theme.Changed -= OnThemeChanged;
            }

            OverlayControl?.Dispose();
            OverlayLabels?.Dispose();
            if (Overlays != null)
            {
                Overlays.Unregister(QueueTimes?.Id);
                if (Mogul.Simulation.Viewing.MapOverlayService.HasCurrent && Mogul.Simulation.Viewing.MapOverlayService.Current == Overlays)
                {
                    Mogul.Simulation.Viewing.MapOverlayService.Reset();
                }
            }
        }

        /// <summary>Whether a panel or popup is open that Escape closes before it ends following a visitor.</summary>
        private bool AnyPanelOpen() =>
            (Details != null && Details.IsOpen) || (ResortValue != null && ResortValue.IsOpen) || (Finance != null && Finance.IsOpen) || (Statistics != null && Statistics.IsOpen) || (Bank != null && Bank.IsOpen) || (Research != null && Research.IsOpen)
            || (Expansion != null && Expansion.IsOpen) || (VisitorFeed != null && VisitorFeed.IsOpen)
            || (GuestReviews != null && GuestReviews.IsOpen) || (Milestones != null && Milestones.IsOpen) || (Popups != null && Popups.Current != Mogul.UI.Hud.HudPopup.None);

        private void OnSelected(Mogul.Simulation.Viewing.SelectionTarget target)
        {
            if (Details != null && !Details.ShowFor(target))
            {
                Details.Close();
            }
        }

        private void UseMaintenanceNotifications(GameSession game)
        {
            _stopMaintenanceNotifications?.Invoke();
            _stopMaintenanceNotifications = null;
            _stopVisitorNotifications?.Invoke();
            _stopVisitorNotifications = null;
            _stopResearchNotifications?.Invoke();
            _stopResearchNotifications = null;
            _stopUnlockNotifications?.Invoke();
            _stopUnlockNotifications = null;
            _stopMilestoneNotifications?.Invoke();
            _stopMilestoneNotifications = null;
            MaintenanceNotifications?.Dispose();
            MaintenanceNotifications = null;
            if (game == null || Hud == null)
            {
                return;
            }

            MaintenanceNotifications = new MaintenanceNotificationFeed(game.Maintenance, () => game.Calendar.GameSeconds, game);
            _stopMaintenanceNotifications = Hud.Notifications.Listen(MaintenanceNotifications);
            _stopVisitorNotifications = Hud.Notifications.Listen(game.Visitors); // refused prices and stuck visitors
            _stopResearchNotifications = Hud.Notifications.Listen(game.Research); // inventions and research short of money
            _stopUnlockNotifications = Hud.Notifications.Listen(game.Unlocks); // "<area> is ready to buy"
            var stopBank = Hud.Notifications.Listen(game.Bank); // debt warnings, rescue, bankruptcy warning and administration with Open Bank
            var stopListening = Hud.Notifications.Listen(game.Milestones); // "Milestone reached: …" with Claim
            var stopAchievements = Hud.Notifications.Listen(game.Achievements); // "Achievement unlocked: …" (game-play-achievements)
            var milestones = game.Milestones;
            System.Action refresh = Hud.Drawer.RefreshAction; // a reward claimed in the Goals panel hides Claim
            milestones.Changed += refresh;
            _stopMilestoneNotifications = () =>
            {
                stopListening();
                stopBank();
                stopAchievements();
                milestones.Changed -= refresh;
            };
        }
    }
}