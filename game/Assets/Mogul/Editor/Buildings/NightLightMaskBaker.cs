using System.Linq;
using Mogul.Presentation.Buildings;
using Mogul.Presentation.Buildings.FoodAndDrink;
using Mogul.Presentation.Buildings.Lodging;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Services.FoodAndDrink;
using UnityEditor;
using UnityEngine;

namespace Mogul.Editor.Buildings
{
    /// <summary>
    /// Bakes the night-light window masks of the impostor atlases of the buildings with night lights (apartments,
    /// lodgings, food and drink venues; game-play-building-night-lights task 4.1) from their existing prefabs, and
    /// moves their impostor materials onto Mogul/BuildingImpostor. Run again after rebuilding those prefabs. Hotels have
    /// no baked impostor (their far level is a generated box) and so no mask.
    /// Batch: <c>-executeMethod Mogul.Editor.Buildings.NightLightMaskBaker.BakeAll</c>.
    /// </summary>
    public static class NightLightMaskBaker
    {
        [MenuItem("Mogul/Night lights/Bake impostor window masks")]
        public static void BakeAll()
        {
            Apartments();
            Lodging();
            Venues();
        }

        public static int[] Apartments()
        {
            var set = AssetDatabase.LoadAssetAtPath<ApartmentPrefabSet>(ApartmentPrefabBuilder.PrefabSetPath);
            var prefabs = ApartmentCatalogue.All.Select(d => set.Get(d.Id).gameObject).ToArray();
            return Report("Apartments", BuildingImpostorBaker.BakeNightMasks(prefabs, ApartmentPrefabBuilder.Cell,
                ApartmentPrefabBuilder.Columns, ApartmentPrefabBuilder.Rows, ApartmentPrefabBuilder.CellSize,
                ApartmentPrefabBuilder.AtlasPath, ApartmentPrefabBuilder.ImpostorMaterialPath));
        }

        public static int[] Lodging()
        {
            var set = AssetDatabase.LoadAssetAtPath<LodgingPrefabSet>(LodgingPrefabBuilder.SetPath);
            var prefabs = LodgingPrefabBuilder.Designs.Select(d => set.Get(d.Id).gameObject).ToArray();
            return Report("Lodging", BuildingImpostorBaker.BakeNightMasks(prefabs, LodgingPrefabBuilder.Cell,
                LodgingPrefabBuilder.Columns, LodgingPrefabBuilder.Rows, LodgingPrefabBuilder.CellSize,
                LodgingPrefabBuilder.AtlasPath, LodgingPrefabBuilder.ImpostorMaterialPath));
        }

        public static int[] Venues()
        {
            var set = AssetDatabase.LoadAssetAtPath<VenuePrefabSet>(VenuePrefabBuilder.PrefabSetPath);
            var prefabs = VenueCatalogue.All.Select(d => set.Get(d.Id).gameObject).ToArray();
            return Report("Venues", BuildingImpostorBaker.BakeNightMasks(prefabs, VenuePrefabBuilder.Cell,
                VenuePrefabBuilder.Columns, VenuePrefabBuilder.Rows, VenuePrefabBuilder.CellSize,
                VenuePrefabBuilder.AtlasPath, VenuePrefabBuilder.ImpostorMaterialPath));
        }

        private static int[] Report(string family, int[] lit)
        {
            Debug.Log($"[NightLights] {family} window mask pixels per design: {string.Join(", ", lit)}");
            return lit;
        }
    }
}
