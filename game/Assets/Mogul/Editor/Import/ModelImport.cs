using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;

namespace Mogul.Editor.Import
{
    /// <summary>
    /// Import rules for the Blender exports in Content/Models (art/blender/mogul_blender.py): metres at
    /// scale 1, no imported cameras or lights, and the "MogulPalette" material remapped to the shared
    /// palette material. Also keeps the palette texture crisp (point filtered, uncompressed).
    /// </summary>
    public sealed class ModelImport : AssetPostprocessor
    {
        public const string ModelsFolder = "Assets/Mogul/Content/Models/";
        public const string PaletteTexturePath = "Assets/Mogul/Content/Textures/MogulPalette.png";
        public const string PaletteMaterialPath = "Assets/Mogul/Content/Materials/MogulPalette.mat";
        public const string PaletteMaterialName = "MogulPalette";
        public const string ImpostorTexturePath = "Assets/Mogul/Content/Textures/TreeImpostors.png";
        public const string ImpostorMaterialPath = "Assets/Mogul/Content/Materials/MogulImpostor.mat";
        public const string ImpostorMaterialName = "MogulImpostor";
        public const string NatureFolder = ModelsFolder + "Nature/";
        public const string NaturePrefabFolder = "Assets/Mogul/Content/Prefabs/Nature/";
        public const string BuildingsFolder = ModelsFolder + "Buildings/";
        public const string BuildingPrefabFolder = "Assets/Mogul/Content/Prefabs/Buildings/";
        public const string LiftsFolder = ModelsFolder + "Lifts/";
        public const string GondolaFolder = LiftsFolder + "Gondola/";
        public const string DetachableFolder = LiftsFolder + "Detachable/";
        public const string HotelsFolder = BuildingsFolder + "Hotels/";
        public const string SkiSchoolFolder = ModelsFolder + "Services/SkiSchool/";
        public const string VisitorsFolder = ModelsFolder + "Characters/Visitors/";
        public const string TestModelsFolder = ModelsFolder + "Test/";
        public const string VisitorGearPath = VisitorsFolder + "VisitorGear.fbx";
        public const string VisitorClipsPath = VisitorsFolder + "VisitorClips.fbx";
        public const string MaterialsFolder = "Assets/Mogul/Content/Materials/";

        /// <summary>The shared body material of converted models (game-art-detail-foundation design D2, D4).</summary>
        public const string DetailMaterialName = "MogulPaletteDetail";

        public const string DetailMaterialPath = MaterialsFolder + DetailMaterialName + ".mat";
        public const string DetailShaderName = "Mogul/PaletteDetail";

        /// <summary>The Blender review materials of converted models: <c>MogulDetail_&lt;kind&gt;</c> (mogul_blender.detail_material).</summary>
        public const string BlenderDetailMaterialPrefix = "MogulDetail_";

        /// <summary>Kinds Blender knows that have no atlas slice of their own (mogul_blender.EXTRA_KINDS); rendered plain.</summary>
        public static readonly string[] BlenderOnlyKinds = { "ice", "lit" };

        /// <summary>Every kind whose <c>MogulDetail_&lt;kind&gt;</c> material remaps to the detail material.</summary>
        public static string[] DetailKindNames()
        {
            var table = AssetDatabase.LoadAssetAtPath<Presentation.Detail.DetailKinds>(DetailAtlasImport.KindsAssetPath);
            var names = new System.Collections.Generic.List<string>(BlenderOnlyKinds);
            if (table != null)
            {
                foreach (var e in table.Entries)
                {
                    names.Add(e.Name);
                }
            }

            return names.ToArray();
        }

        /// <summary>
        /// True when the FBX file names a detail material (a converted model): the material names are stored as plain
        /// text in the binary FBX, so this is known before the import starts.
        /// </summary>
        public static bool UsesDetailMaterials(string path)
        {
            if (!System.IO.File.Exists(path))
            {
                return false;
            }

            var bytes = System.IO.File.ReadAllBytes(path);
            return Contains(bytes, BlenderDetailMaterialPrefix) || Contains(bytes, Buildings.BuildingContent.BlenderRoofDetailMaterial);
        }

        private static bool Contains(byte[] bytes, string text)
        {
            var pattern = System.Text.Encoding.ASCII.GetBytes(text);
            for (var i = 0; i <= bytes.Length - pattern.Length; i++)
            {
                var j = 0;
                while (j < pattern.Length && bytes[i + j] == pattern[j])
                {
                    j++;
                }

                if (j == pattern.Length)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The model of a visitor character, named from its catalogue id: <c>visitor.female.ski.01</c> is
        /// <c>Visitor_female_ski_01.fbx</c> (rig plus the <c>_LOD0</c>, <c>_LOD1</c> and <c>_LOD2</c> skinned meshes).
        /// </summary>
        public static string VisitorModelPath(string characterId) =>
            characterId.StartsWith("staff.")
                ? VisitorsFolder + "Staff_" + characterId.Substring("staff.".Length).Replace('.', '_') + ".fbx" // staff.worker.male: Staff_worker_male.fbx
                : VisitorsFolder + "Visitor_" + characterId.Substring("visitor.".Length).Replace('.', '_') + ".fbx";

        /// <summary>Roof materials on Mogul/SnowLit, by Blender material name, with their base colour (palette).</summary>
        public static readonly (string Name, string Hex)[] RoofMaterials =
        {
            ("MogulRoofSlate", "3d4a57"),
            ("MogulRoofTimber", "5e3b1e"),
        };

        /// <summary>Standing snow on shack roofs at the start (SnowCoverage.ShackBaseSnow).</summary>
        public const float RoofBaseSnow = 0.5f;

        /// <summary>Buildings: LOD0 up close, LOD1 until culled (an 8 m hut at about 2.5 km).</summary>
        public static readonly float[] BuildingLodHeights = { 0.06f, 0.002f };

        /// <summary>Lift stations and parts: LOD0 up close, LOD1 until culled (a 7 m station at about 2 km).</summary>
        public static readonly float[] LiftLodHeights = { 0.05f, 0.002f };

        public static string RoofMaterialPath(string name) => MaterialsFolder + name + ".mat";

        /// <summary>The shared tinted see-through glass of the cable car cabins, by Blender material name.</summary>
        public const string CoverMaterialName = "MogulCoverGlass";

        /// <summary>
        /// The see-through chair cover material of the detachable chairlifts, by Blender material name: their own
        /// smoked grey, so the cable car keeps its orange-tinted MogulCoverGlass (game-art-detail-detachable-lifts D6).
        /// </summary>
        public const string ChairCoverMaterialName = "MogulChairCover";

        /// <summary>The shared tinted see-through gondola cabin window material, by Blender material name.</summary>
        public const string CabinGlassMaterialName = "MogulCabinGlass";

        public const string CabinGlassMaterialPath = MaterialsFolder + CabinGlassMaterialName + ".mat";

        /// <summary>
        /// The gondola cabin body (art/blender/lifts/gondola): its own submesh in Blender so the view can draw it
        /// with a palette offset per cabin colour; it imports as the shared palette material.
        /// </summary>
        public const string CabinBodyMaterialName = "MogulCabinBody";

        /// <summary>Blue-grey, partly see-through (sRGB, alpha).</summary>
        public static readonly Color CabinGlassColour = new Color(0.16f, 0.24f, 0.31f, 0.38f);

        public const string CoverMaterialPath = MaterialsFolder + CoverMaterialName + ".mat";

        /// <summary>Smoked orange, partly see-through (sRGB, alpha).</summary>
        public static readonly Color CoverColour = new Color(0.78f, 0.36f, 0.1f, 0.42f);

        public const string ChairCoverMaterialPath = MaterialsFolder + ChairCoverMaterialName + ".mat";

        /// <summary>Neutral smoked grey, partly see-through (sRGB, alpha; game-art-detail-detachable-lifts design D6).</summary>
        public static readonly Color ChairCoverColour = new Color(0.36f, 0.33f, 0.3f, 0.5f);

        /// <summary>
        /// Screen-relative heights where each LOD hands over: full model up close, LOD1 in the middle
        /// distance, the crossed-quad impostor far away (a 15 m tree is about 0.02 of the screen at 400 m).
        /// </summary>
        public static readonly float[] NatureLodHeights = { 0.2f, 0.025f, 0.002f };

        /// <summary>
        /// Rocks have no impostor: LOD0 up close, then LOD1 until it is culled (a 2 m boulder at about 850 m).
        /// </summary>
        public static readonly float[] RockLodHeights = { 0.05f, 0.002f };

        /// <summary>
        /// Small cover (shrubs and logs, game-art-detail-nature D5): LOD0 up close, LOD1, culled at a screen height of
        /// 0.01 (a 1.5 m shrub at about 250 m); no impostor.
        /// </summary>
        public static readonly float[] SmallCoverLodHeights = { 0.08f, 0.01f };

        /// <summary>Shrubs and fallen logs (art/blender/nature/small_cover.py).</summary>
        public static bool IsSmallCover(string path)
        {
            var name = System.IO.Path.GetFileNameWithoutExtension(path);
            return name.StartsWith("Shrub_") || name.StartsWith("Log_");
        }

        private void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(ModelsFolder) || assetImporter is not ModelImporter model)
            {
                return;
            }

            model.globalScale = 1f;
            model.useFileScale = true;
            model.bakeAxisConversion = true;
            model.importCameras = false;
            model.importLights = false;
            model.importAnimation = false;
            model.importBlendShapes = false;
            // The lift view merges pole meshes, the hotel assembler merges kit pieces and the ski garden view drapes
            // its netting and conveyor over the terrain at run time.
            // Test models are fixtures whose channels the tests read (game-art-detail-foundation 4.3).
            model.isReadable = assetPath.StartsWith(LiftsFolder) || assetPath.StartsWith(HotelsFolder) || assetPath.StartsWith(SkiSchoolFolder) ||
                               assetPath.StartsWith(TestModelsFolder);
            if (assetPath.StartsWith(VisitorsFolder))
            {
                // Visitors are skinned to the 28-bone rig; the clips file carries the animation takes. The editor
                // baker reads bone weights and samples the clips into the bone texture (task 4.2).
                model.animationType = ModelImporterAnimationType.Generic;
                model.importAnimation = assetPath == VisitorClipsPath;
                model.isReadable = true;
            }
            model.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            model.materialLocation = ModelImporterMaterialLocation.InPrefab;

            var palette = AssetDatabase.LoadAssetAtPath<Material>(PaletteMaterialPath);
            if (palette != null)
            {
                model.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), PaletteMaterialName), palette);
            }

            if (assetPath.StartsWith(GondolaFolder))
            {
                // The cabin body is its own submesh on the palette (the palette detail material once the kit is
                // converted, game-art-detail-gondolas 3.1); the windows take the shared cabin glass.
                var body = UsesDetailMaterials(assetPath) ? AssetDatabase.LoadAssetAtPath<Material>(DetailMaterialPath) : palette;
                if (body != null)
                {
                    model.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), CabinBodyMaterialName), body);
                }

                var cabinGlass = AssetDatabase.LoadAssetAtPath<Material>(CabinGlassMaterialPath);
                if (cabinGlass != null)
                {
                    model.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), CabinGlassMaterialName), cabinGlass);
                }
            }

            var impostor = AssetDatabase.LoadAssetAtPath<Material>(ImpostorMaterialPath);
            if (impostor != null)
            {
                model.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), ImpostorMaterialName), impostor);
            }

            foreach (var (name, _) in RoofMaterials)
            {
                var roof = AssetDatabase.LoadAssetAtPath<Material>(RoofMaterialPath(name));
                if (roof != null)
                {
                    model.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), name), roof);
                }
            }

            var cover = AssetDatabase.LoadAssetAtPath<Material>(CoverMaterialPath);
            if (cover != null)
            {
                model.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), CoverMaterialName), cover);
            }

            // Only the detachable chairs carry it, so no other model's import settings change.
            var chairCover = assetPath.StartsWith(DetachableFolder) ? AssetDatabase.LoadAssetAtPath<Material>(ChairCoverMaterialPath) : null;
            if (chairCover != null)
            {
                model.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), ChairCoverMaterialName), chairCover);
            }

            // Converted models (game-art-detail-foundation 3.4): every MogulDetail_<kind> review material is the one
            // shared detail material, MogulDetailRoof the Moderate detail roof. The shader builds its tangent frame
            // from the face normal, so such models import without tangents; UV sets and vertex colours are kept.
            // Only converted models get these remaps, so unconverted models' import settings stay byte for byte.
            if (UsesDetailMaterials(assetPath))
            {
                // Nature (game-art-detail-nature D2): trees, shrubs and logs take the one nature material (alpha
                // clip, snow coverage, shrub sink), rocks the snow-collecting rock material with no standing snow.
                var detail = AssetDatabase.LoadAssetAtPath<Material>(!assetPath.StartsWith(NatureFolder) ? DetailMaterialPath
                    : IsRock(assetPath) ? RockDetailMaterialPath : NatureMaterialPath);
                if (detail != null)
                {
                    foreach (var kind in DetailKindNames())
                    {
                        model.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), BlenderDetailMaterialPrefix + kind), detail);
                    }
                }

                var detailRoof = AssetDatabase.LoadAssetAtPath<Material>(
                    Buildings.BuildingContent.RoofDetailMaterialPath(Simulation.Snow.BuildingSnowLevel.Moderate));
                if (detailRoof != null)
                {
                    model.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), Buildings.BuildingContent.BlenderRoofDetailMaterial), detailRoof);
                }

                model.importTangents = ModelImporterTangents.None;
            }

            // Apartment and hotel roofs import as the shared Moderate roof material; the building views swap the
            // level at run time.
            var buildingRoof = AssetDatabase.LoadAssetAtPath<Material>(
                Buildings.BuildingContent.RoofMaterialPath(Simulation.Snow.BuildingSnowLevel.Moderate));
            if (buildingRoof != null)
            {
                model.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), Buildings.ApartmentContent.BlenderRoofMaterial), buildingRoof);
                model.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), Buildings.BuildingContent.BlenderRoofMaterial), buildingRoof);
            }
        }

        private void OnPostprocessModel(GameObject root)
        {
            var nature = assetPath.StartsWith(NatureFolder);
            var lifts = assetPath.StartsWith(LiftsFolder);
            if (!(nature || lifts || assetPath.StartsWith(BuildingsFolder)) || !root.TryGetComponent<LODGroup>(out var group))
            {
                return;
            }

            if (nature && UsesDetailMaterials(assetPath))
            {
                MergeSubmeshesByMaterial(root);
            }

            var lods = group.GetLODs();
            var heights = lifts ? LiftLodHeights : !nature ? BuildingLodHeights : IsSmallCover(assetPath) ? SmallCoverLodHeights
                : lods.Length == RockLodHeights.Length ? RockLodHeights : NatureLodHeights;
            for (var i = 0; i < lods.Length && i < heights.Length; i++)
            {
                lods[i].screenRelativeTransitionHeight = heights[i];
            }

            group.SetLODs(lods);
        }

        private void OnPreprocessTexture()
        {
            if (assetPath == ImpostorTexturePath && assetImporter is TextureImporter atlas)
            {
                atlas.textureType = TextureImporterType.Default;
                atlas.sRGBTexture = true;
                atlas.alphaIsTransparency = true;
                atlas.mipmapEnabled = true;
                atlas.wrapMode = TextureWrapMode.Clamp;
                atlas.filterMode = FilterMode.Bilinear;
                return;
            }

            if (assetPath != PaletteTexturePath || assetImporter is not TextureImporter texture)
            {
                return;
            }

            texture.textureType = TextureImporterType.Default;
            texture.sRGBTexture = true;
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.mipmapEnabled = true;
            texture.textureCompression = TextureImporterCompression.Uncompressed;
        }

        /// <summary>Creates the shared palette material (URP Lit over the palette) if it is missing.</summary>
        [MenuItem("Mogul/Create palette material")]
        public static Material EnsurePaletteMaterial()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>(PaletteMaterialPath);
            if (existing != null)
            {
                return existing;
            }

            var material = new Material(Shader.Find("Mogul/Palette")) { name = PaletteMaterialName }; // night lights (game-play-building-night-lights 3.1)
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(PaletteTexturePath));
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Smoothness", 0.1f);
            material.enableInstancing = true; // terrain trees batch only with instancing (task 9.1)
            AssetDatabase.CreateAsset(material, PaletteMaterialPath);
            AssetDatabase.SaveAssets();
            return material;
        }

        /// <summary>
        /// Creates or refreshes the shared detail material of converted models (game-art-detail-foundation design D4):
        /// Mogul/PaletteDetail over the palette and the two detail texture arrays, instanced.
        /// </summary>
        [MenuItem("Mogul/Create palette detail material")]
        public static Material EnsurePaletteDetailMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(DetailMaterialPath);
            var created = material == null;
            if (created)
            {
                material = new Material(Shader.Find(DetailShaderName)) { name = DetailMaterialName };
            }

            ApplyDetailTextures(material);
            material.SetColor("_BaseColor", Color.white);
            material.enableInstancing = true;
            if (created)
            {
                AssetDatabase.CreateAsset(material, DetailMaterialPath);
            }
            else
            {
                EditorUtility.SetDirty(material);
            }

            AssetDatabase.SaveAssets();
            return material;
        }

        public const string NatureMaterialName = "MogulNatureDetail";
        public const string NatureMaterialPath = MaterialsFolder + NatureMaterialName + ".mat";
        public const string RockDetailMaterialName = "MogulRockDetail";
        public const string RockDetailMaterialPath = MaterialsFolder + RockDetailMaterialName + ".mat";
        public const string NatureShaderName = "Mogul/SnowLitDetail";
        public const string AlphaClipKeyword = "_MOGUL_ALPHA_CLIP";

        /// <summary>
        /// The shared nature materials (game-art-detail-nature D2) on Mogul/SnowLitDetail (Mogul/PaletteDetail's surface
        /// plus the shared snow coverage): MogulNatureDetail for trees, shrubs and logs (alpha clip at 0.5, both faces,
        /// no standing snow beyond the modelled caps, the shrub sink) and MogulRockDetail for rocks (opaque, no standing
        /// snow, upward faces fill with new snow). Both are instanced and keep _BaseColor for the clearing highlight.
        /// </summary>
        public static void EnsureNatureMaterials()
        {
            foreach (var (path, name, clip) in new[] { (NatureMaterialPath, NatureMaterialName, true), (RockDetailMaterialPath, RockDetailMaterialName, false) })
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                var created = material == null;
                if (created)
                {
                    material = new Material(Shader.Find(NatureShaderName)) { name = name };
                }

                ApplyDetailTextures(material);
                material.SetColor("_BaseColor", Color.white);
                material.SetFloat("_BaseSnow", 0f);
                material.SetFloat("_AlphaClip", clip ? 1f : 0f);
                material.SetFloat("_Cutoff", 0.5f);
                material.SetFloat("_Cull", clip ? (float)UnityEngine.Rendering.CullMode.Off : (float)UnityEngine.Rendering.CullMode.Back);
                if (clip)
                {
                    material.EnableKeyword(AlphaClipKeyword);
                }
                else
                {
                    material.DisableKeyword(AlphaClipKeyword);
                }

                material.enableInstancing = true;
                if (created)
                {
                    AssetDatabase.CreateAsset(material, path);
                }
                else
                {
                    EditorUtility.SetDirty(material);
                }
            }

            AssetDatabase.SaveAssets();
        }

        /// <summary>Re-imports the test fixtures in Models/Test (DetailSample, PaletteCube) under the current rules.</summary>
        [MenuItem("Mogul/Reimport test models")]
        public static void ReimportTestModels()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { TestModelsFolder.TrimEnd('/') }))
            {
                AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guid), ImportAssetOptions.ForceUpdate);
            }
        }

        /// <summary>The palette and the two detail arrays, shared by the body and the roof detail materials.</summary>
        public static void ApplyDetailTextures(Material material)
        {
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(PaletteTexturePath));
            material.SetTexture("_DetailMap", AssetDatabase.LoadAssetAtPath<Texture2DArray>(DetailAtlasImport.TintPath));
            material.SetTexture("_DetailNormalMap", AssetDatabase.LoadAssetAtPath<Texture2DArray>(DetailAtlasImport.NormalPath));
        }

        /// <summary>Creates the tree impostor material (URP Unlit, alpha-clipped, both faces) if it is missing.</summary>
        public static Material EnsureImpostorMaterial()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>(ImpostorMaterialPath);
            if (existing != null)
            {
                return existing;
            }

            var material = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = ImpostorMaterialName };
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(ImpostorTexturePath));
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_AlphaClip", 1f);
            material.SetFloat("_Cutoff", 0.5f);
            material.EnableKeyword("_ALPHATEST_ON");
            material.SetFloat("_Cull", 0f);
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            material.enableInstancing = true;
            AssetDatabase.CreateAsset(material, ImpostorMaterialPath);
            AssetDatabase.SaveAssets();
            return material;
        }

        /// <summary>Creates the cable car's cover glass material if it is missing (see <see cref="EnsureTransparent"/>).</summary>
        public static Material EnsureCoverMaterial() => EnsureTransparent(CoverMaterialName, CoverMaterialPath, CoverColour);

        /// <summary>Creates the detachable chairs' cover material if it is missing (see <see cref="EnsureTransparent"/>).</summary>
        public static Material EnsureChairCoverMaterial() =>
            EnsureTransparent(ChairCoverMaterialName, ChairCoverMaterialPath, ChairCoverColour);

        /// <summary>
        /// Creates a cover material if it is missing: URP Lit, transparent (alpha blended, no depth write),
        /// both faces, low smoothness, no shadow caster pass, so the covers tint the view without casting shadows.
        /// </summary>
        private static Material EnsureTransparent(string name, string path, Color colour)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
            {
                return existing;
            }

            var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
            material.SetColor("_BaseColor", colour);
            material.SetFloat("_Smoothness", 0.25f);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            material.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_Cull", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            material.SetShaderPassEnabled("ShadowCaster", false);
            material.enableInstancing = true;
            AssetDatabase.CreateAsset(material, path);
            AssetDatabase.SaveAssets();
            return material;
        }

        /// <summary>
        /// Creates the gondola cabin window material if it is missing: like the chair cover (URP Lit, alpha blended,
        /// no depth write, both faces, no shadows), tinted blue-grey so riders show through the windows.
        /// </summary>
        public const string VehicleLampMaterialName = "VehicleLamp";
        public const string VehicleLampMaterialPath = MaterialsFolder + VehicleLampMaterialName + ".mat";

        /// <summary>
        /// The one shared lit lamp material of the service vehicles (game-art-detail-service-vehicles design 5): the
        /// palette texel of each lens drawn unlit at full strength (white heads and work lights, red tails, amber beacon),
        /// instanced. <see cref="Mogul.Presentation.Buildings.Services.ServiceVehicleView.SetLamps"/> swaps a vehicle's
        /// lamp objects between it and the shared detail material; it adds no real-time light.
        /// </summary>
        public static Material EnsureVehicleLampMaterial()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>(VehicleLampMaterialPath);
            if (existing != null)
            {
                return existing;
            }

            var material = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = VehicleLampMaterialName };
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(PaletteTexturePath));
            material.SetColor("_BaseColor", Color.white);
            material.SetShaderPassEnabled("ShadowCaster", false);
            material.enableInstancing = true;
            AssetDatabase.CreateAsset(material, VehicleLampMaterialPath);
            AssetDatabase.SaveAssets();
            return material;
        }

        public static Material EnsureCabinGlassMaterial()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>(CabinGlassMaterialPath);
            if (existing != null)
            {
                return existing;
            }

            var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = CabinGlassMaterialName };
            material.SetColor("_BaseColor", CabinGlassColour);
            material.SetFloat("_Smoothness", 0.7f);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            material.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_Cull", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            material.SetShaderPassEnabled("ShadowCaster", false);
            material.enableInstancing = true;
            AssetDatabase.CreateAsset(material, CabinGlassMaterialPath);
            AssetDatabase.SaveAssets();
            return material;
        }

        /// <summary>Creates the SnowLit roof materials (base colour, standing snow 0.5) if they are missing.</summary>
        public static void EnsureRoofMaterials()
        {
            foreach (var (name, hex) in RoofMaterials)
            {
                if (AssetDatabase.LoadAssetAtPath<Material>(RoofMaterialPath(name)) != null)
                {
                    continue;
                }

                ColorUtility.TryParseHtmlString("#" + hex, out var colour);
                var material = new Material(Shader.Find("Mogul/SnowLit")) { name = name };
                material.SetColor("_BaseColor", colour);
                material.SetFloat("_BaseSnow", RoofBaseSnow);
                material.enableInstancing = true;
                AssetDatabase.CreateAsset(material, RoofMaterialPath(name));
            }

            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// Creates the shared materials, re-imports the nature and building models so they pick them up, and
        /// saves one LODGroup prefab per model in Content/Prefabs/{Nature,Buildings}. Trees and rocks are the
        /// terrain's tree prototypes; the shacks are placed as prefab instances.
        /// </summary>
        [MenuItem("Mogul/Build model prefabs")]
        public static void BuildModelPrefabs()
        {
            EnsurePaletteMaterial();
            EnsurePaletteDetailMaterial();
            EnsureNatureMaterials();
            EnsureImpostorMaterial();
            EnsureRoofMaterials();
            EnsureCoverMaterial();
            EnsureChairCoverMaterial();

            BuildPrefabs(NatureFolder, NaturePrefabFolder);
            BuildPrefabs(BuildingsFolder, BuildingPrefabFolder);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Palette cells per side (mogul_blender.CELLS).</summary>
        public const int PaletteCells = 8;

        /// <summary>Boulders and outcrops: two LODs, the rock detail material (game-art-detail-nature D4).</summary>
        public static bool IsRock(string path)
        {
            var name = System.IO.Path.GetFileNameWithoutExtension(path);
            return name.StartsWith("Boulder_") || name.StartsWith("Outcrop_");
        }

        /// <summary>
        /// Nature models remap every detail kind to the one nature (or rock) material, so their per-kind submeshes
        /// share it: merge them into one submesh per material, one instanced draw per LOD (game-art-detail-nature D7).
        /// </summary>
        private static void MergeSubmeshesByMaterial(GameObject root)
        {
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = filter.sharedMesh;
                var renderer = filter.GetComponent<MeshRenderer>();
                if (mesh == null || renderer == null || mesh.subMeshCount < 2)
                {
                    continue;
                }

                var materials = renderer.sharedMaterials;
                var order = new System.Collections.Generic.List<Material>();
                var groups = new System.Collections.Generic.Dictionary<Material, System.Collections.Generic.List<int>>();
                for (var s = 0; s < mesh.subMeshCount && s < materials.Length; s++)
                {
                    var key = materials[s];
                    if (key == null)
                    {
                        return;
                    }

                    if (!groups.TryGetValue(key, out var list))
                    {
                        groups[key] = list = new System.Collections.Generic.List<int>();
                        order.Add(key);
                    }

                    list.AddRange(mesh.GetTriangles(s));
                }

                if (order.Count == mesh.subMeshCount)
                {
                    continue;
                }

                mesh.subMeshCount = order.Count;
                for (var k = 0; k < order.Count; k++)
                {
                    mesh.SetTriangles(groups[order[k]], k, true);
                }

                renderer.sharedMaterials = order.ToArray();
            }
        }

        /// <summary>Batch mode: the nature materials and the Nature prefabs only (trees, rocks, small cover; game-art-detail-nature 3.6).</summary>
        public static void BuildNaturePrefabs()
        {
            EnsureNatureMaterials();
            EnsureImpostorMaterial();
            BuildPrefabs(NatureFolder, NaturePrefabFolder);
            AssetDatabase.SaveAssets();
        }

        private static void BuildPrefabs(string modelFolder, string prefabFolder)
        {
            System.IO.Directory.CreateDirectory(prefabFolder);
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { modelFolder.TrimEnd('/') }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.Substring(modelFolder.Length).Contains("/"))
                {
                    continue; // subfolders (Apartments, Lifts, ...) have their own prefab builders
                }

                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
                PrefabUtility.SaveAsPrefabAsset(instance, prefabFolder + model.name + ".prefab");
                Object.DestroyImmediate(instance);
            }
        }
    }
}
