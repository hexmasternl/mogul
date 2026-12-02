using System.Collections;
using System.Linq;
using Mogul.Presentation.Buildings;
using Mogul.Simulation.Snow;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
using Mogul.UI.Game;
#endif
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Mogul.Tests
{
    /// <summary>The building snow presenter and its debug cycle (apartment task 5.4, hotel task 4.2).</summary>
    public sealed class BuildingSnowPresenterTests
    {
        private sealed class FakeSnow : ISnowControls
        {
            public float RateCmPerHour => 0f;

            public float NewSnowCm { get; set; }

            public void SetRate(float centimetresPerHour)
            {
            }

            public void ResetSnow() => NewSnowCm = 0f;
        }

        /// <summary>A building view with no scene objects: the presenter only sees the interface.</summary>
        private sealed class FakeView : IBuildingSnowView
        {
            private BuildingSnowLevel _depth = BuildingSnowLevel.None;

            public BuildingSnowLevel SnowLevel => SnowLevelOverride ?? _depth;

            public BuildingSnowLevel? SnowLevelOverride { get; private set; }

            public int Pushes { get; private set; }

            public void SetSnowLevel(BuildingSnowLevel level)
            {
                _depth = level;
                Pushes++;
            }

            public void SetSnowLevelOverride(BuildingSnowLevel? level) => SnowLevelOverride = level;
        }

        private readonly System.Collections.Generic.List<Object> _created = new System.Collections.Generic.List<Object>();
        private ISnowControls _previousSnow;

        [SetUp]
        public void SetUp() => _previousSnow = SnowControls.Current;

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _created)
            {
                Object.Destroy(o);
            }

            _created.Clear();
            SnowControls.Current = _previousSnow;
        }

        private ApartmentView MakeView()
        {
            var roofs = Enumerable.Range(0, 4).Select(i =>
            {
                var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = $"Roof{i}" };
                _created.Add(m);
                return m;
            }).ToArray();
            var root = new GameObject("Apartment");
            _created.Add(root);
            root.SetActive(false);
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.transform.SetParent(root.transform, false);
            var renderer = body.GetComponent<Renderer>();
            renderer.sharedMaterials = new[] { roofs[0], roofs[2] };
            var cap = new GameObject("SnowCap_Heavy");
            cap.transform.SetParent(root.transform, false);
            var view = root.AddComponent<ApartmentView>();
            view.Configure("apartment.small.regular", roofs, new[] { renderer }, 1, cap, null, null);
            root.SetActive(true);
            return view;
        }

        [UnityTest]
        public IEnumerator NewGame_IsModerate_15cmIsHeavy_AndAnOverrideToNoneHolds()
        {
            var snow = new FakeSnow();
            SnowControls.Current = snow;
            var presenterObject = new GameObject("Apartment snow");
            _created.Add(presenterObject);
            var presenter = presenterObject.AddComponent<BuildingSnowPresenter>();
            var view = MakeView();
            yield return null;

            Assert.AreEqual(BuildingSnowLevel.Moderate, presenter.Level, "a new game");
            Assert.AreEqual(BuildingSnowLevel.Moderate, view.SnowLevel);

            snow.NewSnowCm = 15f;
            yield return null;
            Assert.AreEqual(BuildingSnowLevel.Heavy, presenter.Level);
            Assert.AreEqual(BuildingSnowLevel.Heavy, view.SnowLevel, "15 cm of new snow");
            Assert.IsTrue(view.HeavyCap.activeSelf);

            // Cycle to the None override: null → None.
            Assert.AreSame(presenter, BuildingSnowDebug.Current);
            BuildingSnowDebug.Current.CycleOverride();
            Assert.AreEqual(BuildingSnowLevel.None, presenter.Override);
            Assert.AreEqual(BuildingSnowLevel.None, view.SnowLevel);

            snow.NewSnowCm = 40f;
            yield return null;
            snow.NewSnowCm = 0f;
            yield return null;
            Assert.AreEqual(BuildingSnowLevel.None, view.SnowLevel, "the override holds regardless of depth");
            Assert.IsFalse(view.HeavyCap.activeSelf);
        }

        [UnityTest]
        public IEnumerator ARegisteredFakeView_GetsModerateThenHeavy_AndAnOverrideKeepsItsLevel()
        {
            var snow = new FakeSnow();
            SnowControls.Current = snow;
            var presenterObject = new GameObject("Building snow");
            _created.Add(presenterObject);
            var presenter = presenterObject.AddComponent<BuildingSnowPresenter>();
            var view = new FakeView();
            var pinned = new FakeView();
            pinned.SetSnowLevelOverride(BuildingSnowLevel.Light);
            BuildingSnowViews.Register(view);
            BuildingSnowViews.Register(pinned);
            try
            {
                yield return null;
                Assert.AreEqual(BuildingSnowLevel.Moderate, view.SnowLevel, "a new game");
                Assert.AreEqual(BuildingSnowLevel.Light, pinned.SnowLevel);

                snow.NewSnowCm = 15f;
                yield return null;
                Assert.AreEqual(BuildingSnowLevel.Heavy, presenter.Level);
                Assert.AreEqual(BuildingSnowLevel.Heavy, view.SnowLevel, "15 cm of new snow");
                Assert.AreEqual(BuildingSnowLevel.Light, pinned.SnowLevel, "the override keeps its level");

                var pushes = view.Pushes;
                yield return null;
                Assert.AreEqual(pushes, view.Pushes, "pushed only when the level changes");
            }
            finally
            {
                BuildingSnowViews.Unregister(view);
                BuildingSnowViews.Unregister(pinned);
            }

            Assert.IsFalse(BuildingSnowViews.All.Contains(view));
        }

        [UnityTest]
        public IEnumerator ANewView_TakesTheCurrentLevel()
        {
            var snow = new FakeSnow { NewSnowCm = 20f };
            SnowControls.Current = snow;
            var presenterObject = new GameObject("Apartment snow");
            _created.Add(presenterObject);
            presenterObject.AddComponent<BuildingSnowPresenter>();
            yield return null;
            var view = MakeView();
            Assert.AreEqual(BuildingSnowLevel.Heavy, view.SnowLevel);
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        [UnityTest]
        public IEnumerator TheDebugPanel_HasTheApartmentCycleButton()
        {
            var presenterObject = new GameObject("Apartment snow");
            _created.Add(presenterObject);
            presenterObject.AddComponent<BuildingSnowPresenter>();
            yield return null;
            var host = new VisualElement();
            var panel = SnowDebugPanel.Attach(host);
            var button = panel.Root.Q<Button>(SnowDebugPanel.ApartmentCycleName);
            Assert.IsNotNull(button);
            Assert.AreEqual("Apartment snow: cycle", button.text);
            Assert.GreaterOrEqual(button.style.minHeight.value.value, 44f, "touch target");
        }
#endif
    }
}
