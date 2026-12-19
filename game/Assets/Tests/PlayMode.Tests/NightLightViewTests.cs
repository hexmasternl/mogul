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

        /// <summary>
        /// Lot lamps and shelter lights (game-art-detail-infrastructure 8.2, design D9): a built lot's lamps carry the
        /// accommodation class and the lot's seed, so they are lit at 22:00 and dark at 12:00; a lot view on its own (a
        /// build preview or a thumbnail) carries none and stays dark; the stops' shelter lights carry the same class.
        /// </summary>
        [UnityTest]
        public IEnumerator LotLampsAndShelterLights_LitAt2200_DarkAtNoon_AndPreviewsStayDark()
        {
            yield return NewGame();
            var daylight = Object.FindAnyObjectByType<DaylightPresenter>();
            daylight.PinnedGameSeconds = NightLightPresenterTests.At(2026, 12, 21, 22, 0);
            Session.BalanceTaler = 10_000_000;
            Mogul.Simulation.Visitors.BuiltParkingLot lot = null;
            for (var z = 150f; z < Mogul.Simulation.Terrain.MapAltitude.MapSize - 150f && lot == null; z += 37f)
            {
                for (var x = 150f; x < Mogul.Simulation.Terrain.MapAltitude.MapSize - 150f && lot == null; x += 37f)
                {
                    lot = new Mogul.Simulation.Visitors.BuildParkingLotCommand(new Unity.Mathematics.float2(x, z), 0f).Execute(Session).Lot;
                }
            }

            Assert.That(lot, Is.Not.Null, "a parking lot spot");
            yield return null;
            yield return null;
            var view = Object.FindObjectsByType<Mogul.Presentation.Buildings.Services.ParkingLotView>(FindObjectsInactive.Include)
                .Single(v => v.LotId == lot.Id);
            var expected = NightLightRenderers.ValueOf(NightLightClass.Accommodation, NightLightRenderers.ParkingLotFamily, lot.Id);
            Assert.That(view.NightUserValue, Is.EqualTo(expected), "the built lot's lamps carry class and seed");
            Assert.That(view.LampCount, Is.GreaterThanOrEqualTo(2));

            var night = Shader.GetGlobalVector(NightLightGlobals.Sun);
            Assert.That(NightLightRules.EntranceLevel(NightLightClass.Accommodation, NightLightRules.SeedOf(expected), night.x, night.y,
                NightLightTuning.Default), Is.GreaterThan(0.5f), "lamps lit at 22:00");
            var stop = Mogul.Presentation.Infrastructure.InfrastructurePresenter.StopNightValue;
            Assert.That(NightLightRules.EntranceLevel((NightLightClass)(stop & 0xFFu), NightLightRules.SeedOf(stop), night.x, night.y,
                NightLightTuning.Default), Is.GreaterThan(0.5f), "shelter lights lit at 22:00");

            daylight.PinnedGameSeconds = NightLightPresenterTests.At(2026, 12, 21, 12, 0);
            yield return null;
            yield return null;
            var noon = Shader.GetGlobalVector(NightLightGlobals.Sun);
            Assert.That(NightLightRules.EntranceLevel(NightLightClass.Accommodation, NightLightRules.SeedOf(expected), noon.x, noon.y,
                NightLightTuning.Default), Is.EqualTo(0f), "lamps dark at 12:00");

            var preview = Mogul.Presentation.Buildings.Services.ParkingLotView.Create(null, "preview");
            try
            {
                Assert.That(preview.NightUserValue, Is.EqualTo(0u), "a preview's lamps have class None");
            }
            finally
            {
                Object.Destroy(preview.gameObject);
            }
        }
    }
}
