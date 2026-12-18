using UnityEditor;

namespace Mogul.Editor.Testing
{
    /// <summary>
    /// Run by tools/unity/test.ps1 in a test shard's mirror of the project (batch mode, -executeMethod): reimports every
    /// script, so the copied Library's script records point at the mirror's own compiled assemblies.
    /// </summary>
    public static class TestShardWarmup
    {
        public static void ReimportScripts()
        {
            var guids = AssetDatabase.FindAssets("t:MonoScript", new[] { "Assets" });
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var guid in guids)
                {
                    AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guid), ImportAssetOptions.ForceUpdate);
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }

            UnityEngine.Debug.Log("TestShardWarmup: reimported " + guids.Length + " scripts");
        }
    }
}
