using Mogul.Presentation.Session;
using Mogul.Simulation.Economy.ResortValue;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Mogul.Tests.Economy.ResortValue
{
    /// <summary>The designer asset starts equal to the code defaults (game-resort-value task 2.2).</summary>
    public sealed class ResortValueSettingsTests
    {
        [Test]
        public void TheDefaultAsset_EqualsTheCodeDefaults()
        {
            var asset = AssetDatabase.LoadAssetAtPath<ResortValueSettingsAsset>(ResortValueSettingsAsset.AssetPath);
            Assert.IsNotNull(asset, ResortValueSettingsAsset.AssetPath);
            Assert.AreEqual(JsonUtility.ToJson(ResortValueTuning.CreateDefault()), JsonUtility.ToJson(asset.ToTuning()));
        }

        [Test]
        public void ToTuning_IsACopy()
        {
            var asset = ScriptableObject.CreateInstance<ResortValueSettingsAsset>();
            var tuning = asset.ToTuning();
            tuning.Weights[0] = 0.9f;
            tuning.RatioCurve.Y[1] = 1f;
            Assert.AreEqual(0.22f, asset.Tuning.Weights[0]);
            Assert.AreEqual(20f, asset.Tuning.RatioCurve.Y[1]);
            Object.DestroyImmediate(asset);
        }
    }
}
