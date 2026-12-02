using Mogul.Simulation.Snow;

namespace Mogul.Editor.Buildings
{
    /// <summary>
    /// Apartment content (apartment design §4). The roof materials are the shared building ones
    /// (<see cref="BuildingContent"/>); apartment FBX roof slots keep their Blender name
    /// <see cref="BlenderRoofMaterial"/> and import as the Moderate material.
    /// </summary>
    public static class ApartmentContent
    {
        public const string MaterialsFolder = BuildingContent.MaterialsFolder;
        public const string BlenderRoofMaterial = "MogulApartmentRoof";
        public const string FixedKeyword = BuildingContent.FixedKeyword;
        public const string RoofHex = BuildingContent.RoofHex;

        public static string RoofMaterialPath(BuildingSnowLevel level) => BuildingContent.RoofMaterialPath(level);

        public static float Coverage(BuildingSnowLevel level) => BuildingContent.Coverage(level);

        public static void EnsureRoofMaterials() => BuildingContent.EnsureRoofMaterials();
    }
}
