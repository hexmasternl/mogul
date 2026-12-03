using Mogul.Simulation.Snow;
using UnityEditor;
using UnityEngine;

namespace Mogul.Editor.Buildings
{
    /// <summary>
    /// Content shared by apartments and hotels (hotel design §7): the four roof materials on Mogul/SnowLit in the
    /// FIXED snow mode, one per <see cref="BuildingSnowLevel"/>. Building FBX roof slots named
    /// <see cref="BlenderRoofMaterial"/> (or the apartments' older <see cref="ApartmentContent.BlenderRoofMaterial"/>)
    /// import as the Moderate material; the building views swap between the four.
    /// </summary>
    public static class BuildingContent
    {
        public const string MaterialsFolder = "Assets/Mogul/Content/Materials/";
        public const string BlenderRoofMaterial = "MogulBuildingRoof";
        public const string FixedKeyword = "_SNOWMODE_FIXED";

        /// <summary>Slate, from the palette.</summary>
        public const string RoofHex = "3d4a57";

        public static string RoofMaterialPath(BuildingSnowLevel level) => $"{MaterialsFolder}BuildingRoof_{level}.mat";

        public static float Coverage(BuildingSnowLevel level) => level switch
        {
            BuildingSnowLevel.None => 0f,
            BuildingSnowLevel.Light => 0.35f,
            _ => 1f,
        };

        /// <summary>The four roof materials, None to Heavy.</summary>
        public static Material[] LoadRoofMaterials()
        {
            var levels = (BuildingSnowLevel[])System.Enum.GetValues(typeof(BuildingSnowLevel));
            var result = new Material[levels.Length];
            foreach (var level in levels)
            {
                result[(int)level] = AssetDatabase.LoadAssetAtPath<Material>(RoofMaterialPath(level));
            }

            return result;
        }

        [MenuItem("Mogul/Buildings/Create roof materials")]
        public static void EnsureRoofMaterials()
        {
            ColorUtility.TryParseHtmlString("#" + RoofHex, out var colour);
            foreach (BuildingSnowLevel level in System.Enum.GetValues(typeof(BuildingSnowLevel)))
            {
                var path = RoofMaterialPath(level);
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                var created = material == null;
                if (created)
                {
                    material = new Material(Shader.Find("Mogul/SnowLit")) { name = $"BuildingRoof_{level}" };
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
