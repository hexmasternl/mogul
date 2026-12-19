using System.Collections;
using System.Linq;
using Mogul.Presentation.Buildings;
using Mogul.Presentation.Lighting;
using Mogul.Presentation.Session;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Lighting;
using Mogul.Simulation.Session;
using Mogul.UI.Game;
using Mogul.UI.Shell;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>
    /// Built buildings get their night-light class and seed once on spawn; nothing else does
    /// (game-play-building-night-lights task 3.3: Evening village, Reload at night).
    /// </summary>
    public sealed class NightLightViewTests : MogulUiFixture
    {
        [UnityTearDown]
        public IEnumerator LeaveTheGame() => LeaveToEmptyScene();

        private static GameSession Session => SimulationRunner.Current.Session;

        private IEnumerator NewGame()
        {
            Boot();
            yield return LoadMainMenu();
            Click(Q("new-game"));
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene
                                       && Object.FindAnyObjectByType<BaseMapLoader>() is { IsLoaded: true }
                                       && Object.FindAnyObjectByType<GameSceneController>() != null
                                       && SimulationRunner.Current != null && SimulationRunner.Current.Session != null, "Game scene");
            yield return null;
        }

        private static ApartmentPresenter NewPresenter(string name)
        {
            var presenter = new GameObject(name).AddComponent<ApartmentPresenter>();
            presenter.Prefabs = AssetDatabase.LoadAssetAtPath<ApartmentPrefabSet>(ApartmentPresenterTests.PrefabSetPath);
            presenter.Runner = SimulationRunner.Current;
            presenter.Attach();
            return presenter;
        }

        [UnityTest]
        public IEnumerator EveningVillage_AndReloadAtNight_BuiltApartmentLightsUp_OthersStayClassNone()
        {
            yield return NewGame();
            var daylight = Object.FindAnyObjectByType<DaylightPresenter>();
            Assert.That(daylight, Is.Not.Null);
            Assert.That(daylight.GetComponent<NightLightPresenter>(), Is.Not.Null, "the game scene drives the night lights");
            var evening = NightLightPresenterTests.At(2026, 11, 1, 20, 0);
            daylight.PinnedGameSeconds = evening;

            var presenter = Object.FindAnyObjectByType<ApartmentPresenter>() ?? NewPresenter("Apartments");
            presenter.Attach();
            var design = ApartmentCatalogue.Get(ApartmentSize.Medium, ApartmentVariant.Regular);
            var spot = ApartmentPresenterTests.FindSpot(Session, design, 0f, r => r.IsValid);
            Session.BalanceTaler = 10_000_000;
            var result = new BuildApartmentCommand(design.Id, spot, 0f).Execute(Session);
            Assert.That(result.Built, Is.True);
            yield return null;
            yield return null;

            var built = Session.Apartments.All.Last();
            var view = presenter.Views.Last();
            var expected = NightLightRenderers.ValueOf(NightLightClass.Accommodation, NightLightRenderers.ApartmentFamily, built.Id);
            Assert.That(view.NightLights, Is.EqualTo(expected));
            var renderers = view.GetComponentsInChildren<MeshRenderer>(true);
            Assert.That(renderers, Is.Not.Empty);
            Assert.That(renderers.All(r => r.GetShaderUserValue() == expected), "every renderer of the apartment carries class and seed");

            // Evening village: the globals say 20:00 after dark, and the rule lights some of this apartment's windows.
            var sun = Shader.GetGlobalVector(NightLightGlobals.Sun);
            Assert.That(sun.z, Is.EqualTo(1f));
            Assert.That(sun.y, Is.EqualTo(8f).Within(0.01f));
            var seed = NightLightRules.SeedOf(expected);
            var lit = Enumerable.Range(1, 64).Count(w => NightLightRules.Level(NightLightClass.Accommodation, seed, w / 64f, sun.x, sun.y) > 0.5f);
            Assert.That(lit, Is.GreaterThan(0).And.LessThan(64));

            // Lift stations, services, retail, amenities and ski schools: nothing else in the scene has a light class.
            var others = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include)
                .Where(r => r.GetComponentInParent<ApartmentView>() == null)
                .Where(r => r.GetShaderUserValue() != 0u)
                .Select(r => r.name).ToArray();
            Assert.That(others, Is.Empty, "renderers outside built accommodation have class None");

            // Reload at night: a presenter attaching to the same session (as after loading a save) spawns the apartment
            // again from its registry entry, with the same class and seed straight away.
            var reloaded = NewPresenter("Apartments (reloaded)");
            yield return null;
            var again = reloaded.Views.Single(v => v.transform.position == view.transform.position);
            Assert.That(again.NightLights, Is.EqualTo(expected));
            Assert.That(again.GetComponentsInChildren<MeshRenderer>(true).All(r => r.GetShaderUserValue() == expected));
        }
        /// <summary>
        /// Retail stays dark at night (game-art-detail-retail 5.2, building-night-lights): a Slope-side rental built at
        /// 21:00 has no night-light class on any renderer, so its glass, display, signs and lantern never light.
        /// </summary>
        [UnityTest]
        public IEnumerator RetailAt2100_HasNoNightLightClass()
        {
            yield return NewGame();
            var daylight = Object.FindAnyObjectByType<DaylightPresenter>();
            daylight.PinnedGameSeconds = NightLightPresenterTests.At(2026, 12, 21, 21, 0);
            var design = Mogul.Simulation.Services.Retail.RetailCatalogue.Get(Mogul.Simulation.Services.Retail.RetailCatalogue.SlopeSideRentalId);
            Unity.Mathematics.float2? spot = null;
            for (var z = 150f; z < Mogul.Simulation.Terrain.MapAltitude.MapSize - 150f && spot == null; z += 23f)
            {
                for (var x = 150f; x < Mogul.Simulation.Terrain.MapAltitude.MapSize - 150f && spot == null; x += 23f)
                {
                    var p = new Unity.Mathematics.float2(x, z);
                    if (Session.CheckRetail(design, p, 0f).IsValid)
                    {
                        spot = p;
                    }
                }
            }

            Assert.That(spot, Is.Not.Null, "a Slope-side rental spot");
            Session.BalanceTaler = 10_000_000;
            var built = new Mogul.Simulation.Services.Retail.BuildRetailCommand(design.Id, spot.Value, 0f).Execute(Session);
            Assert.That(built.Built, Is.True);
            yield return null;
            yield return null;

            var view = Object.FindAnyObjectByType<Mogul.Presentation.Buildings.Services.RetailPresenter>().ViewOf(built.Building.Id);
            Assert.That(view, Is.Not.Null);
            Assert.That(view.Model, Is.Not.Null, "the detailed model, not the placeholder");
            var renderers = view.GetComponentsInChildren<MeshRenderer>(true);
            Assert.That(renderers, Is.Not.Empty);
            Assert.That(renderers.Where(r => r.GetShaderUserValue() != 0u).Select(r => r.name), Is.Empty, "every retail renderer has class None at 21:00");
        }
    }
}
