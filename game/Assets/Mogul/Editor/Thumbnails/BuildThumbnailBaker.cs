using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Mogul.Presentation.Buildings;
using Mogul.Presentation.Buildings.FoodAndDrink;
using Mogul.Presentation.Buildings.Lodging;
using Mogul.Presentation.Buildings.Services;
using Mogul.Presentation.Lifts.Tow;
using Mogul.Simulation.Lifts.CableCar;
using Mogul.Simulation.Lifts.Gondola;
using Mogul.Simulation.Services.SkiSchool;
using Mogul.Simulation.Snow;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Visitors;
using Mogul.UI.Build;
using Unity.Mathematics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Mogul.Editor.Thumbnails
{
    /// <summary>
    /// Renders the build card pictures (game-ui-build-cards design §5, spec build-thumbnails): every element the lift,
    /// accommodation and Services pickers offer (<see cref="BuildPickerElements"/>) is instantiated from its prefab in a
    /// preview scene, at LOD0 with snow off, framed from a fixed three-quarter view (35° elevation, 30° yaw, looking at
    /// the model's front) with a perspective camera, and rendered at 512 × 512 over a sky gradient. Each picture is
    /// written to <c>Content/UI/Thumbnails/&lt;id&gt;.png</c> and entered in the <see cref="BuildThumbnailSet"/> the game
    /// loads from Resources. Lifts show their base station. Re-run after changing a model: Mogul ▸ Render build
    /// thumbnails, or <c>-executeMethod Mogul.Editor.Thumbnails.BuildThumbnailBaker.RenderAll</c> in batch mode.
    /// </summary>
    public static class BuildThumbnailBaker
    {
        /// <summary>This editor tool stages base-map content, so it uses the base map's profile (game-play-map-selection 1.2).</summary>
        private static readonly Mogul.Simulation.Terrain.MapProfile BaseProfile = Mogul.Simulation.Terrain.MapProfile.Base;

        public const string MenuPath = "Mogul/Render build thumbnails";
        public const string ThumbnailFolder = "Assets/Mogul/Content/UI/Thumbnails/";
        public const string SetPath = "Assets/Mogul/UI/Resources/UI/BuildThumbnails.asset";

        public const int Size = 512;

        /// <summary>The picture is rendered this many times larger and averaged down, for smooth edges.</summary>
        private const int Supersample = 2;

        public const float ElevationDegrees = 35f;
        public const float YawDegrees = 30f;
        public const float FieldOfViewDegrees = 30f;

        private const string Prefabs = "Assets/Mogul/Content/Prefabs/";
        private const string ApartmentSetPath = Prefabs + "Buildings/Apartments/ApartmentPrefabSet.asset";
        private const string LodgingSetPath = Prefabs + "Buildings/Lodging/LodgingPrefabSet.asset";
        private const string RetailSetPath = Prefabs + "Buildings/Retail/RetailPrefabSet.asset";
        private const string AmenitySetPath = Prefabs + "Buildings/Amenities/AmenityPrefabSet.asset";
        private const string ServiceSetPath = Prefabs + "Buildings/Services/ServiceBuildingPrefabSet.asset";
        private const string SkiSchoolSetPath = Prefabs + "Services/SkiSchool/SkiSchoolPrefabSet.asset";
        private const string TowSetPath = Prefabs + "Lifts/Tow/TowLiftPrefabSet.asset";
        private const string VenueSetPath = Prefabs + "Buildings/FoodAndDrink/VenuePrefabSet.asset";

        /// <summary>The <c>sky</c> token (Day) at the top of the background, <c>surface-300</c> at the bottom.</summary>
        private static readonly Color SkyTop = new Color32(0x9c, 0xc8, 0xee, 0xff);

        private static readonly Color SkyBottom = new Color32(0xd3, 0xe4, 0xf5, 0xff);


        [MenuItem(MenuPath)]
        public static void RenderAll() => Render(false);

        /// <summary>
        /// Renders only the build pictures that have no file yet (game-play-parking-lot-upgrade 3.2), for batch mode:
        /// <c>-executeMethod Mogul.Editor.Thumbnails.BuildThumbnailBaker.RenderMissing</c>.
        /// </summary>
        public static void RenderMissing() => Render(true);

        /// <summary>
        /// Re-renders only the hotel build pictures (game-art-detail-hotels 3.2), for batch mode:
        /// <c>-executeMethod Mogul.Editor.Thumbnails.BuildThumbnailBaker.RenderHotels</c>.
        /// </summary>
        public static void RenderHotels() => Render(false, id => id.StartsWith("hotel."));

        /// <summary>
        /// Re-renders only the detachable lift build pictures (game-art-detail-detachable-lifts 4.3), for batch mode:
        /// <c>-executeMethod Mogul.Editor.Thumbnails.BuildThumbnailBaker.RenderDetachableLifts</c>.
        /// </summary>
        public static void RenderDetachableLifts() =>
            Render(false, id => System.Linq.Enumerable.Any(Mogul.Simulation.Lifts.Detachable.DetachableLiftCatalogue.All, d => d.Id == id));

        /// <summary>
        /// Re-renders only the gondola build pictures (game-art-detail-gondolas 4.2), for batch mode:
        /// <c>-executeMethod Mogul.Editor.Thumbnails.BuildThumbnailBaker.RenderGondolas</c>.
        /// </summary>
        public static void RenderGondolas() =>
            Render(false, id => id == GondolaLiftCatalogue.Gondola8Id || id == GondolaLiftCatalogue.Gondola10Id);

        /// <summary>
        /// Re-renders only the cable car build pictures (game-art-detail-cable-cars 6.2), for batch mode:
        /// <c>-executeMethod Mogul.Editor.Thumbnails.BuildThumbnailBaker.RenderCableCars</c>.
        /// </summary>
        public static void RenderCableCars() =>
            Render(false, id => System.Linq.Enumerable.Any(CableCarCatalogue.All, c => c.Id == id));

        private static void Render(bool missingOnly, System.Func<string, bool> only = null)
        {
            var async = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false; // a variant still compiling would render with the wrong material
            var written = new List<string>();
            var missing = new List<string>();
            try
            {
                Directory.CreateDirectory(ThumbnailFolder);
                Directory.CreateDirectory(Path.GetDirectoryName(SetPath));
                Shader.SetGlobalVector("_MogulSnowColour", Color.white);
                Shader.SetGlobalVector("_MogulSnowShadeColour", new Color(0.612f, 0.784f, 0.933f, 1f));
                Shader.SetGlobalFloat("_MogulNewSnowCm", 0f); // no new snow: the pictures show the models bare
                Mogul.Presentation.Lighting.NightLightGlobals.Clear(); // build cards show buildings unlit (game-play-building-night-lights D6)
                var elements = BuildPickerElements.All().ToList();
                for (var i = 0; i < elements.Count; i++)
                {
                    var element = elements[i];
                    EditorUtility.DisplayProgressBar("Render build thumbnails", element.Name, i / (float)elements.Count);
                    var path = ThumbnailFolder + FileNameOf(element.Id);
                    if ((missingOnly && File.Exists(path)) || (only != null && !only(element.Id)))
                    {
                        continue;
                    }

                    if (Render(element.Id, path))
                    {
                        written.Add(path);
                    }
                    else
                    {
                        missing.Add(element.ToString());
                    }
                }

                AssetDatabase.Refresh();
                foreach (var path in written)
                {
                    ConfigureImport(path);
                }

                var set = AssetDatabase.LoadAssetAtPath<BuildThumbnailSet>(SetPath);
                if (set == null)
                {
                    set = ScriptableObject.CreateInstance<BuildThumbnailSet>();
                    AssetDatabase.CreateAsset(set, SetPath);
                }

                foreach (var element in elements)
                {
                    var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(ThumbnailFolder + FileNameOf(element.Id));
                    if (texture != null)
                    {
                        set.Set(element.Id, texture);
                    }
                }

                EditorUtility.SetDirty(set);
                AssetDatabase.SaveAssets();
                BuildThumbnails.Use(null);
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                ShaderUtil.allowAsyncCompilation = async;
            }

            Debug.Log($"[BuildThumbnailBaker] Rendered {written.Count} thumbnails to {ThumbnailFolder}.");
            if (missing.Count > 0)
            {
                Debug.LogError("[BuildThumbnailBaker] No model for: " + string.Join("; ", missing));
            }
        }

        /// <summary>"service.rescue-station" → "service.rescue-station.png".</summary>
        public static string FileNameOf(string id) => id + ".png";

        /// <summary>Renders the element <paramref name="id"/> to <paramref name="path"/>; false when it has no model.</summary>
        public static bool Render(string id, string path)
        {
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var model = Instantiate(id);
                if (model == null)
                {
                    return false;
                }

                var towKit = AssetDatabase.LoadAssetAtPath<TowLiftPrefabSet>(TowSetPath)?.Get(id);
                if (towKit != null && towKit.Bullwheel != null)
                {
                    // The bullwheel is its own part (the lift view spins it): the picture shows it in its station.
                    var wheel = (GameObject)PrefabUtility.InstantiatePrefab(towKit.Bullwheel);
                    wheel.transform.SetParent(model.transform, false);
                }

                var chairInfo = AssetDatabase.LoadAssetAtPath<Mogul.Presentation.Lifts.Chair.ChairLiftModelInfo>(Prefabs + "Lifts/Chair/ChairLiftModelInfo.asset");
                var chairKit = chairInfo != null ? chairInfo.Get(id) : null;
                if (chairKit != null && chairKit.Bullwheel != null)
                {
                    // The chair lift's bullwheel is its own part too (game-art-detail-chair-lifts 5.4).
                    var wheel = (GameObject)PrefabUtility.InstantiatePrefab(chairKit.Bullwheel);
                    wheel.transform.SetParent(model.transform, false);
                }

                var detachableInfo = AssetDatabase.LoadAssetAtPath<Mogul.Presentation.Lifts.Detachable.DetachableLiftModelInfo>(
                    Prefabs + "Lifts/Detachable/DetachableLiftModelInfo.asset");
                var detachableKit = detachableInfo != null && detachableInfo.Kits != null
                    && System.Linq.Enumerable.Any(detachableInfo.Kits, k => k.TypeId == id) ? detachableInfo.Get(id) : null;
                if (detachableKit != null && detachableKit.Bullwheel != null)
                {
                    // The detachable bullwheel is its own part too (game-art-detail-detachable-lifts 4.3).
                    var wheel = (GameObject)PrefabUtility.InstantiatePrefab(detachableKit.Bullwheel);
                    wheel.transform.SetParent(model.transform, false);
                }

                var gondolaInfo = AssetDatabase.LoadAssetAtPath<Mogul.Presentation.Lifts.Gondola.GondolaLiftModelInfo>(
                    Prefabs + "Lifts/Gondola/GondolaLiftModelInfo.asset");
                var gondolaKit = gondolaInfo != null && gondolaInfo.Kits != null ? gondolaInfo.Get(id) : null;
                if (gondolaKit != null && gondolaKit.Bullwheel != null)
                {
                    // The gondola bullwheel is its own part too, at the station's origin (game-art-detail-gondolas 4.2).
                    var wheel = (GameObject)PrefabUtility.InstantiatePrefab(gondolaKit.Bullwheel);
                    wheel.transform.SetParent(model.transform, false);
                }

                if (gondolaKit != null)
                {
                    AddGondolaCabin(model, gondolaInfo, gondolaKit, id);
                }

                var cableCarInfo = AssetDatabase.LoadAssetAtPath<Mogul.Presentation.Lifts.CableCar.CableCarModelInfo>(
                    Prefabs + "Lifts/CableCar/CableCarModelInfo.asset");
                var cableCarKit = cableCarInfo != null && cableCarInfo.Kits != null ? cableCarInfo.Get(id) : null;
                if (cableCarKit != null)
                {
                    AddCableCarParts(model, cableCarInfo, cableCarKit);
                }

                SceneManager.MoveGameObjectToScene(model, scene);
                PrepareModel(model);
                var bounds = BoundsOf(model);
                if (bounds.size == Vector3.zero)
                {
                    return false;
                }

                var light = new GameObject("Thumbnail Sun").AddComponent<Light>();
                light.type = LightType.Directional;
                light.intensity = 1.25f;
                light.shadows = LightShadows.Soft;
                light.transform.rotation = Quaternion.Euler(45f, 200f, 0f); // from behind the camera's left shoulder
                SceneManager.MoveGameObjectToScene(light.gameObject, scene);
                var fill = new GameObject("Thumbnail Fill").AddComponent<Light>();
                fill.type = LightType.Directional;
                fill.intensity = 0.35f;
                fill.shadows = LightShadows.None;
                fill.transform.rotation = Quaternion.Euler(30f, 120f, 0f);
                SceneManager.MoveGameObjectToScene(fill.gameObject, scene);
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(0.58f, 0.63f, 0.7f);

                var camera = new GameObject("Thumbnail Camera").AddComponent<Camera>();
                SceneManager.MoveGameObjectToScene(camera.gameObject, scene);
                camera.scene = scene;
                camera.enabled = false;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.fieldOfView = FieldOfViewDegrees;
                camera.allowMSAA = false;
                camera.allowHDR = false;
                Frame(camera, bounds);

                // Over black and over white: what differs is see-through (glass), so it blends with the sky like the opaque
                // background around the model.
                var overBlack = RenderOver(camera, Color.black, Size * Supersample);
                var overWhite = RenderOver(camera, Color.white, Size * Supersample);
                var image = Downsample(OverSky(overBlack, overWhite, Size * Supersample), Size * Supersample, Supersample);
                var texture = new Texture2D(Size, Size, TextureFormat.RGB24, false);
                texture.SetPixels32(image);
                texture.Apply();
                File.WriteAllBytes(path, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                return true;
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        /// <summary>
        /// The cable car base station's own parts, placed as CableCarView places them (game-art-detail-cable-cars 6.2):
        /// the bullwheel at its pivot and the type's cabin, doors closed, on the first track leaving the portal, so the
        /// 80, 100 and 150 pictures tell apart by the cabin's size.
        /// </summary>
        private static void AddCableCarParts(GameObject model, Mogul.Presentation.Lifts.CableCar.CableCarModelInfo info,
            Mogul.Presentation.Lifts.CableCar.CableCarModelInfo.Kit kit)
        {
            if (info.Bullwheel != null)
            {
                var wheel = (GameObject)PrefabUtility.InstantiatePrefab(info.Bullwheel);
                wheel.transform.SetParent(model.transform, false);
                wheel.transform.SetLocalPositionAndRotation(kit.Base.BullwheelPivot, Quaternion.identity);
            }

            if (kit.CabinDoorsClosed != null && kit.Base.StopPoints.Length > 0)
            {
                var cabin = (GameObject)PrefabUtility.InstantiatePrefab(kit.CabinDoorsClosed);
                cabin.transform.SetParent(model.transform, false);
                // Half out of the portal (the line's front at BaseAhead), as if leaving: docked inside, the smaller
                // cabins hide behind the portal wall.
                var stop = kit.Base.StopPoints[0];
                cabin.transform.SetLocalPositionAndRotation(new Vector3(stop.x, stop.y, Mogul.Presentation.Lifts.CableCar.CableCarModelInfo.BaseAhead),
                    Quaternion.identity);
            }
        }

        /// <summary>
        /// One closed cabin leaving the base station's open gable on the cable, so the Gondola 8 and 10 pictures tell
        /// apart (game-art-detail-gondolas design review): red for the Gondola 8, blue for the Gondola 10, the colour
        /// set as <see cref="Mogul.Presentation.Lifts.Gondola.GondolaCabinDrawer"/> does (palette offset on the body).
        /// </summary>
        private static void AddGondolaCabin(GameObject model, Mogul.Presentation.Lifts.Gondola.GondolaLiftModelInfo info,
            Mogul.Presentation.Lifts.Gondola.GondolaLiftModelInfo.Kit kit, string id)
        {
            var mesh = kit.CabinClosed != null && kit.CabinClosed.Length > 0 ? kit.CabinClosed[0] : null;
            if (mesh == null || info.Palette == null)
            {
                return;
            }

            // The hall runs from the bullwheel at the origin along the station's long axis to its open gable.
            var hall = BoundsOf(model);
            var alongX = hall.size.x > hall.size.z;
            var far = alongX
                ? (Mathf.Abs(hall.max.x) > Mathf.Abs(hall.min.x) ? hall.max.x : hall.min.x)
                : (Mathf.Abs(hall.max.z) > Mathf.Abs(hall.min.z) ? hall.max.z : hall.min.z);
            var along = far + Mathf.Sign(far) * 2.5f;
            var side = GondolaLiftCatalogue.Get(id).Gauge * 0.5f;
            var position = alongX
                ? new Vector3(along, GondolaLiftCatalogue.StationCableHeight, side)
                : new Vector3(side, GondolaLiftCatalogue.StationCableHeight, along);

            var cabin = new GameObject("Thumbnail Cabin");
            cabin.transform.SetParent(model.transform, false);
            cabin.transform.localPosition = position;
            cabin.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = cabin.AddComponent<MeshRenderer>();
            var materials = new Material[mesh.subMeshCount];
            for (var i = 0; i < materials.Length; i++)
            {
                materials[i] = i == kit.RoofSubmesh ? info.Roof : i == kit.WindowSubmesh ? info.Glass : info.Palette;
            }

            renderer.sharedMaterials = materials;
            var colour = id == GondolaLiftCatalogue.Gondola10Id ? 1 : 0; // Blue : Red
            if (info.ColourOffsets != null && info.ColourOffsets.Length > colour && kit.BodySubmesh < materials.Length)
            {
                var offset = info.ColourOffsets[colour];
                var block = new MaterialPropertyBlock();
                block.SetVector("_BaseMap_ST", new Vector4(1f, 1f, offset.x, offset.y));
                renderer.SetPropertyBlock(block, kit.BodySubmesh);
            }
        }

        // --- models -----------------------------------------------------------------------------------------------

        /// <summary>A new instance of the model of <paramref name="id"/>, or null when no prefab has it.</summary>
        private static GameObject Instantiate(string id)
        {
            var prefab = PrefabOf(id);
            if (prefab != null)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                if (instance.TryGetComponent<ServiceBuildingView>(out var service))
                {
                    var set = AssetDatabase.LoadAssetAtPath<ServiceBuildingPrefabSet>(ServiceSetPath);
                    if (set != null && set.Vehicles != null)
                    {
                        service.SpawnVehicles(set.Vehicles);
                    }
                }

                return instance;
            }

            if (Mogul.Simulation.Accommodation.Hotels.HotelCatalogue.TryGet(id, out var hotel))
            {
                // A hotel has no prefab: it is assembled from the kit set, in its smallest layout (game-play-hotel-build-tool D7).
                var kit = AssetDatabase.LoadAssetAtPath<Mogul.Presentation.Buildings.Hotels.HotelKitSet>(Buildings.HotelContent.KitSetPath);
                if (kit == null)
                {
                    return null;
                }

                var go = new GameObject(id);
                go.AddComponent<Mogul.Presentation.Buildings.Hotels.HotelView>().Configure(kit,
                    new Mogul.Simulation.Accommodation.Hotels.HotelLayout(hotel, Mogul.Simulation.Accommodation.Hotels.HotelShape.Straight));
                return go;
            }

            var lotType = ParkingLotTypes.Find(id);
            if (lotType != null)
            {
                // The lot has no prefab: it is built from code over the ground (ParkingLotView), at its type's default size.
                var field = new HeightField(21, 21, 10f);
                var view = ParkingLotView.Create(null, lotType.Name);
                view.Build(field, BaseProfile, new float2(100f, 100f), 0f, lotType.DefaultSizeM);
                var root = view.gameObject;
                root.transform.position -= new Vector3(100f, BaseProfile.ToWorldY(field.AltitudeAt(100f, 100f)), 100f);
                return root;
            }

            return null;
        }

        /// <summary>The prefab of <paramref name="id"/>: a building of a prefab set, or a lift's base station.</summary>
        private static GameObject PrefabOf(string id)
        {
            GameObject Of(Component c) => c != null ? c.gameObject : null;

            var apartments = AssetDatabase.LoadAssetAtPath<ApartmentPrefabSet>(ApartmentSetPath);
            var found = apartments != null ? Of(Safe(() => apartments.Get(id))) : null;
            if (found != null)
            {
                return found;
            }

            var lodging = AssetDatabase.LoadAssetAtPath<LodgingPrefabSet>(LodgingSetPath);
            found = lodging != null ? Of(Safe(() => lodging.Get(id))) : null;
            if (found != null)
            {
                return found;
            }

            var retail = AssetDatabase.LoadAssetAtPath<RetailPrefabSet>(RetailSetPath);
            found = retail != null ? Of(Safe(() => retail.Get(id))) : null;
            if (found != null)
            {
                return found;
            }

            var amenities = AssetDatabase.LoadAssetAtPath<AmenityPrefabSet>(AmenitySetPath);
            found = amenities != null ? Of(Safe(() => amenities.Get(id))) : null;
            if (found != null)
            {
                return found;
            }

            var venues = AssetDatabase.LoadAssetAtPath<VenuePrefabSet>(VenueSetPath);
            found = venues != null ? Of(Safe(() => venues.Get(id))) : null;
            if (found != null)
            {
                return found;
            }

            var services = AssetDatabase.LoadAssetAtPath<ServiceBuildingPrefabSet>(ServiceSetPath);
            found = services != null ? Of(services.Get(id)) : null;
            if (found != null)
            {
                return found;
            }

            var school = AssetDatabase.LoadAssetAtPath<SkiSchoolPrefabSet>(SkiSchoolSetPath);
            if (school != null && id == SkiSchoolCatalogue.SkiGardenId)
            {
                return Of(school.Garden);
            }

            if (school != null && id == SkiSchoolCatalogue.SkiSchoolId)
            {
                return Of(school.School);
            }

            var tow = AssetDatabase.LoadAssetAtPath<TowLiftPrefabSet>(TowSetPath);
            var kit = tow != null ? tow.Get(id) : null;
            if (kit != null)
            {
                return kit.BaseStation;
            }

            foreach (var chair in Mogul.Simulation.Lifts.Chair.ChairLiftCatalogue.All)
            {
                if (chair.Id == id)
                {
                    return AssetDatabase.LoadAssetAtPath<GameObject>($"{Prefabs}Lifts/Chair/ChairLift_{ModelName(chair.Id)}_BaseStation.prefab");
                }
            }

            foreach (var detachable in Mogul.Simulation.Lifts.Detachable.DetachableLiftCatalogue.All)
            {
                if (detachable.Id == id)
                {
                    return AssetDatabase.LoadAssetAtPath<GameObject>($"{Prefabs}Lifts/Detachable/Detachable_{ModelName(detachable.Id)}_BaseTerminal.prefab");
                }
            }

            if (id == GondolaLiftCatalogue.Gondola8Id)
            {
                return AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Lifts/Gondola/Gondola_Eight_BaseStation.prefab");
            }

            if (id == GondolaLiftCatalogue.Gondola10Id)
            {
                return AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Lifts/Gondola/Gondola_Ten_BaseStation.prefab");
            }

            foreach (var car in CableCarCatalogue.All)
            {
                if (car.Id == id)
                {
                    return AssetDatabase.LoadAssetAtPath<GameObject>($"{Prefabs}Lifts/CableCar/CableCar_{car.CabinSize}_BaseStation.prefab");
                }
            }

            return null;
        }

        /// <summary>"Double" for "lift.chair.double": the part of a chairlift's prefab names that names the type.</summary>
        private static string ModelName(string id)
        {
            var last = id.Substring(id.LastIndexOf('.') + 1);
            return char.ToUpperInvariant(last[0]) + last.Substring(1);
        }

        /// <summary>Prefab sets throw or return null for an id they don't know; both mean "not here".</summary>
        private static T Safe<T>(Func<T> get) where T : class
        {
            try
            {
                return get();
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>LOD0 only, no impostors, snow off (game-ui-build-cards design §5).</summary>
        private static void PrepareModel(GameObject model)
        {
            foreach (var group in model.GetComponentsInChildren<LODGroup>(true))
            {
                group.ForceLOD(0);
            }

            foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                var name = renderer.name;
                if (name.EndsWith("_LOD1", StringComparison.Ordinal) || name.EndsWith("_LOD2", StringComparison.Ordinal)
                    || name.IndexOf("Impostor", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    renderer.enabled = false;
                }
            }

            // Snow lit materials in the global mode (lift stations) take their base snow from the material: zero it.
            var block = new MaterialPropertyBlock();
            foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                renderer.GetPropertyBlock(block);
                block.SetFloat("_BaseSnow", 0f);
                block.SetFloat("_FixedCoverage", 0f);
                renderer.SetPropertyBlock(block);
            }

            // Every building view has SetSnowLevelOverride(BuildingSnowLevel?).
            foreach (var behaviour in model.GetComponentsInChildren<MonoBehaviour>(true))
            {
                var method = behaviour.GetType().GetMethod("SetSnowLevelOverride", BindingFlags.Public | BindingFlags.Instance,
                    null, new[] { typeof(BuildingSnowLevel?) }, null);
                method?.Invoke(behaviour, new object[] { (BuildingSnowLevel?)BuildingSnowLevel.None });
            }
        }

        private static Bounds BoundsOf(GameObject model)
        {
            var renderers = model.GetComponentsInChildren<Renderer>(false).Where(r => r.enabled).ToArray();
            if (renderers.Length == 0)
            {
                return new Bounds(Vector3.zero, Vector3.zero);
            }

            var bounds = renderers[0].bounds;
            foreach (var r in renderers.Skip(1))
            {
                bounds.Encapsulate(r.bounds);
            }

            return bounds;
        }

        // --- camera and image -------------------------------------------------------------------------------------

        /// <summary>The camera at the fixed view, far enough for the model's bounding sphere to fill about 90 % of the picture.</summary>
        private static void Frame(Camera camera, Bounds bounds)
        {
            var elevation = ElevationDegrees * Mathf.Deg2Rad;
            var yaw = YawDegrees * Mathf.Deg2Rad;
            // Models face +Z: the camera stands in front of them, turned 30° to the side and 35° up.
            var towardsCamera = new Vector3(Mathf.Sin(yaw) * Mathf.Cos(elevation), Mathf.Sin(elevation), Mathf.Cos(yaw) * Mathf.Cos(elevation));
            var radius = bounds.extents.magnitude;
            var distance = radius / Mathf.Sin(FieldOfViewDegrees * 0.5f * Mathf.Deg2Rad) * 1.02f;
            camera.transform.position = bounds.center + towardsCamera * distance;
            camera.transform.rotation = Quaternion.LookRotation(-towardsCamera, Vector3.up);
            camera.nearClipPlane = Mathf.Max(0.05f, distance - radius * 1.5f);
            camera.farClipPlane = distance + radius * 1.5f;
        }

        private static Color32[] RenderOver(Camera camera, Color background, int size)
        {
            camera.backgroundColor = background;
            var rt = RenderTexture.GetTemporary(size, size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var previous = RenderTexture.active;
            try
            {
                camera.targetTexture = rt;
                camera.aspect = 1f;
                camera.Render(); // twice: the first render after a material change can miss a shader variant
                camera.Render();
                RenderTexture.active = rt;
                var read = new Texture2D(size, size, TextureFormat.RGBA32, false);
                read.ReadPixels(new Rect(0, 0, size, size), 0, 0);
                read.Apply();
                var pixels = read.GetPixels32();
                Object.DestroyImmediate(read);
                return pixels;
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(rt);
            }
        }

        /// <summary>
        /// The model over the sky gradient (rows run bottom to top), per channel: what shows of the background is the
        /// difference between the white and the black render, so <c>out = black + (white − black) × sky</c>.
        /// </summary>
        private static Color32[] OverSky(Color32[] overBlack, Color32[] overWhite, int size)
        {
            var result = new Color32[overBlack.Length];
            for (var y = 0; y < size; y++)
            {
                Color sky = Color.Lerp(SkyBottom, SkyTop, y / (float)(size - 1));
                for (var x = 0; x < size; x++)
                {
                    var i = y * size + x;
                    var a = overBlack[i];
                    var b = overWhite[i];
                    result[i] = new Color32(Blend(a.r, b.r, sky.r), Blend(a.g, b.g, sky.g), Blend(a.b, b.b, sky.b), 255);
                }
            }

            return result;
        }

        private static byte Blend(byte overBlack, byte overWhite, float sky)
        {
            var shows = Mathf.Max(0, overWhite - overBlack);
            return (byte)Mathf.Clamp(Mathf.RoundToInt(overBlack + shows * sky), 0, 255);
        }

        private static Color32[] Downsample(Color32[] pixels, int size, int factor)
        {
            var outSize = size / factor;
            var result = new Color32[outSize * outSize];
            var n = factor * factor;
            for (var y = 0; y < outSize; y++)
            {
                for (var x = 0; x < outSize; x++)
                {
                    int r = 0, g = 0, b = 0;
                    for (var dy = 0; dy < factor; dy++)
                    {
                        for (var dx = 0; dx < factor; dx++)
                        {
                            var c = pixels[(y * factor + dy) * size + x * factor + dx];
                            r += c.r;
                            g += c.g;
                            b += c.b;
                        }
                    }

                    result[y * outSize + x] = new Color32((byte)(r / n), (byte)(g / n), (byte)(b / n), 255);
                }
            }

            return result;
        }

        /// <summary>A UI picture: sRGB sprite-ready texture, no mipmaps, clamped, compressed.</summary>
        private static void ConfigureImport(string path)
        {
            if (AssetImporter.GetAtPath(path) is TextureImporter importer)
            {
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = true;
                importer.alphaSource = TextureImporterAlphaSource.None;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Bilinear;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.maxTextureSize = Size;
                importer.textureCompression = TextureImporterCompression.Compressed;
                importer.SaveAndReimport();
            }
        }
    }
}
