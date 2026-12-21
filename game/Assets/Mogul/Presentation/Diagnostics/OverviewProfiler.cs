#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Mogul.Presentation.Buildings;
using Mogul.Presentation.Buildings.Hotels;
using Mogul.Presentation.Buildings.Services;
using Mogul.Presentation.Session;
using Mogul.Simulation.Services.SkiSchool;
using Mogul.Presentation.Terrain;
using Mogul.Presentation.Viewing;
using Mogul.Presentation.Weather;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Snow;
using Mogul.Simulation.Terrain.Generation;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Mogul.Presentation.Diagnostics
{
    /// <summary>
    /// Development-build profiling of the overview (task 9.1). Started with <c>-mogulProfileOverview &lt;report path&gt;</c>:
    /// switches to the Medium quality level, starts a game, turns heavy snow on, lets it settle, records CPU and
    /// GPU frame times for 600 frames with the frame timing manager, writes a report and quits.
    /// </summary>
    public sealed class OverviewProfiler : MonoBehaviour
    {
        private const string Flag = "-mogulProfileOverview";
        private const int Frames = 300;
        private const int ApartmentCount = 200;
        private const int WidestLargeCount = 10;
        private const int MixedHotelCount = 30;
        private const int VenueCount = 40;
        /// <summary>Mountain venues in the venue phase stand on ground at least this steep.</summary>
        private const float SteepVenueDegrees = 20f;

        private string _report;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartIfAsked()
        {
            var args = System.Environment.GetCommandLineArgs();
            var at = System.Array.IndexOf(args, Flag);
            if (at < 0 || at + 1 >= args.Length)
            {
                return;
            }

            var go = new GameObject("Overview profiler");
            DontDestroyOnLoad(go);
            go.AddComponent<OverviewProfiler>()._report = args[at + 1];
        }

        private IEnumerator Start()
        {
            QualitySettings.SetQualityLevel(QualitySettings.names.ToList().IndexOf("Medium"), true);
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            Screen.SetResolution(1920, 1080, FullScreenMode.Windowed);
            for (var i = 0; i < 10; i++)
            {
                yield return null;
            }

            var watch = System.Diagnostics.Stopwatch.StartNew();
            var load = SceneManager.LoadSceneAsync("Game", LoadSceneMode.Single);
            while (!load.isDone)
            {
                yield return null;
            }

            var sceneSeconds = watch.Elapsed.TotalSeconds;
            var loader = FindAnyObjectByType<BaseMapLoader>();

            // The overview pose of game-play-scene, so the numbers stay comparable (navigation design §14).
            CameraOverview.Apply(CameraRig.Current, loader.Heights, loader.Profile);
            SnowPresenter.Current.SetRate(SnowPresenter.HeavyRateCmPerHour);
            yield return new WaitForSecondsRealtime(5f); // the snow fills its box (4 s lifetime) or dies out

            var flakes = SnowPresenter.Current.ParticleCount;
            var lods = string.Join(" / ", loader.Trees.VisiblePerLod);
            var phases = new StringBuilder();

            // 1. Everything, with heavy snow.
            yield return Measure("Everything, heavy snow", phases);

            // 2. Snow off (particles gone).
            SnowPresenter.Current.SetRate(0f);
            yield return new WaitForSecondsRealtime(5f); // the snow fills its box (4 s lifetime) or dies out

            yield return Measure("Snow off", phases);

            // 2b. 200 apartments at Heavy snow in view (apartment task 6.2), then removed again.
            var apartments = PlaceApartments(loader, ApartmentCount);
            yield return Measure($"Snow off, {apartments.Count} apartments at Heavy", phases);
            var nearest = apartments.Count > 0 ? apartments.Min(a => Vector3.Distance(a.transform.position, Camera.main.transform.position)) : 0f;
            phases.AppendLine(string.Format(CultureInfo.InvariantCulture, "  (apartments {0} m to {1} m from the camera)",
                nearest, apartments.Count > 0 ? apartments.Max(a => Vector3.Distance(a.transform.position, Camera.main.transform.position)) : 0f));
            foreach (var apartment in apartments)
            {
                Destroy(apartment.gameObject);
            }

            yield return null;

            // 2c. 10 widest Large and 30 mixed hotels at Heavy snow in view (hotel task 7.2), then removed again.
            var hotels = PlaceHotels(loader, WidestLargeCount, MixedHotelCount, out var hotelNote);
            yield return Measure($"Snow off, {hotels.Count} hotels at Heavy ({hotelNote})", phases);
            if (hotels.Count > 0)
            {
                var eye = Camera.main.transform.position;
                phases.AppendLine(string.Format(CultureInfo.InvariantCulture, "  (hotels {0:F0} m to {1:F0} m from the camera)",
                    hotels.Min(h => Vector3.Distance(h.transform.position, eye)), hotels.Max(h => Vector3.Distance(h.transform.position, eye))));
            }

            foreach (var hotel in hotels)
            {
                Destroy(hotel.gameObject);
            }

            yield return null;

            // 2c'. 40 food and drink venues (all 11 designs, mountain ones on steep valid ground, terraces downhill) at
            // Heavy snow in view (assets-restaurants-and-bars task 5.2), then removed again.
            yield return Measure("Snow off (again, before the venues)", phases);
            var venues = PlaceVenues(loader, VenueCount, out var venueNote);
            yield return Measure($"Snow off, {venues.Count} venues at Heavy ({venueNote})", phases);
            phases.AppendLine(string.Format(CultureInfo.InvariantCulture, "  (venue poles: {0} instances, braces: {1}, {2} instanced calls)",
                Buildings.FoodAndDrink.VenuePoles.LastPoleInstances, Buildings.FoodAndDrink.VenuePoles.LastBraceInstances,
                Buildings.FoodAndDrink.VenuePoles.LastDrawCalls));
            foreach (var venue in venues)
            {
                Destroy(venue.gameObject);
            }

            yield return null;

            // 2d. The start view of a new game, still and during a continuous 5 s pan (navigation task 6.1), then back
            // to the overview for the phases below.
            var rig = CameraRig.Current;
            rig.IgnoreLimits = false;
            var lens = rig.VirtualCamera.Lens;
            lens.FieldOfView = 50f;
            rig.VirtualCamera.Lens = lens;
            rig.SetView(rig.Settings.StartView);
            yield return Measure("Start view, snow off", phases);
            phases.AppendLine("  (trees and rocks per LOD: " + string.Join(" / ", loader.Trees.VisiblePerLod) + ")");
            yield return MeasurePan(rig, loader.Trees, phases);

            // 2d'. 3,000 visitors in mixed poses (assets-visitor-characters task 6.2), drawn by VisitorRenderer: at the
            // start view spread over 300 m x 300 m around its focus, and at a close view 90 m out packed into
            // 120 m x 120 m so LOD1 dominates, and at the closest zoom (40 m) for LOD0; each against the same view without them.
            yield return MeasureVisitors(rig, loader, phases);

            // 2e. 4 ski gardens and 4 ski schools with 10 instructors each near the start view (assets-ski-school task
            // 6.2), built through the session so the Game scene's presenters show them; measured at the start view and
            // the overview, then hidden again so the phases below stay comparable.
            rig.SetView(rig.Settings.StartView);
            yield return Measure("Start view, snow off (again, before the ski school items)", phases);
            var skiNote = PlaceSkiSchools(4);
            yield return Measure($"Start view, snow off, {skiNote}", phases);
            CameraOverview.Apply(rig, loader.Heights, loader.Profile);
            yield return Measure($"Snow off, {skiNote}", phases);
            var skiRoot = FindAnyObjectByType<SkiSchoolPresenter>();
            if (skiRoot != null)
            {
                skiRoot.gameObject.SetActive(false);
            }

            // 2f. The 40 venues again, nearest the start view, where the mountain venues show their poles and braces
            // (at the overview every venue is at its impostor level and draws no poles).
            rig.SetView(rig.Settings.StartView);
            yield return Measure("Start view, snow off (again, before the venues)", phases);
            var nearVenues = PlaceVenues(loader, VenueCount, out var nearNote);
            yield return Measure($"Start view, snow off, {nearVenues.Count} venues at Heavy ({nearNote})", phases);
            phases.AppendLine(string.Format(CultureInfo.InvariantCulture, "  (venue poles: {0} instances, braces: {1}, {2} instanced calls)",
                Buildings.FoodAndDrink.VenuePoles.LastPoleInstances, Buildings.FoodAndDrink.VenuePoles.LastBraceInstances,
                Buildings.FoodAndDrink.VenuePoles.LastDrawCalls));
            foreach (var venue in nearVenues)
            {
                Destroy(venue.gameObject);
            }

            CameraOverview.Apply(rig, loader.Heights, loader.Profile);
            yield return null;

            // 3. Terrain trees and rocks off (both are terrain tree instances).
            loader.Trees.enabled = false;

            yield return Measure("Snow off, no trees or rocks", phases);

            // 4. No terrain, shacks or backdrop: sky, UI and the frame's fixed cost.
            foreach (var terrain in loader.Terrains)
            {
                terrain.drawHeightmap = false;
            }

            foreach (var shack in loader.Shacks)
            {
                shack.SetActive(false);
            }

            loader.Backdrop.SetActive(false);
            yield return Measure("Sky and UI only", phases);

            var text = new StringBuilder();
            text.AppendLine($"Mogul overview profile, {System.DateTime.Now:yyyy-MM-dd HH:mm}");
            text.AppendLine($"Device: {SystemInfo.deviceModel}; CPU {SystemInfo.processorType}; GPU {SystemInfo.graphicsDeviceName} ({SystemInfo.graphicsDeviceType})");
            text.AppendLine($"Screen {Screen.width}x{Screen.height}, quality {QualitySettings.names[QualitySettings.GetQualityLevel()]}, vSync {QualitySettings.vSyncCount}");
            text.AppendLine($"Heavy snow: {flakes} flakes alive; trees and rocks drawn per LOD: {lods} of {loader.Trees.InstanceCount}");
            text.AppendLine(string.Format(CultureInfo.InvariantCulture, "Base map load (BaseMapLoader): {0:F2} s; whole Game scene: {1:F2} s", loader.LoadSeconds, sceneSeconds));
            text.Append(phases);
            File.WriteAllText(_report, text.ToString());
            Application.Quit();
        }

        /// <summary>
        /// Places <paramref name="count"/> venues, the 11 designs in turn, at Heavy snow on valid ground in the camera's
        /// view, nearest first, on a 40 m grid so they do not overlap: valley designs where <c>VenuePlacement</c> accepts
        /// them, mountain designs only where the ground is at least <see cref="SteepVenueDegrees"/> steep, terrace facing
        /// down the fall line (or across it when that is too uneven).
        /// </summary>
        private static List<Buildings.FoodAndDrink.VenueView> PlaceVenues(BaseMapLoader loader, int count, out string note)
        {
            var placed = new List<Buildings.FoodAndDrink.VenueView>();
            var set = BuildingSnowPresenter.Current != null ? BuildingSnowPresenter.Current.Venues : null;
            var camera = Camera.main;
            note = "no venue prefab set";
            if (set == null || camera == null || loader.Heights == null || loader.Map == null || loader.Map.Settings == null)
            {
                return placed;
            }

            var field = loader.Heights;
            var regions = new MapRegions(loader.Map.Settings.Settings);
            var candidates = new List<(float Distance, float2 At)>();
            for (var z = 60f; z < field.DepthMetres - 60f; z += 40f)
            {
                for (var x = 60f; x < field.WidthMetres - 60f; x += 40f)
                {
                    var viewport = camera.WorldToViewportPoint(new Vector3(x, loader.WorldY(field.AltitudeAt(x, z)), z));
                    if (viewport.z > 0f && viewport.x > 0.05f && viewport.x < 0.95f && viewport.y > 0.05f && viewport.y < 0.95f)
                    {
                        candidates.Add((viewport.z, new float2(x, z)));
                    }
                }
            }

            var free = candidates.OrderBy(c => c.Distance).ToList();
            var designs = Simulation.Services.FoodAndDrink.VenueCatalogue.All;
            var mountain = 0;
            var poles = 0;
            var tallest = 0f;
            for (var k = 0; k < count; k++)
            {
                var design = designs[k % designs.Count];
                var isMountain = design.PlacementClass != Simulation.Services.FoodAndDrink.VenuePlacementClass.Valley;
                for (var c = 0; c < free.Count; c++)
                {
                    var at = free[c].At;
                    if (isMountain && field.SteepnessAt(at.x, at.y) < SteepVenueDegrees)
                    {
                        continue;
                    }

                    var fall = field.FallDirectionAt(at.x, at.y);
                    var downhill = math.lengthsq(fall) < 1e-8f ? 180f : math.degrees(math.atan2(fall.x, fall.y));
                    Simulation.Services.FoodAndDrink.VenuePlacementResult result = default;
                    var yaw = downhill;
                    foreach (var turn in new[] { 0f, 90f, -90f })
                    {
                        yaw = downhill + turn;
                        result = Simulation.Services.FoodAndDrink.VenuePlacement.Evaluate(field, regions, design, at, yaw);
                        if (result.IsValid)
                        {
                            break;
                        }
                    }

                    if (!result.IsValid)
                    {
                        continue;
                    }

                    var view = Instantiate(set.Get(design.Id));
                    view.PlaceAt(loader.Profile, result, at, yaw);
                    view.SetSnowLevelOverride(BuildingSnowLevel.Heavy);
                    view.SetNightLights(Lighting.NightLightRenderers.ValueOf(design.LightClass, Lighting.NightLightRenderers.VenueFamily, placed.Count));
                    placed.Add(view);
                    free.RemoveAt(c);
                    if (isMountain)
                    {
                        mountain++;
                        poles += view.PoleMatrices.Count;
                        tallest = math.max(tallest, result.FloorAltitude - result.MinGroundAltitude);
                    }

                    break;
                }
            }

            var eye = camera.transform.position;
            note = placed.Count == 0 ? "no valid ground in view" : string.Format(CultureInfo.InvariantCulture,
                "{0} on the mountain with {1} poles, floors up to {2:F1} m above the ground; {3:F0} m to {4:F0} m from the camera",
                mountain, poles, tallest, placed.Min(v => Vector3.Distance(v.transform.position, eye)),
                placed.Max(v => Vector3.Distance(v.transform.position, eye)));
            return placed;
        }

        /// <summary>
        /// Places up to <paramref name="count"/> apartments (all 8 designs in turn) at Heavy snow on valid ground in
        /// the camera's view, nearest first, on a 30 m grid so they do not overlap.
        /// </summary>
        private static List<ApartmentView> PlaceApartments(BaseMapLoader loader, int count)
        {
            var placed = new List<ApartmentView>();
            var prefabs = BuildingSnowPresenter.Current != null ? BuildingSnowPresenter.Current.Prefabs : null;
            var camera = Camera.main;
            if (prefabs == null || camera == null || loader.Heights == null)
            {
                return placed;
            }

            var field = loader.Heights;
            var candidates = new List<(float Distance, float2 Centre)>();
            for (var z = 60f; z < field.DepthMetres - 60f; z += 30f)
            {
                for (var x = 60f; x < field.WidthMetres - 60f; x += 30f)
                {
                    var world = new Vector3(x, loader.WorldY(field.AltitudeAt(x, z)), z);
                    var viewport = camera.WorldToViewportPoint(world);
                    if (viewport.z > 0f && viewport.x > 0.05f && viewport.x < 0.95f && viewport.y > 0.05f && viewport.y < 0.95f)
                    {
                        candidates.Add((viewport.z, new float2(x, z)));
                    }
                }
            }

            var designs = ApartmentCatalogue.All;
            foreach (var (_, centre) in candidates.OrderBy(c => c.Distance))
            {
                var design = designs[placed.Count % designs.Count];
                if (!ApartmentPlacement.Evaluate(field, design, centre, 180f).IsValid)
                {
                    continue;
                }

                var view = Instantiate(prefabs.Get(design.Id));
                view.Place(field, loader.Profile, centre, 180f);
                view.SetSnowLevelOverride(BuildingSnowLevel.Heavy);
                view.SetNightLights(Lighting.NightLightRenderers.ValueOf(Simulation.Lighting.NightLightClass.Accommodation, Lighting.NightLightRenderers.ApartmentFamily, placed.Count));
                placed.Add(view);
                if (placed.Count >= count)
                {
                    break;
                }
            }

            return placed;
        }

        /// <summary>
        /// Places <paramref name="widest"/> widest Large hotels (8 + 8 sections, both variants and shapes in turn)
        /// and then <paramref name="mixed"/> hotels of every design, shape and width at Heavy snow on valid valley
        /// ground, nearest to the camera first and without overlapping. Where the view runs out of flat ground the
        /// rest go anywhere valid in the valley; the note says how many are in view.
        /// </summary>
        private static List<HotelView> PlaceHotels(BaseMapLoader loader, int widest, int mixed, out string note)
        {
            var placed = new List<HotelView>();
            var kit = BuildingSnowPresenter.Current != null ? BuildingSnowPresenter.Current.HotelKit : null;
            var camera = Camera.main;
            note = "no hotel kit";
            if (kit == null || camera == null || loader.Heights == null || loader.Map == null || loader.Map.Settings == null)
            {
                return placed;
            }

            var field = loader.Heights;
            var regions = new MapRegions(loader.Map.Settings.Settings);
            var candidates = new List<(bool InView, float Distance, float2 At)>();
            for (var z = 40f; z < field.DepthMetres - 40f; z += 20f)
            {
                for (var x = 40f; x < field.WidthMetres - 40f; x += 20f)
                {
                    if (regions.Classify(x, z) != MapRegion.Valley)
                    {
                        continue;
                    }

                    var world = new Vector3(x, loader.WorldY(field.AltitudeAt(x, z)), z);
                    var viewport = camera.WorldToViewportPoint(world);
                    var inView = viewport.z > 0f && viewport.x > 0.02f && viewport.x < 0.98f && viewport.y > 0.02f && viewport.y < 0.98f;
                    candidates.Add((inView, inView ? viewport.z : 1e6f + Vector3.Distance(world, camera.transform.position), new float2(x, z)));
                }
            }

            var ordered = candidates.OrderBy(c => c.Distance).ToArray();
            var taken = new List<(float2 Centre, float Radius)>();
            var inViewCount = 0;
            var layouts = new List<HotelLayout>();
            var shapes = new[] { HotelShape.Straight, HotelShape.Angled };
            var variants = new[] { HotelVariant.Regular, HotelVariant.Luxurious };
            for (var i = 0; i < widest; i++)
            {
                var design = HotelCatalogue.Get(HotelSize.Large, variants[i % 2]);
                layouts.Add(new HotelLayout(design, shapes[(i / 2) % 2], design.MaxSectionsPerWing, design.MaxSectionsPerWing));
            }

            for (var i = 0; i < mixed; i++)
            {
                var design = HotelCatalogue.All[i % HotelCatalogue.All.Count];
                var left = i * 7 % (design.MaxSectionsPerWing + 1);
                var right = i * 3 % (design.MaxSectionsPerWing + 1);
                layouts.Add(new HotelLayout(design, shapes[(i / HotelCatalogue.All.Count) % 2], left, right));
            }

            var yaws = new[] { 180f, 0f, 90f, 270f };
            foreach (var layout in layouts)
            {
                var geometry = HotelGeometry.Build(layout);
                var localCentre = new float2(0f, -12f);
                var radius = geometry.Outline.Max(p => math.distance(p, localCentre)) + 6f;
                foreach (var (inView, _, at) in ordered)
                {
                    var found = false;
                    foreach (var yaw in yaws)
                    {
                        var centre = HotelPlacement.ToWorld(at, yaw, localCentre);
                        if (taken.Any(t => math.distance(t.Centre, centre) < t.Radius + radius)
                            || !HotelPlacement.Evaluate(field, regions, geometry, at, yaw).IsValid)
                        {
                            continue;
                        }

                        var view = new GameObject($"Hotel {layout}").AddComponent<HotelView>();
                        view.Configure(kit, layout);
                        view.Place(field, loader.Profile, regions, at, yaw);
                        view.SetSnowLevelOverride(BuildingSnowLevel.Heavy);
                        view.SetNightLights(Lighting.NightLightRenderers.ValueOf(Simulation.Lighting.NightLightClass.Accommodation, Lighting.NightLightRenderers.HotelFamily, placed.Count));
                        placed.Add(view);
                        taken.Add((centre, radius));
                        inViewCount += inView ? 1 : 0;
                        found = true;
                        break;
                    }

                    if (found)
                    {
                        break;
                    }
                }
            }

            note = $"{placed.Count(v => v.Layout.LeftSections == 8 && v.Design.Size == HotelSize.Large)} widest Large, {inViewCount} of {placed.Count} in view";
            return placed;
        }

        /// <summary>
        /// Builds up to <paramref name="count"/> ski gardens (conveyor uphill) on valid ground in the camera's view,
        /// nearest first, each with a ski school 30–150 m away hired up to 10 instructors, through the game session.
        /// </summary>
        private static string PlaceSkiSchools(int count)
        {
            var session = SimulationRunner.Current != null ? SimulationRunner.Current.Session : null;
            var camera = Camera.main;
            if (session == null || session.Field == null || camera == null)
            {
                return "no session for the ski school items";
            }

            var field = session.Field;
            var candidates = new List<(float Distance, float2 Centre)>();
            for (var z = 60f; z < field.DepthMetres - 60f; z += 20f)
            {
                for (var x = 60f; x < field.WidthMetres - 60f; x += 20f)
                {
                    var viewport = camera.WorldToViewportPoint(new Vector3(x, session.Profile.ToWorldY(field.AltitudeAt(x, z)), z));
                    if (viewport.z > 0f && viewport.x > 0.1f && viewport.x < 0.9f && viewport.y > 0.1f && viewport.y < 0.9f)
                    {
                        candidates.Add((viewport.z, new float2(x, z)));
                    }
                }
            }

            var gardens = 0;
            var schools = 0;
            var instructors = 0;
            var distances = new List<float>();
            foreach (var (distance, centre) in candidates.OrderBy(c => c.Distance))
            {
                if (gardens >= count)
                {
                    break;
                }

                var fall = field.FallDirectionAt(centre.x, centre.y);
                var yaw = math.lengthsq(fall) < 1e-8f ? 0f : math.degrees(math.atan2(-fall.x, -fall.y));
                yaw = math.round(yaw / 15f) * 15f;
                var garden = new BuildSkiGardenCommand(centre, yaw).Execute(session);
                if (!garden.Built)
                {
                    continue;
                }

                gardens++;
                distances.Add(distance);
                BuiltSkiSchool school = null;
                for (var r = 30f; r <= 150f && school == null; r += 10f)
                {
                    for (var a = 0f; a < 360f && school == null; a += 30f)
                    {
                        var at = centre + r * new float2(math.sin(math.radians(a)), math.cos(math.radians(a)));
                        var built = new BuildSkiSchoolCommand(at, yaw).Execute(session);
                        school = built.School;
                    }
                }

                if (school == null)
                {
                    continue;
                }

                schools++;
                while (new HireInstructorCommand(school.Id).Execute(session))
                {
                }

                instructors += school.Instructors;
            }

            return string.Format(CultureInfo.InvariantCulture,
                "{0} ski gardens and {1} ski schools with {2} instructors (gardens {3:F0} m to {4:F0} m from the camera)",
                gardens, schools, instructors, distances.Count > 0 ? distances.Min() : 0f, distances.Count > 0 ? distances.Max() : 0f);
        }

        private const int VisitorCount = 3000;

        private static IEnumerator MeasureVisitors(CameraRig rig, BaseMapLoader loader, StringBuilder into)
        {
            var assets = Visitors.VisitorRenderAssets.Load();
            var renderer = assets != null ? assets.CreateRenderer() : null;
            if (renderer == null)
            {
                into.AppendLine("Visitors: VisitorRenderAssets missing, not measured");
                yield break;
            }

            var crowd = new GameObject("Visitor crowd (profiling)").AddComponent<VisitorCrowd>();
            crowd.Renderer = renderer;
            renderer.Source = crowd;
            try
            {
                var start = rig.Settings.StartView;
                var views = new[]
                {
                    ("start view", start, 300f),
                    ("close view 90 m", new Simulation.Viewing.CameraView(start.Focus, start.Heading, 35f, 90f), 120f),
                    ("closest view 40 m", new Simulation.Viewing.CameraView(start.Focus, start.Heading, 25f, 40f), 120f),
                };
                foreach (var (name, view, spread) in views)
                {
                    rig.SetView(view);
                    crowd.Clear();
                    yield return Measure($"Visitors, {name}: without", into);
                    crowd.Fill(assets.CharacterSet, loader.Heights, loader.Profile, view.Focus, spread, VisitorCount);
                    for (var i = 0; i < 30; i++)
                    {
                        yield return null;
                    }

                    crowd.DrawMilliseconds.Clear();
                    yield return Measure(string.Format(CultureInfo.InvariantCulture, "Visitors, {0}: {1} in mixed poses over {2:F0} m x {2:F0} m", name, VisitorCount, spread), into);
                    into.AppendLine("  " + Line("VisitorRenderer.Draw (CPU)", crowd.DrawMilliseconds.ToArray()));
                    var counts = renderer.ReadListCounts();
                    var characters = assets.CharacterSet.Characters.Length * Visitors.VisitorCharacterSet.LodCount;
                    var lod = new long[Visitors.VisitorCharacterSet.LodCount];
                    long gear = 0;
                    for (var l = 0; l < counts.Length; l++)
                    {
                        if (l < characters)
                        {
                            lod[l % lod.Length] += counts[l];
                        }
                        else
                        {
                            gear += counts[l];
                        }
                    }

                    into.AppendLine(string.Format(CultureInfo.InvariantCulture, "  (visible visitors per LOD {0} / {1} / {2}, gear instances {3}, {4} indirect draws)",
                        lod[0], lod[1], lod[2], gear, renderer.DrawCalls));
                }
            }
            finally
            {
                Destroy(crowd.gameObject);
                renderer.Dispose();
            }
        }

        /// <summary>The profiling crowd: random characters, looks and poses on the ground, drawn every frame.</summary>
        private sealed class VisitorCrowd : MonoBehaviour, Visitors.IVisitorRenderSource
        {
            private static readonly string[] Poses =
            {
                "Stand_Hold", "Walk_Carry", "Rest_Stand", "Rest_Sit", "Ready", "Ride_Button", "Ride_TBar", "Ride_Chair",
                "Run_Straight", "Run_Straight", "Run_Straight",
            };

            private readonly System.Diagnostics.Stopwatch _watch = new System.Diagnostics.Stopwatch();
            private Visitors.VisitorRenderInstance[] _items = System.Array.Empty<Visitors.VisitorRenderInstance>();

            public Visitors.VisitorRenderer Renderer { get; set; }

            public List<double> DrawMilliseconds { get; } = new List<double>();

            public int Count => _items.Length;

            public System.ReadOnlySpan<Visitors.VisitorRenderInstance> Instances => _items;

            public void Clear() => _items = System.Array.Empty<Visitors.VisitorRenderInstance>();

            public void Fill(Visitors.VisitorCharacterSet set, Simulation.Terrain.HeightField heights, Simulation.Terrain.MapProfile profile, float2 focus, float spread, int count)
            {
                var random = new System.Random(6200);
                var bones = set.Bones;
                _items = new Visitors.VisitorRenderInstance[count];
                for (var i = 0; i < count; i++)
                {
                    var sex = random.Next(2) == 0 ? Simulation.Visitors.Appearance.VisitorSex.Female : Simulation.Visitors.Appearance.VisitorSex.Male;
                    var sport = random.Next(10) < 7 ? Simulation.Visitors.Appearance.VisitorSport.Ski : Simulation.Visitors.Appearance.VisitorSport.Snowboard;
                    var look = Simulation.Visitors.Appearance.VisitorAppearanceGenerator.Create(sex, sport, random.Next(10) == 0, (ulong)random.Next() << 20 | (ulong)i);
                    var pose = Poses[random.Next(Poses.Length)];
                    var clip = bones.IndexOf(pose + (sport == Simulation.Visitors.Appearance.VisitorSport.Snowboard ? "_Board" : "_Ski"), Simulation.Visitors.Appearance.VisitorSex.Male);
                    clip = clip >= 0 ? clip : bones.IndexOf(pose, Simulation.Visitors.Appearance.VisitorSex.Male);
                    var x = math.clamp(focus.x + ((float)random.NextDouble() - 0.5f) * spread, 1f, heights.WidthMetres - 1f);
                    var z = math.clamp(focus.y + ((float)random.NextDouble() - 0.5f) * spread, 1f, heights.DepthMetres - 1f);
                    _items[i] = new Visitors.VisitorRenderInstance
                    {
                        Id = i + 1,
                        Position = new Vector3(x, profile.ToWorldY(heights.AltitudeAt(x, z)), z),
                        Yaw = (float)random.NextDouble() * 2f * math.PI,
                        HeightScale = look.HeightScale,
                        Character = math.max(0, set.IndexOf(look.CharacterId)),
                        Clip = clip,
                        Colours = look.PackedColours,
                        Turn = pose == "Run_Straight" ? (float)random.NextDouble() * 2f - 1f : 0f,
                        Mirror = random.Next(2) == 0 && pose == "Ride_TBar",
                    };
                }
            }

            private void LateUpdate()
            {
                if (Renderer == null || _items.Length == 0)
                {
                    return;
                }

                _watch.Restart();
                Renderer.Draw(Camera.main, Time.time);
                DrawMilliseconds.Add(_watch.Elapsed.TotalMilliseconds);
            }
        }

        private static IEnumerator Measure(string phase, StringBuilder into)
        {
            for (var i = 0; i < 30; i++)
            {
                yield return null;
            }

            var cpu = new double[Frames];
            var gpu = new double[Frames];
            var timings = new FrameTiming[1];
            for (var i = 0; i < Frames; i++)
            {
                yield return null;
                FrameTimingManager.CaptureFrameTimings();
                if (FrameTimingManager.GetLatestTimings(1, timings) > 0)
                {
                    cpu[i] = timings[0].cpuFrameTime;
                    gpu[i] = timings[0].gpuFrameTime;
                }
            }

            into.AppendLine(phase + ":");
            into.AppendLine("  " + Line("CPU frame", cpu));
            into.AppendLine("  " + Line("GPU frame", gpu));
        }

        /// <summary>
        /// Pans the start view east and back west for 5 s (keyboard pan at half speed, so about ±125 m) and records the
        /// frame times and the tree renderer's draw-list rebuilds, which run on every frame the camera moves.
        /// </summary>
        private static IEnumerator MeasurePan(CameraRig rig, TerrainTreeRenderer trees, StringBuilder into)
        {
            const float seconds = 5f;
            var cpu = new List<double>();
            var gpu = new List<double>();
            var rebuilds = new List<double>();
            var timings = new FrameTiming[1];
            var lastCount = trees.RebuildCount;
            var frames = 0;
            var elapsed = 0f;
            while (elapsed < seconds)
            {
                var dt = Time.unscaledDeltaTime;
                rig.KeyPan(new float2(math.cos(elapsed / seconds * 2f * math.PI) * 0.5f, 0f), dt);
                yield return null;
                elapsed += Time.unscaledDeltaTime;
                frames++;
                FrameTimingManager.CaptureFrameTimings();
                if (FrameTimingManager.GetLatestTimings(1, timings) > 0)
                {
                    cpu.Add(timings[0].cpuFrameTime);
                    gpu.Add(timings[0].gpuFrameTime);
                }

                if (trees.RebuildCount != lastCount)
                {
                    rebuilds.Add(trees.LastRebuildMilliseconds);
                    lastCount = trees.RebuildCount;
                }
            }

            into.AppendLine("Start view, continuous 5 s pan:");
            into.AppendLine("  " + Line("CPU frame", cpu.ToArray()));
            into.AppendLine("  " + Line("GPU frame", gpu.ToArray()));
            into.AppendLine("  " + Line("Tree draw-list rebuild", rebuilds.ToArray()) + string.Format(CultureInfo.InvariantCulture, "; rebuilt on {0} of {1} frames", rebuilds.Count, frames));
        }

        private static string Line(string what, double[] values)
        {
            var valid = values.Where(v => v > 0).OrderBy(v => v).ToArray();
            if (valid.Length == 0)
            {
                return what + ": no timings (frame timing stats off?)";
            }

            return string.Format(CultureInfo.InvariantCulture, "{0} ms: median {1:F2}, p95 {2:F2}, max {3:F2} ({4} frames)",
                what, valid[valid.Length / 2], valid[(int)(valid.Length * 0.95)], valid[valid.Length - 1], valid.Length);
        }
    }
}
#endif
