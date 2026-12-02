using Mogul.Simulation.Snow;
using UnityEditor;
using UnityEngine;

namespace Mogul.Editor.Buildings
{
    /// <summary>
    /// Shared apartment content (apartment design §4): the four roof materials on Mogul/SnowLit in the FIXED
    /// snow mode, one per snow level. Apartment FBX roof slots are named <see cref="BlenderRoofMaterial"/> and
    /// import as the Moderate material; ApartmentView swaps between the four.
    /// </summary>
    public static class ApartmentContent
    {
        public const string MaterialsFolder = "Assets/Mogul/Content/Materials/";
        public const string BlenderRoofMaterial = "MogulApartmentRoof";
        public const string FixedKeyword = "_SNOWMODE_FIXED";

        /// <summary>Slate, from the palette.</summary>
        public const string RoofHex = "3d4a57";

        public static string RoofMaterialPath(ApartmentSnowLevel level) => $"{MaterialsFolder}ApartmentRoof_{level}.mat";

        public static float Coverage(ApartmentSnowLevel level) => level switch
        {
            ApartmentSnowLevel.None => 0f,
            ApartmentSnowLevel.Light => 0.35f,
            _ => 1f,
        };

        [MenuItem("Mogul/Apartments/Create roof materials")]
        public static void EnsureRoofMaterials()
        {
            ColorUtility.TryParseHtmlString("#" + RoofHex, out var colour);
            foreach (ApartmentSnowLevel level in System.Enum.GetValues(typeof(ApartmentSnowLevel)))
            {
                var path = RoofMaterialPath(level);
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                var created = material == null;
                if (created)
                {
                    material = new Material(Shader.Find("Mogul/SnowLit")) { name = $"ApartmentRoof_{level}" };
                }

                material.SetColor("_BaseColor", colour);
                material.SetFloat("_BaseSnow", 0f);
                material.SetFloat("_FixedCoverage", Coverage(level));
                material.SetFloat(FixedKeyword, 1f);
                material.EnableKeyword(FixedKeyword);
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
    }
}
