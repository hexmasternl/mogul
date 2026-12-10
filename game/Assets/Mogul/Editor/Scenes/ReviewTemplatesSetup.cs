using Mogul.Presentation.Session;
using Mogul.Simulation.Visitors.Reviews;
using UnityEditor;
using UnityEngine;

namespace Mogul.Editor.Scenes
{
    /// <summary>
    /// Mogul ▸ Set up review templates (game-play-guest-reviews task 2.1): creates
    /// <c>Content/Resources/ReviewTemplates.asset</c> with the code defaults when it is missing. Safe to run again; an
    /// existing asset keeps its sentences.
    /// </summary>
    public static class ReviewTemplatesSetup
    {
        [MenuItem("Mogul/Set up review templates")]
        public static void Run()
        {
            if (AssetDatabase.LoadAssetAtPath<ReviewTemplatesAsset>(ReviewTemplatesAsset.AssetPath) != null)
            {
                return;
            }

            var asset = ScriptableObject.CreateInstance<ReviewTemplatesAsset>();
            asset.Templates = ReviewTemplates.CreateDefault();
            AssetDatabase.CreateAsset(asset, ReviewTemplatesAsset.AssetPath);
            AssetDatabase.SaveAssets();
        }
    }
}
