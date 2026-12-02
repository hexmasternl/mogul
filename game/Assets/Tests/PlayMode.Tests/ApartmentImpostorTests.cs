#if UNITY_EDITOR
using System.Collections;
using Mogul.Presentation.Buildings;
using Mogul.Simulation.Snow;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>The apartment impostor follows the snow level (apartment task 5.2).</summary>
    public sealed class ApartmentImpostorTests
    {
        private GameObject _instance;

        [TearDown]
        public void TearDown()
        {
            if (_instance != null)
            {
                Object.Destroy(_instance);
            }
        }

        private static Rect UvRect(Mesh mesh)
        {
            var uv = mesh.uv;
            var min = uv[0];
            var max = uv[0];
            foreach (var p in uv)
            {
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }

            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        [UnityTest]
        public IEnumerator ImpostorRect_ChangesFromModerateToHeavy()
        {
            var set = AssetDatabase.LoadAssetAtPath<ApartmentPrefabSet>(
                "Assets/Mogul/Content/Prefabs/Buildings/Apartments/ApartmentPrefabSet.asset");
            Assert.IsNotNull(set);
            var view = Object.Instantiate(set.Get("apartment.large.luxurious"));
            _instance = view.gameObject;
            yield return null;

            view.SetSnowLevelOverride(ApartmentSnowLevel.Moderate);
            var moderate = UvRect(view.Impostor.sharedMesh);
            Assert.AreSame(view.ImpostorMesh(ApartmentSnowLevel.Moderate), view.Impostor.sharedMesh);

            view.SetSnowLevelOverride(ApartmentSnowLevel.Heavy);
            var heavy = UvRect(view.Impostor.sharedMesh);
            Assert.AreSame(view.ImpostorMesh(ApartmentSnowLevel.Heavy), view.Impostor.sharedMesh);

            Assert.AreNotEqual(moderate, heavy);
            Assert.AreEqual(moderate.xMin, heavy.xMin, 1e-6f, "same design column");
            Assert.Greater(heavy.yMin, moderate.yMax - 1e-6f, "Heavy is the row above Moderate");
        }
    }
}
#endif
