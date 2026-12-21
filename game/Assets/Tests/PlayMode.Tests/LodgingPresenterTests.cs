using System.Collections;
using System.Linq;
using Mogul.Presentation.Buildings;
using Mogul.Presentation.Buildings.Lodging;
using Mogul.Presentation.Selection;
using Mogul.Presentation.Session;
using Mogul.Presentation.Viewing;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Accommodation.Lodging;
using Mogul.Simulation.Session;
using Mogul.Simulation.Snow;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Viewing;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>Built lodging in the Game scene: model on its poles, snow level and selection (game-play-chalets-guesthouses-hostels task 3.4).</summary>
    public sealed class LodgingPresenterTests : HudFixture
    {
        private static GameSession Session => SimulationRunner.Current.Session;

        /// <summary>The valid spot nearest the camera's focus (rings of 9 m out to 300 m) for <paramref name="design"/>.</summary>
        internal static float2 SpotNearFocus(GameSession session, LodgingDesign design, float yaw, System.Func<ApartmentPlacementResult, bool> wanted)
        {
            var focus = CameraRig.Current.View.Focus;
            for (var ring = 0; ring < 34; ring++)
            {
                var r = ring * 9f;
                var steps = ring == 0 ? 1 : 8 * ring;
                for (var i = 0; i < steps; i++)
                {
                    var a = 2f * math.PI * i / steps;
                    var p = focus + r * new float2(math.cos(a), math.sin(a));
                    if (wanted(session.CheckLodging(design, p, yaw)))
                    {
                        return p;
                    }
                }
            }

            Assert.Inconclusive("no such spot near the camera focus");
            return default;
        }

        [UnityTest]
        public IEnumerator BuiltChalet_StandsOnItsPoles_AtModerateSnow_AndCanBeSelected()
        {
            yield return NewGame();
            var presenter = Object.FindAnyObjectByType<LodgingPresenter>();
            Assert.IsNotNull(presenter, "the Game scene has the lodging presenter");
            Assert.IsNotNull(presenter.Prefabs, "with the lodging prefab set");

            var design = LodgingCatalogue.Get("chalet.medium");
            var spot = SpotNearFocus(Session, design, 15f, r => r.IsValid && r.Poles.Any(p => !p.Hidden));
            var result = new BuildLodgingCommand(design.Id, spot, 15f).Execute(Session);
            Assert.IsTrue(result.Built, result.Placement.Issue + " " + result.Affordability.Kind);
            yield return null;

            var view = presenter.ViewOf(result.Lodging.Id);
            Assert.IsNotNull(view);
            Assert.AreEqual(design.Id, view.DesignId);
            Assert.IsFalse(view.IsPreview);
            Assert.AreEqual(Mogul.Simulation.Terrain.MapProfile.Base.ToWorldY(result.Placement.FloorAltitude), view.transform.position.y, 1e-3f);
            Assert.AreEqual(spot.x, view.transform.position.x, 1e-3f);
            Assert.AreEqual(spot.y, view.transform.position.z, 1e-3f);
            Assert.AreEqual(15f, view.transform.eulerAngles.y, 1e-2f);

            var posts = view.Poles.GetComponentsInChildren<MeshFilter>().Where(f => f.name == "Post").ToArray();
            Assert.AreEqual(result.Placement.Poles.Count(p => !p.Hidden), posts.Length);
            foreach (var post in posts)
            {
                var foot = post.transform.TransformPoint(new Vector3(0f, -1f, 0f));
                Assert.LessOrEqual(foot.y, Session.Profile.ToWorldY(Session.Field.AltitudeAt(foot.x, foot.z)) + 1e-3f, "the poles reach the ground");
            }

            Assert.AreEqual(BuildingSnowLevel.Moderate, BuildingSnowPresenter.Current.Level, "a new game starts at Moderate building snow");
            Assert.AreEqual(BuildingSnowLevel.Moderate, view.SnowLevel);
            Assert.IsFalse(view.HeavyCap != null && view.HeavyCap.activeSelf, "no Heavy cap at Moderate");

            // A tap on the building selects it.
            var picks = view.transform.Find("Picks/Footprint").GetComponent<Collider>();
            var screen = (Vector2)Camera.main.WorldToScreenPoint(picks.bounds.center);
            if (screen.x < 0f || screen.y < 0f || screen.x > Screen.width || screen.y > Screen.height)
            {
                Assert.Inconclusive("the chalet is not on screen");
            }

            SelectionTarget? selected = null;
            WorldSelectionHub.Selected += t => selected = t;
            var picker = Object.FindAnyObjectByType<WorldSelection>();
            picker.PointerDown(screen);
            Assert.IsTrue(picker.PointerUp(screen));
            Assert.AreEqual(new SelectionTarget(SelectionKind.Lodging, result.Lodging.Id), selected);
        }
    }
}
