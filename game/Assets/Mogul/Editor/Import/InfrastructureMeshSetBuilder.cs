using System.IO;
using System.Linq;
using Mogul.Presentation.Infrastructure;
using UnityEditor;
using UnityEngine;

namespace Mogul.Editor.Import
{
    /// <summary>
    /// Fills <see cref="InfrastructureMeshSet"/> (game-art-detail-infrastructure task 4.1) from the FBX files of
    /// art/blender/infrastructure/build_infrastructure.py in Content/Models/Infrastructure: per model the LOD0 and LOD1
    /// bodies and the Heavy snow caps, the shared palette detail material, and the anchors read from the meshes (the
    /// line-sign post top on the stops, the lamp lens). Menu <b>Mogul ▸ Content ▸ Build Infrastructure Mesh Set</b>, or
    /// <c>-executeMethod Mogul.Editor.Import.InfrastructureMeshSetBuilder.Build</c>.
    /// </summary>
    public static class InfrastructureMeshSetBuilder
    {
        public const string ModelFolder = ModelImport.ModelsFolder + "Infrastructure/";
        public const string AssetPath = "Assets/Mogul/Content/Resources/" + InfrastructureMeshSet.ResourcePath + ".asset";

        [MenuItem("Mogul/Content/Build Infrastructure Mesh Set")]
        public static void Build()
        {
            var set = AssetDatabase.LoadAssetAtPath<InfrastructureMeshSet>(AssetPath);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<InfrastructureMeshSet>();
                Directory.CreateDirectory(Path.GetDirectoryName(AssetPath)!);
                AssetDatabase.CreateAsset(set, AssetPath);
            }

            set.EdgePost = Model("Infra_EdgePost");
            set.LampPost = Model("Infra_LampPost");
            set.PayMachine = Model("Infra_PayMachine");
            set.EntranceSign = Model("Infra_EntranceSign");
            set.StopTimber = Model("Infra_BusStop_Timber");
            set.StopGlass = Model("Infra_BusStop_Glass");
            set.Detail = AssetDatabase.LoadAssetAtPath<Material>(ModelImport.DetailMaterialPath);
            if (set.StopTimber.Lod0 != null)
            {
                // The post is the stop's highest point (3 m, over the 2.6 m roof).
                var vertices = set.StopTimber.Lod0.vertices;
                var topY = vertices.Max(v => v.y);
                var ring = vertices.Where(v => v.y > topY - 0.01f).ToArray();
                set.LineSignTop = new Vector3(ring.Average(v => v.x), topY, ring.Average(v => v.z));
            }

            if (set.LampPost.Lod0 != null)
            {
                // The lens hangs off the arm, the side away from the mast where the mesh reaches farthest out.
                var b = set.LampPost.Lod0.bounds;
                var x = Mathf.Abs(b.max.x) > Mathf.Abs(b.min.x) ? 0.84f : -0.84f;
                set.LampHead = new Vector3(x, 5.97f, 0f);
            }

            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            Debug.Log($"[InfrastructureMeshSet] built: line sign top {set.LineSignTop}, lamp head {set.LampHead}, " +
                      $"complete {set.EdgePost.IsComplete && set.LampPost.IsComplete && set.PayMachine.IsComplete && set.EntranceSign.IsComplete && set.StopTimber.IsComplete && set.StopGlass.IsComplete}");
        }

        private static InfrastructureMeshSet.Model Model(string name)
        {
            var meshes = AssetDatabase.LoadAllAssetsAtPath(ModelFolder + name + ".fbx").OfType<Mesh>().ToArray();
            Mesh Find(string suffix) => meshes.FirstOrDefault(m => m.name == name + suffix);
            return new InfrastructureMeshSet.Model
            {
                Lod0 = Find("_LOD0"),
                Lod1 = Find("_LOD1"),
                SnowLod0 = Find("_SnowCap_LOD0"),
                SnowLod1 = Find("_SnowCap_LOD1"),
            };
        }
    }
}
