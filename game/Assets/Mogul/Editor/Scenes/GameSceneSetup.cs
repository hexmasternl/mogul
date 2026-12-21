using System.IO;
using System.Linq;
using Mogul.Editor.Import;
using Mogul.Editor.Maps;
using Mogul.Presentation.Buildings;
using Mogul.Presentation.Session;
using Mogul.Presentation.Terrain;
using Mogul.Presentation.Viewing;
using Mogul.Presentation.Weather;
using Mogul.Simulation.Terrain;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Mogul.Editor.Scenes
{
    /// <summary>
    /// Mogul ▸ Set up Game scene world (design §12): gives <c>Game.unity</c> its <c>World</c> root with the base map
    /// loader, the afternoon sun, the gradient sky, the distance fog, the play area and the game camera (a Cinemachine
    /// Brain on <c>Main Camera</c> and the "Game Camera" rig, navigation design §14). Safe to run again: it updates
    /// what is there. Mogul ▸ Capture overview renders the overview pose to a PNG.
    /// </summary>
    public static class GameSceneSetup
    {
        public const string ScenePath = "Assets/Mogul/Content/Scenes/Game.unity";
        public const string SkyMaterialPath = ModelImport.MaterialsFolder + "MogulSky.mat";
        public const string FlakeMaterialPath = ModelImport.MaterialsFolder + "MogulSnowflake.mat";
        public const string FlakeTexturePath = "Assets/Mogul/Content/Textures/Snowflake.png";
        public const string WorldName = "World";

        /// <summary>The overview pose stands 300 m south of the map, at 1,450 m altitude (design §12).</summary>
        public static readonly Vector3 OverviewPosition = CameraOverview.Position;

        public const float OverviewFieldOfView = CameraOverview.FieldOfView;

        public const string GameCameraName = "Game Camera";
        public const string PlayAreaName = "Play area";

        /// <summary>The game camera's lens (navigation design §2).</summary>
        public const float GameFieldOfView = 50f;
        public const float GameNearClip = 0.5f;
        public const float GameFarClip = 12000f;

        // Day palette: horizon and fog in the `sky` token, a deeper zenith.
        private static readonly Color Horizon = new Color32(0x9c, 0xc8, 0xee, 0xff);
        private static readonly Color Zenith = new Color32(0x4a, 0x8a, 0xcc, 0xff);
        private static readonly Color BelowHorizon = new Color32(0xc6, 0xd8, 0xea, 0xff);
        private static readonly Color SunColour = new Color(1f, 0.94f, 0.84f);

        [MenuItem("Mogul/Set up Game scene world")]
        public static void SetUp()
        {
            var definition = AssetDatabase.LoadAssetAtPath<BaseMapDefinition>(BaseMapWriter.Folder + "BaseMap.asset");
            if (definition == null)
            {
                throw new FileNotFoundException("Generate the base map first (Mogul > Generate base terrain).");
            }

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var world = Find(scene, WorldName) ?? new GameObject(WorldName);

            var mapObject = Child(world.transform, "Base map");
            var loader = mapObject.GetComponent<BaseMapLoader>();
            if (loader == null)
            {
                loader = mapObject.AddComponent<BaseMapLoader>();
            }

            loader.Map = definition;
            loader.Catalogue = AssetDatabase.LoadAssetAtPath<MapCatalogue>(MapCatalogue.AssetPath);
            EditorUtility.SetDirty(loader);

            var weatherObject = Child(world.transform, "Weather");
            var presenter = weatherObject.GetComponent<SnowPresenter>();
            if (presenter == null)
            {
                presenter = weatherObject.AddComponent<SnowPresenter>();
            }

            var serialized = new SerializedObject(presenter);
            serialized.FindProperty("_flakeMaterial").objectReferenceValue = EnsureFlakeMaterial();
            serialized.ApplyModifiedPropertiesWithoutUndo();

            // Snow levels on apartments and other buildings (apartment design §5).
            if (!weatherObject.TryGetComponent<BuildingSnowPresenter>(out var buildingSnow))
            {
                buildingSnow = weatherObject.AddComponent<BuildingSnowPresenter>();
            }

            buildingSnow.Prefabs = AssetDatabase.LoadAssetAtPath<ApartmentPrefabSet>(
                "Assets/Mogul/Content/Prefabs/Buildings/Apartments/ApartmentPrefabSet.asset");
            buildingSnow.HotelKit = AssetDatabase.LoadAssetAtPath<Presentation.Buildings.Hotels.HotelKitSet>(Buildings.HotelContent.KitSetPath);
            EditorUtility.SetDirty(buildingSnow);

            // The simulation runner advances the game session (tow lifts design §5).
            var simulationObject = Child(world.transform, "Simulation");
            if (!simulationObject.TryGetComponent<SimulationRunner>(out var runner))
            {
                runner = simulationObject.AddComponent<SimulationRunner>();
            }

            runner.Loader = loader;
            EditorUtility.SetDirty(runner);

            // Saving (game-save-game design §6): the save service sits next to the runner.
            SetUpSaving(runner);

            // Tow lift views and cleared trees (tow lifts design §7).
            var liftsObject = Child(world.transform, "Lifts");
            if (!liftsObject.TryGetComponent<Presentation.Lifts.Tow.TowLiftPresenter>(out var lifts))
            {
                lifts = liftsObject.AddComponent<Presentation.Lifts.Tow.TowLiftPresenter>();
            }

            lifts.Runner = runner;
            lifts.Prefabs = AssetDatabase.LoadAssetAtPath<Presentation.Lifts.Tow.TowLiftPrefabSet>(Lifts.TowLiftPrefabBuilder.SetPath);
            EditorUtility.SetDirty(lifts);
            SetUpGondolas(liftsObject, runner);
            SetUpChairLifts(liftsObject, runner);
            SetUpCableCars(liftsObject, runner);

            // The Lifts build tool (tow lifts design §8), registered with the HUD's build menu at start.
            if (!liftsObject.TryGetComponent<Tools.Lifts.TowLiftBuildTool>(out var tool))
            {
                tool = liftsObject.AddComponent<Tools.Lifts.TowLiftBuildTool>();
            }

            ConfigureTowLiftTool(tool, runner);
            EditorUtility.SetDirty(tool);

            SetUpApartments(world.transform, runner);
            SetUpServices(world.transform, runner);
            SetUpSkiSchool(world.transform, runner);
            SetUpRetail(world.transform, runner);
            SetUpAmenities(world.transform, runner);
            SetUpFoodAndDrink(world.transform, runner);
            SetUpTerrainEditor(world.transform, runner);
            SetUpMaintenance(world.transform, runner);

            var sun = SetUpSun(scene, world.transform);
            SetUpCamera(scene, world.transform, loader);
            SetUpSkyAndFog(sun);
            SetUpDaylight(sun, runner);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[GameScene] World set up in " + ScenePath);
        }

        /// <summary>Adds the save service next to the simulation runner (safe to run again).</summary>
        public static Presentation.Saving.SaveService SetUpSaving(SimulationRunner runner)
        {
            if (!runner.TryGetComponent<Presentation.Saving.SaveService>(out var service))
            {
                service = runner.gameObject.AddComponent<Presentation.Saving.SaveService>();
            }

            service.Runner = runner;
            service.Rig = Object.FindAnyObjectByType<CameraRig>();
            EditorUtility.SetDirty(service);
            return service;
        }

        /// <summary>Batch mode: adds the save service to the saved Game scene without regenerating the rest.</summary>
        public static void AddSavingFromCommandLine()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            SetUpSaving(Object.FindAnyObjectByType<SimulationRunner>());
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[GameScene] Save service added to " + ScenePath);
        }

        /// <summary>The gondola views (game-play-gondola-lift task 3.3), next to the tow lift presenter on the Lifts object.</summary>
        public static void SetUpGondolas(GameObject liftsObject, SimulationRunner runner)
        {
            if (!liftsObject.TryGetComponent<Presentation.Lifts.Gondola.GondolaLiftPresenter>(out var gondolas))
            {
                gondolas = liftsObject.AddComponent<Presentation.Lifts.Gondola.GondolaLiftPresenter>();
            }

            gondolas.Runner = runner;
            gondolas.Info = AssetDatabase.LoadAssetAtPath<Presentation.Lifts.Gondola.GondolaLiftModelInfo>(Lifts.GondolaLiftPrefabBuilder.InfoPath);
            EditorUtility.SetDirty(gondolas);
        }

        /// <summary>The chairlift views of both families (game-play-chairlift-build-and-lift-picker), on the Lifts object.</summary>
        public static void SetUpChairLifts(GameObject liftsObject, SimulationRunner runner)
        {
            if (!liftsObject.TryGetComponent<Presentation.Lifts.Chair.ChairLiftPresenter>(out var chairs))
            {
                chairs = liftsObject.AddComponent<Presentation.Lifts.Chair.ChairLiftPresenter>();
            }

            chairs.Runner = runner;
            chairs.ChairInfo = AssetDatabase.LoadAssetAtPath<Presentation.Lifts.Chair.ChairLiftModelInfo>(Lifts.ChairLiftPrefabBuilder.InfoPath);
            chairs.DetachableInfo = AssetDatabase.LoadAssetAtPath<Presentation.Lifts.Detachable.DetachableLiftModelInfo>(Lifts.DetachableLiftPrefabBuilder.InfoPath);
            EditorUtility.SetDirty(chairs);
        }

        /// <summary>Batch mode: adds the chairlift presenter to the saved Game scene without regenerating the rest.</summary>
        public static void AddChairLiftsFromCommandLine()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var presenter = Object.FindAnyObjectByType<Presentation.Lifts.Tow.TowLiftPresenter>();
            SetUpChairLifts(presenter.gameObject, Object.FindAnyObjectByType<SimulationRunner>());
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Batch mode: adds the gondola presenter to the saved Game scene without regenerating the rest.</summary>
        public static void AddGondolasFromCommandLine()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var presenter = Object.FindAnyObjectByType<Presentation.Lifts.Tow.TowLiftPresenter>();
            SetUpGondolas(presenter.gameObject, Object.FindAnyObjectByType<SimulationRunner>());
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[GameScene] Gondolas added to " + ScenePath);
        }

        /// <summary>The cable car views (game-play-cable-car task 6.1), next to the tow lift presenter on the Lifts object.</summary>
        public static void SetUpCableCars(GameObject liftsObject, SimulationRunner runner)
        {
            if (!liftsObject.TryGetComponent<Presentation.Lifts.CableCar.CableCarPresenter>(out var cars))
            {
                cars = liftsObject.AddComponent<Presentation.Lifts.CableCar.CableCarPresenter>();
            }

            cars.Runner = runner;
            cars.Info = AssetDatabase.LoadAssetAtPath<Presentation.Lifts.CableCar.CableCarModelInfo>(Lifts.CableCarPrefabBuilder.InfoPath);
            EditorUtility.SetDirty(cars);
        }

        /// <summary>Batch mode: adds the cable car presenter to the saved Game scene without regenerating the rest.</summary>
        public static void AddCableCarsFromCommandLine()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var presenter = Object.FindAnyObjectByType<Presentation.Lifts.Tow.TowLiftPresenter>();
            SetUpCableCars(presenter.gameObject, Object.FindAnyObjectByType<SimulationRunner>());
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[GameScene] Cable cars added to " + ScenePath);
        }

        /// <summary>The default daylight palettes (game-hud-time-of-day task 3.1); an existing asset keeps its tuned values.</summary>
        [MenuItem("Mogul/Create daylight settings")]
        public static Presentation.Lighting.DaylightSettings EnsureDaylightSettings()
        {
            var path = Presentation.Lighting.DaylightSettings.AssetPath;
            var asset = AssetDatabase.LoadAssetAtPath<Presentation.Lighting.DaylightSettings>(path);
            if (asset != null)
            {
                return asset;
            }

            asset = ScriptableObject.CreateInstance<Presentation.Lighting.DaylightSettings>();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssets();
            Debug.Log("[GameScene] Created " + path);
            return asset;
        }

        /// <summary>
        /// Adds the daylight presenter (game-hud-time-of-day design §6) next to the sun, wired to the runner, the
        /// <c>Sun</c> light and the default settings (safe to run again).
        /// </summary>
        public static Presentation.Lighting.DaylightPresenter SetUpDaylight(Light sun, SimulationRunner runner)
        {
            if (!sun.TryGetComponent<Presentation.Lighting.DaylightPresenter>(out var presenter))
            {
                presenter = sun.gameObject.AddComponent<Presentation.Lighting.DaylightPresenter>();
            }

            presenter.Sun = sun;
            presenter.Runner = runner;
            presenter.Settings = EnsureDaylightSettings();
            EditorUtility.SetDirty(presenter);
            SetUpNightLights(presenter);
            return presenter;
        }

        /// <summary>The default night-light tuning (game-play-building-night-lights task 1.2); an existing asset keeps its values.</summary>
        public static Presentation.Lighting.NightLightSettings EnsureNightLightSettings()
        {
            var path = Presentation.Lighting.NightLightSettings.AssetPath;
            var asset = AssetDatabase.LoadAssetAtPath<Presentation.Lighting.NightLightSettings>(path);
            if (asset != null)
            {
                return asset;
            }

            asset = ScriptableObject.CreateInstance<Presentation.Lighting.NightLightSettings>();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssets();
            Debug.Log("[GameScene] Created " + path);
            return asset;
        }

        /// <summary>
        /// Adds the night-light presenter (game-play-building-night-lights design D4) next to the daylight presenter,
        /// so it runs right after it (safe to run again).
        /// </summary>
        public static Presentation.Lighting.NightLightPresenter SetUpNightLights(Presentation.Lighting.DaylightPresenter daylight)
        {
            if (!daylight.TryGetComponent<Presentation.Lighting.NightLightPresenter>(out var presenter))
            {
                presenter = daylight.gameObject.AddComponent<Presentation.Lighting.NightLightPresenter>();
            }

            presenter.Daylight = daylight;
            presenter.Settings = EnsureNightLightSettings();
            EditorUtility.SetDirty(presenter);
            return presenter;
        }

        /// <summary>Batch mode: adds the night-light presenter to the saved Game scene without regenerating the rest.</summary>
        public static void AddNightLightsFromCommandLine()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var daylight = Object.FindAnyObjectByType<Presentation.Lighting.DaylightPresenter>();
            SetUpNightLights(daylight);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[GameScene] Night-light presenter added to " + ScenePath);
        }

        /// <summary>Batch mode: adds the daylight presenter to the saved Game scene without regenerating the rest.</summary>
        public static void AddDaylightFromCommandLine()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var sun = Find(scene, "Sun").GetComponent<Light>();
            SetUpDaylight(sun, Object.FindAnyObjectByType<SimulationRunner>());
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[GameScene] Daylight presenter added to " + ScenePath);
        }

        public const string TowLiftPickerPath ="Assets/Mogul/UI/Build/TowLift/TowLiftTypePicker.uxml";
        public const string BuildStepBarPath = "Assets/Mogul/UI/Build/BuildStepBar.uxml";

        /// <summary>Points the tow lift build tool at its UI, prefabs and runner.</summary>
        public static void ConfigureTowLiftTool(Tools.Lifts.TowLiftBuildTool tool, SimulationRunner runner)
        {
            tool.Runner = runner;
            tool.Prefabs = AssetDatabase.LoadAssetAtPath<Presentation.Lifts.Tow.TowLiftPrefabSet>(Lifts.TowLiftPrefabBuilder.SetPath);
            tool.PickerAsset = AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.VisualTreeAsset>(TowLiftPickerPath);
            tool.StepBarAsset = AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.VisualTreeAsset>(BuildStepBarPath);
        }

        public const string ApartmentPickerPath = "Assets/Mogul/UI/Build/Apartment/ApartmentDesignPicker.uxml";
        public const string ApartmentPrefabSetPath = "Assets/Mogul/Content/Prefabs/Buildings/Apartments/ApartmentPrefabSet.asset";
        public const string BuildingsName = "Buildings";

        /// <summary>
        /// The built apartments (ApartmentPresenter) and the apartment build tool, registered with the HUD's build menu
        /// as its Accommodation tool (game-play-build-appartments task 5.3), on a "Buildings" object under the world.
        /// </summary>
        public static void SetUpApartments(Transform world, SimulationRunner runner)
        {
            var buildings = Child(world, BuildingsName);
            if (!buildings.TryGetComponent<Presentation.Buildings.ApartmentPresenter>(out var presenter))
            {
                presenter = buildings.AddComponent<Presentation.Buildings.ApartmentPresenter>();
            }

            presenter.Runner = runner;
            presenter.Prefabs = AssetDatabase.LoadAssetAtPath<ApartmentPrefabSet>(ApartmentPrefabSetPath);
            EditorUtility.SetDirty(presenter);

            // Chalets, guesthouses and hostels (game-play-chalets-guesthouses-hostels task 3.4).
            if (!buildings.TryGetComponent<Presentation.Buildings.Lodging.LodgingPresenter>(out var lodging))
            {
                lodging = buildings.AddComponent<Presentation.Buildings.Lodging.LodgingPresenter>();
            }

            lodging.Runner = runner;
            lodging.Prefabs = AssetDatabase.LoadAssetAtPath<Presentation.Buildings.Lodging.LodgingPrefabSet>(Buildings.LodgingPrefabBuilder.SetPath);
            EditorUtility.SetDirty(lodging);

            // Built hotels (game-play-hotel-build-tool design D5).
            if (!buildings.TryGetComponent<Presentation.Buildings.Hotels.HotelPresenter>(out var hotels))
            {
                hotels = buildings.AddComponent<Presentation.Buildings.Hotels.HotelPresenter>();
            }

            hotels.Runner = runner;
            hotels.Kit = AssetDatabase.LoadAssetAtPath<Presentation.Buildings.Hotels.HotelKitSet>(Buildings.HotelContent.KitSetPath);
            EditorUtility.SetDirty(hotels);

            if (!buildings.TryGetComponent<Tools.Buildings.ApartmentBuildTool>(out var tool))
            {
                tool = buildings.AddComponent<Tools.Buildings.ApartmentBuildTool>();
            }

            tool.Runner = runner;
            tool.Prefabs = presenter.Prefabs;
            tool.LodgingPrefabs = lodging.Prefabs;
            tool.HotelKit = hotels.Kit;
            tool.Marker = AssetDatabase.LoadAssetAtPath<Presentation.Lifts.Tow.TowLiftPrefabSet>(Lifts.TowLiftPrefabBuilder.SetPath).Marker;
            tool.PickerAsset = AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.VisualTreeAsset>(ApartmentPickerPath);
            tool.StepBarAsset = AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.VisualTreeAsset>(BuildStepBarPath);
            EditorUtility.SetDirty(tool);
        }

        /// <summary>Batch mode: adds the apartment presenter and tool to the saved Game scene without regenerating the rest.</summary>
        public static void AddApartmentsFromCommandLine()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var world = scene.GetRootGameObjects().First(g => g.name == WorldName);
            var runner = Object.FindAnyObjectByType<SimulationRunner>();
            SetUpApartments(world.transform, runner);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[GameScene] Apartments added to " + ScenePath);
        }

        public const string ServicePickerPath = "Assets/Mogul/UI/Build/Services/ServicePicker.uxml";
        public const string ServicePrefabSetPath = "Assets/Mogul/Content/Prefabs/Buildings/Services/ServiceBuildingPrefabSet.asset";
        public const string ServiceBuildingsName = "Service buildings";

        /// <summary>
        /// The built service buildings with their vehicles (ServiceBuildingPresenter) and the one Services build tool,
        /// registered with the HUD's build menu as its Services tool (game-play-build-service-buildings task 5.5), on a
        /// "Service buildings" object under the world.
        /// </summary>
        public static void SetUpServices(Transform world, SimulationRunner runner)
        {
            var services = Child(world, ServiceBuildingsName);
            if (!services.TryGetComponent<Presentation.Buildings.Services.ServiceBuildingPresenter>(out var presenter))
            {
                presenter = services.AddComponent<Presentation.Buildings.Services.ServiceBuildingPresenter>();
            }

            presenter.Runner = runner;
            presenter.Prefabs = AssetDatabase.LoadAssetAtPath<Presentation.Buildings.Services.ServiceBuildingPrefabSet>(ServicePrefabSetPath);
            EditorUtility.SetDirty(presenter);

            if (!services.TryGetComponent<Tools.Services.ServiceBuildTool>(out var tool))
            {
                tool = services.AddComponent<Tools.Services.ServiceBuildTool>();
            }

            tool.Runner = runner;
            tool.Prefabs = presenter.Prefabs;
            tool.Marker = AssetDatabase.LoadAssetAtPath<Presentation.Lifts.Tow.TowLiftPrefabSet>(Lifts.TowLiftPrefabBuilder.SetPath).Marker;
            tool.PickerAsset = AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.VisualTreeAsset>(ServicePickerPath);
            tool.StepBarAsset = AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.VisualTreeAsset>(BuildStepBarPath);
            EditorUtility.SetDirty(tool);
        }

        public const string MaintenanceName = "Maintenance";

        /// <summary>
        /// Selection and lift maintenance (game-play-lift-maintenance task 6.1): world selection by tap, the lift pick
        /// colliders and the mechanic views, on a "Maintenance" object under the world.
        /// </summary>
        public static void SetUpMaintenance(Transform world, SimulationRunner runner)
        {
            var root = Child(world, MaintenanceName);
            if (!root.TryGetComponent<Presentation.Selection.WorldSelection>(out _))
            {
                root.AddComponent<Presentation.Selection.WorldSelection>();
            }

            if (!root.TryGetComponent<Presentation.Selection.LiftSelectionPresenter>(out var picks))
            {
                picks = root.AddComponent<Presentation.Selection.LiftSelectionPresenter>();
            }

            picks.Runner = runner;
            EditorUtility.SetDirty(picks);

            if (!root.TryGetComponent<Presentation.Maintenance.MechanicPresenter>(out var mechanics))
            {
                mechanics = root.AddComponent<Presentation.Maintenance.MechanicPresenter>();
            }

            mechanics.Runner = runner;
            var services = AssetDatabase.LoadAssetAtPath<Presentation.Buildings.Services.ServiceBuildingPrefabSet>(ServicePrefabSetPath);
            mechanics.Vehicles = services != null ? services.Vehicles : null;
            EditorUtility.SetDirty(mechanics);
        }

        /// <summary>Batch mode: adds selection and maintenance to the saved Game scene without regenerating the rest.</summary>
        public static void AddMaintenanceFromCommandLine()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var world = scene.GetRootGameObjects().First(g => g.name == WorldName);
            SetUpMaintenance(world.transform, Object.FindAnyObjectByType<SimulationRunner>());
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[GameScene] Maintenance added to " + ScenePath);
        }

        /// <summary>Batch mode: adds the service building presenter and tool to the saved Game scene without regenerating the rest.</summary>
        public static void AddServicesFromCommandLine()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var world = scene.GetRootGameObjects().First(g => g.name == WorldName);
            SetUpServices(world.transform, Object.FindAnyObjectByType<SimulationRunner>());
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[GameScene] Service buildings added to " + ScenePath);
        }


        public const string SkiSchoolPrefabSetPath = "Assets/Mogul/Content/Prefabs/Services/SkiSchool/SkiSchoolPrefabSet.asset";
        public const string SkiSchoolName = "Ski school";

        /// <summary>
        /// The built ski gardens and schools (SkiSchoolPresenter), their instructors (SkiInstructorPresenter) and the
        /// ski garden / ski school placement mode added to the one Services build tool (assets-ski-school task 5.4), on a
        /// "Ski school" object under the world. Call after <see cref="SetUpServices"/>.
        /// </summary>
        public static void SetUpSkiSchool(Transform world, SimulationRunner runner)
        {
            var root = Child(world, SkiSchoolName);
            var prefabs = AssetDatabase.LoadAssetAtPath<Presentation.Buildings.Services.SkiSchoolPrefabSet>(SkiSchoolPrefabSetPath);
            if (!root.TryGetComponent<Presentation.Buildings.Services.SkiSchoolPresenter>(out var presenter))
            {
                presenter = root.AddComponent<Presentation.Buildings.Services.SkiSchoolPresenter>();
            }

            presenter.Runner = runner;
            presenter.Prefabs = prefabs;
            EditorUtility.SetDirty(presenter);

            if (!root.TryGetComponent<Presentation.Buildings.Services.SkiInstructorPresenter>(out var instructors))
            {
                instructors = root.AddComponent<Presentation.Buildings.Services.SkiInstructorPresenter>();
            }

            instructors.Runner = runner;
            EditorUtility.SetDirty(instructors);

            if (!root.TryGetComponent<Tools.Services.SkiSchoolBuildMode>(out var mode))
            {
                mode = root.AddComponent<Tools.Services.SkiSchoolBuildMode>();
            }

            mode.Runner = runner;
            mode.Prefabs = prefabs;
            mode.Tool = world.Find(ServiceBuildingsName).GetComponent<Tools.Services.ServiceBuildTool>();
            mode.StepBarAsset = AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.VisualTreeAsset>(BuildStepBarPath);
            EditorUtility.SetDirty(mode);
        }

        /// <summary>Batch mode: adds the ski school presenters and placement mode to the saved Game scene without regenerating the rest.</summary>
        public static void AddSkiSchoolFromCommandLine()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var world = scene.GetRootGameObjects().First(g => g.name == WorldName);
            SetUpSkiSchool(world.transform, Object.FindAnyObjectByType<SimulationRunner>());
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[GameScene] Ski school added to " + ScenePath);
        }

        public const string RetailName = "Retail";

        /// <summary>
        /// The built ski rentals and sports shops (RetailPresenter) and the retail placement mode added to the one
        /// Services build tool (game-play-ski-rental-and-shop task 3.1), on a "Retail" object under the world. Call after
        /// <see cref="SetUpServices"/> and <see cref="SetUpSkiSchool"/> so the retail cards follow the ski school's.
        /// </summary>
        public static void SetUpRetail(Transform world, SimulationRunner runner)
        {
            var root = Child(world, RetailName);
            if (!root.TryGetComponent<Presentation.Buildings.Services.RetailPresenter>(out var presenter))
            {
                presenter = root.AddComponent<Presentation.Buildings.Services.RetailPresenter>();
            }

            presenter.Runner = runner;
            presenter.Prefabs = AssetDatabase.LoadAssetAtPath<Presentation.Buildings.Services.RetailPrefabSet>(Buildings.RetailPrefabBuilder.SetPath);
            EditorUtility.SetDirty(presenter);

            if (!root.TryGetComponent<Tools.Services.RetailBuildMode>(out var mode))
            {
                mode = root.AddComponent<Tools.Services.RetailBuildMode>();
            }

            mode.Runner = runner;
            mode.Tool = world.Find(ServiceBuildingsName).GetComponent<Tools.Services.ServiceBuildTool>();
            mode.StepBarAsset = AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.VisualTreeAsset>(BuildStepBarPath);
            EditorUtility.SetDirty(mode);
        }

        public const string AmenitiesName = "Amenities";

        /// <summary>
        /// The built amenities (AmenityPresenter) and the amenity placement mode added to the one Services build tool
        /// (game-play-guest-amenities task 3.1), on an "Amenities" object under the world. Call after <see cref="SetUpRetail"/>
        /// so the amenity cards follow the retail cards.
        /// </summary>
        public static void SetUpAmenities(Transform world, SimulationRunner runner)
        {
            var root = Child(world, AmenitiesName);
            if (!root.TryGetComponent<Presentation.Buildings.Services.AmenityPresenter>(out var presenter))
            {
                presenter = root.AddComponent<Presentation.Buildings.Services.AmenityPresenter>();
            }

            presenter.Runner = runner;
            presenter.Prefabs = AssetDatabase.LoadAssetAtPath<Presentation.Buildings.Services.AmenityPrefabSet>(Buildings.AmenityPrefabBuilder.SetPath);
            EditorUtility.SetDirty(presenter);

            if (!root.TryGetComponent<Tools.Services.AmenityBuildMode>(out var mode))
            {
                mode = root.AddComponent<Tools.Services.AmenityBuildMode>();
            }

            mode.Runner = runner;
            mode.Tool = world.Find(ServiceBuildingsName).GetComponent<Tools.Services.ServiceBuildTool>();
            mode.StepBarAsset = AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.VisualTreeAsset>(BuildStepBarPath);
            EditorUtility.SetDirty(mode);
        }

        public const string FoodAndDrinkName = "Food and drink";
        public const string VenuePickerPath = "Assets/Mogul/UI/Build/FoodAndDrink/VenuePicker.uxml";

        /// <summary>
        /// The built venues (VenuePresenter) and the Food &amp; drink build tool (game-play-food-drink-catalogue-expansion
        /// task 3.2), on a "Food and drink" object under the world.
        /// </summary>
        public static void SetUpFoodAndDrink(Transform world, SimulationRunner runner)
        {
            var root = Child(world, FoodAndDrinkName);
            if (!root.TryGetComponent<Presentation.Buildings.FoodAndDrink.VenuePresenter>(out var presenter))
            {
                presenter = root.AddComponent<Presentation.Buildings.FoodAndDrink.VenuePresenter>();
            }

            presenter.Runner = runner;
            presenter.Prefabs = AssetDatabase.LoadAssetAtPath<Presentation.Buildings.FoodAndDrink.VenuePrefabSet>(Buildings.VenuePrefabBuilder.PrefabSetPath);
            EditorUtility.SetDirty(presenter);

            if (!root.TryGetComponent<Tools.FoodAndDrink.VenueBuildTool>(out var tool))
            {
                tool = root.AddComponent<Tools.FoodAndDrink.VenueBuildTool>();
            }

            tool.Runner = runner;
            tool.Prefabs = presenter.Prefabs;
            tool.Marker = AssetDatabase.LoadAssetAtPath<Presentation.Lifts.Tow.TowLiftPrefabSet>(Lifts.TowLiftPrefabBuilder.SetPath).Marker;
            tool.PickerAsset = AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.VisualTreeAsset>(VenuePickerPath);
            tool.StepBarAsset = AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.VisualTreeAsset>(BuildStepBarPath);
            EditorUtility.SetDirty(tool);
        }

        /// <summary>Batch mode: adds the venue presenter and the Food &amp; drink tool to the saved Game scene without regenerating the rest.</summary>
        public static void AddFoodAndDrinkFromCommandLine()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var world = scene.GetRootGameObjects().First(g => g.name == WorldName);
            SetUpFoodAndDrink(world.transform, Object.FindAnyObjectByType<SimulationRunner>());
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[GameScene] Food and drink added to " + ScenePath);
        }

        /// <summary>Batch mode: adds the amenity presenter and placement mode to the saved Game scene without regenerating the rest.</summary>
        public static void AddAmenitiesFromCommandLine()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var world = scene.GetRootGameObjects().First(g => g.name == WorldName);
            SetUpAmenities(world.transform, Object.FindAnyObjectByType<SimulationRunner>());
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[GameScene] Amenities added to " + ScenePath);
        }

        /// <summary>Batch mode: adds the retail presenter and placement mode to the saved Game scene without regenerating the rest.</summary>
        public static void AddRetailFromCommandLine()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var world = scene.GetRootGameObjects().First(g => g.name == WorldName);
            SetUpRetail(world.transform, Object.FindAnyObjectByType<SimulationRunner>());
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[GameScene] Retail added to " + ScenePath);
        }

        public const string TerrainEditsName = "Terrain edits";

        /// <summary>
        /// The terrain editor (game-play-terrain-editor): TerrainEditPresenter draws edits into the tiles and clears cover,
        /// on a "Terrain edits" object under the world.
        /// </summary>
        public static void SetUpTerrainEditor(Transform world, SimulationRunner runner)
        {
            var edits = Child(world, TerrainEditsName);
            if (!edits.TryGetComponent<TerrainEditPresenter>(out var presenter))
            {
                presenter = edits.AddComponent<TerrainEditPresenter>();
            }

            presenter.Runner = runner;
            EditorUtility.SetDirty(presenter);

            if (!edits.TryGetComponent<Tools.Terrain.TerrainEditorTool>(out var tool))
            {
                tool = edits.AddComponent<Tools.Terrain.TerrainEditorTool>();
            }

            tool.Runner = runner;
            tool.Marker = Lifts.TowLiftPrefabBuilder.EnsureMarkerMaterial();
            tool.Graded = EnsureGradedMaterial();
            tool.SlopeSnow = AssetDatabase.LoadAssetAtPath<Material>(SlopeSnowMaterialPath);
            tool.PanelAsset = AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.VisualTreeAsset>(TerrainEditorPanelPath);
            tool.StepBarAsset = AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.VisualTreeAsset>(BuildStepBarPath);
            EditorUtility.SetDirty(tool);
        }

        public const string TerrainEditorPanelPath = "Assets/Mogul/UI/Build/Terrain/TerrainEditorPanel.uxml";

        public const string GradedMaterialPath = ModelImport.MaterialsFolder + "MogulGraded.mat";

        /// <summary>The built slopes' snow material (game-play-slope-snow-markers), in Resources so the view can load it too.</summary>
        public const string SlopeSnowMaterialPath = "Assets/Mogul/Content/Resources/" + Mogul.Presentation.Slopes.SlopeNetworkView.SlopeSnowResource + ".mat";

        /// <summary>
        /// The flatten preview's material (design §4): URP Unlit, transparent with alpha blending and no depth write;
        /// the preview sets its colour.
        /// </summary>
        public static Material EnsureGradedMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(GradedMaterialPath);
            if (material != null)
            {
                return material;
            }

            material = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "MogulGraded" };
            material.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0.45f));
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            material.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_Cull", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            material.enableInstancing = true;
            AssetDatabase.CreateAsset(material, GradedMaterialPath);
            return material;
        }

        /// <summary>Batch mode: adds the terrain editor objects to the saved Game scene without regenerating the rest.</summary>
        public static void AddTerrainEditorFromCommandLine()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var world = scene.GetRootGameObjects().First(g => g.name == WorldName);
            SetUpTerrainEditor(world.transform, Object.FindAnyObjectByType<SimulationRunner>());
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[GameScene] Terrain editor added to " + ScenePath);
        }

        /// <summary>Batch mode: set up the scene, then capture the overview.</summary>
        public static void SetUpFromCommandLine()
        {
            SetUp();
            CaptureOverview();
        }

        [MenuItem("Mogul/Capture overview")]
        public static void CaptureOverview() => Capture(Path.Combine("..", "Builds", "TestResults", "overview.png"), 1920, 1080, 0f);

        [MenuItem("Mogul/Capture overview after 10 cm of snow")]
        public static void CaptureSnowedOverview() => Capture(Path.Combine("..", "Builds", "TestResults", "overview-10cm.png"), 1920, 1080, 10f);

        /// <summary>Renders the Game scene's camera at the overview pose, with the base map loaded, to a PNG.</summary>
        public static void Capture(string path, int width, int height, float newSnowCm)
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var loader = Object.FindAnyObjectByType<BaseMapLoader>();
            var camera = Find(scene, "Main Camera").GetComponent<Camera>();
            loader.Load();

            // The overview pose through the game camera, with Ignore limits on (navigation design §14). The Brain does
            // not run inside this call, so the output camera takes the rig's pose and lens directly.
            var rig = Object.FindAnyObjectByType<CameraRig>();
            CameraOverview.Apply(rig, loader.Heights, loader.Profile);
            camera.transform.SetPositionAndRotation(rig.VirtualCamera.transform.position, rig.VirtualCamera.transform.rotation);
            camera.fieldOfView = rig.VirtualCamera.Lens.FieldOfView;
            Mogul.Presentation.Weather.SnowGlobals.SetNewSnow(newSnowCm);
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            try
            {
                camera.targetTexture = target;
                loader.Trees.Submit(camera);
                camera.Render();
                RenderTexture.active = target;
                var image = new Texture2D(width, height, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                image.Apply();
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
                File.WriteAllBytes(path, image.EncodeToPNG());
                Object.DestroyImmediate(image);
                Debug.Log($"[GameScene] Overview captured to {Path.GetFullPath(path)}; map loaded in {loader.LoadSeconds:F2} s");
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = null;
                Object.DestroyImmediate(target);
                // Throw the loaded map away again: reopen the scene from disk.
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }
        }

        /// <summary>A soft white dot on URP's unlit particle shader, alpha blended.</summary>
        public static Material EnsureFlakeMaterial()
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(FlakeTexturePath);
            if (texture == null)
            {
                const int size = 32;
                var dot = new Texture2D(size, size, TextureFormat.RGBA32, false);
                for (var y = 0; y < size; y++)
                {
                    for (var x = 0; x < size; x++)
                    {
                        var d = new Vector2(x + 0.5f - size * 0.5f, y + 0.5f - size * 0.5f).magnitude / (size * 0.5f);
                        var a = Mathf.Clamp01(1f - Mathf.SmoothStep(0.35f, 1f, d));
                        dot.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                    }
                }

                Directory.CreateDirectory(Path.GetDirectoryName(FlakeTexturePath));
                File.WriteAllBytes(FlakeTexturePath, dot.EncodeToPNG());
                Object.DestroyImmediate(dot);
                AssetDatabase.ImportAsset(FlakeTexturePath);
                var importer = (TextureImporter)AssetImporter.GetAtPath(FlakeTexturePath);
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
                texture = AssetDatabase.LoadAssetAtPath<Texture2D>(FlakeTexturePath);
            }

            var material = AssetDatabase.LoadAssetAtPath<Material>(FlakeMaterialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) { name = "MogulSnowflake" };
                AssetDatabase.CreateAsset(material, FlakeMaterialPath);
            }

            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Surface", 1f); // transparent
            material.SetFloat("_Blend", 0f);   // alpha
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)RenderQueue.Transparent;
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Light SetUpSun(Scene scene, Transform world)
        {
            var go = Find(scene, "Sun") ?? new GameObject("Sun", typeof(Light));
            go.transform.SetParent(world, false);
            // From the south-west at 25° elevation: the light travels north-east and down.
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(25f, 45f, 0f));
            var light = go.GetComponent<Light>();
            light.type = LightType.Directional;
            light.color = SunColour;
            light.useColorTemperature = false;
            light.intensity = 1.6f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.85f;
            EditorUtility.SetDirty(light);
            return light;
        }

        private static void SetUpCamera(Scene scene, Transform world, BaseMapLoader loader)
        {
            // The output camera: the Brain renders whatever Cinemachine camera is live.
            var go = Find(scene, "Main Camera");
            if (go == null)
            {
                go = new GameObject("Main Camera", typeof(Camera)) { tag = "MainCamera" };
            }

            go.transform.SetParent(world, false);
            var camera = go.GetComponent<Camera>();
            camera.fieldOfView = GameFieldOfView;
            camera.nearClipPlane = GameNearClip;
            camera.farClipPlane = GameFarClip;
            camera.clearFlags = CameraClearFlags.Skybox;
            if (!go.TryGetComponent<CinemachineBrain>(out var brain))
            {
                brain = go.AddComponent<CinemachineBrain>();
            }

            EditorUtility.SetDirty(camera);
            EditorUtility.SetDirty(brain);

            // The play area of the running game (navigation design §11).
            var areaObject = Child(world, PlayAreaName);
            if (!areaObject.TryGetComponent<PlayAreaHost>(out var host))
            {
                host = areaObject.AddComponent<PlayAreaHost>();
            }

            host.Settings = Viewing.CameraContent.EnsurePlayAreaSettings();
            host.UnlockSettings = AssetDatabase.LoadAssetAtPath<Mogul.Presentation.Progression.AreaUnlockSettingsAsset>(Mogul.Presentation.Progression.AreaUnlockSettingsAsset.AssetPath);
            EditorUtility.SetDirty(host);

            // The game camera: a Cinemachine camera with no position or aim components, posed by the rig.
            var rigObject = Child(world, GameCameraName);
            if (!rigObject.TryGetComponent<CinemachineCamera>(out var virtualCamera))
            {
                virtualCamera = rigObject.AddComponent<CinemachineCamera>();
            }

            var lens = virtualCamera.Lens;
            lens.FieldOfView = GameFieldOfView;
            lens.NearClipPlane = GameNearClip;
            lens.FarClipPlane = GameFarClip;
            virtualCamera.Lens = lens;
            if (!rigObject.TryGetComponent<CameraRig>(out var rig))
            {
                rig = rigObject.AddComponent<CameraRig>();
            }

            var settings = Viewing.CameraContent.EnsureCameraSettings();
            rig.Settings = settings;
            rig.Loader = loader;
            rig.VirtualCamera = virtualCamera;
            if (!rigObject.TryGetComponent<CameraInput>(out _))
            {
                rigObject.AddComponent<CameraInput>();
            }

            // Start where a new game starts, so the scene view shows it too.
            var start = rig.StartView;
            var focus = new Vector3(start.Focus.x, loader.WorldY(loader.Map.LoadHeightField().AltitudeAt(start.Focus.x, start.Focus.y)), start.Focus.y);
            var rotation = Quaternion.Euler(start.Pitch, start.Heading, 0f);
            rigObject.transform.SetPositionAndRotation(focus - rotation * Vector3.forward * start.Distance, rotation);
            go.transform.SetPositionAndRotation(rigObject.transform.position, rotation);
            EditorUtility.SetDirty(virtualCamera);
            EditorUtility.SetDirty(rig);
        }

        /// <summary>
        /// Looking north, tilted so the summit sits just below the top of the picture; the valley then fills the
        /// lower part of the view (positive = down, as Unity's X rotation).
        /// </summary>
        public static float OverviewPitch(BaseMapDefinition definition) => CameraOverview.Pitch(definition.LoadHeightField(), definition.Profile);

        private static void SetUpSkyAndFog(Light sun)
        {
            var sky = AssetDatabase.LoadAssetAtPath<Material>(SkyMaterialPath);
            if (sky == null)
            {
                sky = new Material(Shader.Find("Mogul/GradientSky")) { name = "MogulSky" };
                AssetDatabase.CreateAsset(sky, SkyMaterialPath);
            }

            sky.SetColor("_ZenithColour", Zenith);
            sky.SetColor("_HorizonColour", Horizon);
            sky.SetColor("_GroundColour", BelowHorizon);
            EditorUtility.SetDirty(sky);

            RenderSettings.skybox = sky;
            RenderSettings.sun = sun;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Horizon;
            RenderSettings.fogStartDistance = 2500f;
            RenderSettings.fogEndDistance = 12000f;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.72f, 0.85f);
            RenderSettings.ambientEquatorColor = new Color(0.58f, 0.62f, 0.68f);
            RenderSettings.ambientGroundColor = new Color(0.42f, 0.42f, 0.44f);
        }

        private static GameObject Find(Scene scene, string name)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == name)
                {
                    return root;
                }

                var child = FindIn(root.transform, name);
                if (child != null)
                {
                    return child.gameObject;
                }
            }

            return null;
        }

        private static Transform FindIn(Transform parent, string name)
        {
            foreach (Transform child in parent)
            {
                if (child.name == name)
                {
                    return child;
                }

                var deeper = FindIn(child, name);
                if (deeper != null)
                {
                    return deeper;
                }
            }

            return null;
        }

        private static GameObject Child(Transform parent, string name)
        {
            var existing = parent.Find(name);
            if (existing != null)
            {
                return existing.gameObject;
            }

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go;
        }
    }
}
