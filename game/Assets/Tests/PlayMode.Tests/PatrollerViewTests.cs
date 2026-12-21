using System.Collections;
using System.IO;
using Mogul.Presentation.Buildings.Services;
using Mogul.Presentation.Viewing;
using Mogul.Presentation.Visitors;
using Mogul.Presentation.Rescue;
using Mogul.Presentation.Session;
using Mogul.Presentation.Staff;
using Mogul.Simulation.Rescue;
using Mogul.Simulation.Services;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Viewing;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>
    /// The ski patrol on screen (game-play-ski-patrol-rescue task 4.1): a hired patroller rides out on the snowmobile
    /// with rescue sled as the white medic figure, follows the terrain, hides the station's parked vehicle in their spot
    /// while away and stands over the patient while treating. A capture goes to game/Logs/rescue-review.
    /// </summary>
    public sealed class PatrollerViewTests : HudFixture
    {
        private static GameSession Session => SimulationRunner.Current.Session;

        private static Visitor InjuredAt(float2 at)
        {
            var now = Session.Calendar.GameSeconds;
            var home = new VisitorHome(VisitorHomeKind.ParkingLot, 1, at + new float2(300f, 0f), 150, 0.0, "Lot 1");
            var g = Session.Visitors.Spawn(Session.VisitorWorld, VisitorKind.DayVisitor, home, 1, 1, now);
            var v = Session.Visitors.Registry.Find(g.Members[0]);
            v.State = VisitorState.Injured;
            v.Injury = InjurySeverity.Moderate;
            v.Position = v.PreviousPosition = at;
            v.InjurySlopeId = 1;
            Session.Rescue.Alarm(v, 1, now);
            return v;
        }

        [UnityTest]
        public IEnumerator Patroller_RidesOnTheTerrain_HidesTheParkedSled_AndTreatsStanding()
        {
            yield return NewGame();
            Session.Speed.Select(GameSpeed.Paused); // step by hand
            yield return null;
            var design = ServiceBuildingCatalogue.Get(ServiceBuildingCatalogue.RescueStationId);
            var spot = ServiceBuildingPresenterTests.FindSpot(Session, design, 0f, r => r.IsValid);
            var station = new BuildServiceBuildingCommand(ServiceBuildingCatalogue.RescueStationId, spot, 0f).Execute(Session).Building;
            yield return null; // the service building presenter spawns the parked vehicles
            var patroller = Session.Rescue.Hire(station.Id);
            Assert.IsNotNull(patroller);
            Assert.AreEqual(1, patroller.Spot, "the first patroller takes the rescue sled's spot");
            var sledId = 0;
            foreach (var v in station.Vehicles)
            {
                sledId = v.ParkingSpot == patroller.Spot ? v.Id : sledId;
            }

            ServiceVehicleView parked = null;
            foreach (var v in Object.FindObjectsByType<ServiceVehicleView>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                parked = v.VehicleId == sledId ? v : parked;
            }

            Assert.IsNotNull(parked, "the station's snowmobile with rescue sled is parked in spot 1");
            var presenter = Object.FindAnyObjectByType<PatrollerPresenter>();
            Assert.IsNotNull(presenter, "added with the mechanic presenter");
            presenter.Sync(Session, 0f);
            var view = presenter.ViewOf(patroller.Id);
            Assert.IsFalse(view.gameObject.activeSelf, "hidden at the station");
            Assert.IsTrue(parked.gameObject.activeSelf, "the station draws the parked sled");

            var victim = InjuredAt(spot + new float2(0f, 120f));
            Assert.AreEqual(PatrollerActivity.RidingToVictim, patroller.Activity);
            var source = SimulationRunner.Current.GetComponent<VisitorRenderSource>();
            source.Fill();
            var lying = Drawn(source, victim.Id);
            Assert.IsTrue(lying.HasValue, "the injured skier is drawn where they fell (task 4.2)");
            Assert.AreEqual(0f, math.distance(new float2(lying.Value.x, lying.Value.z), victim.Position), 0.01f);
            Assert.AreEqual(Session.Profile.ToWorldY(Session.Field.AltitudeAt(victim.Position.x, victim.Position.y)) - VisitorRenderSource.SitInSnowDepth,
                lying.Value.y, 0.05f, "down in the snow");
            for (var i = 0; i < 6 && patroller.IsRiding; i++)
            {
                Session.Step();
            }

            presenter.Sync(Session, 0f);
            Assert.IsTrue(view.gameObject.activeSelf, "shown while riding");
            Assert.IsFalse(parked.gameObject.activeSelf, "the parked sled hides while the patroller is away");
            var staff = view.Figure.GetComponent<StaffFigure>();
            Assert.AreEqual(StaffKind.Medic, staff.Kind);
            Assert.AreEqual(PatrollerView.SittingClip, staff.Clip);
            var p = (float3)view.Snowmobile.position;
            Assert.AreEqual(Session.Profile.ToWorldY(Session.Field.AltitudeAt(p.x, p.z)), p.y, 0.3f, "on the terrain");

            for (var i = 0; i < 4000 && patroller.Activity != PatrollerActivity.Treating; i++)
            {
                Session.Step();
            }

            Assert.AreEqual(PatrollerActivity.Treating, patroller.Activity);
            presenter.Sync(Session, 0f);
            Assert.AreEqual(1f, view.Standing);
            Assert.AreEqual(PatrollerView.TreatingClip, staff.Clip);
            Assert.Less(math.distance(((float3)view.Snowmobile.position).xz, victim.Position), 12f, "stopped at the patient");

            yield return Capture(victim.Position, "patroller-treating-40m.png");
            Session.Speed.Select(GameSpeed.Paused);

            for (var i = 0; i < 4000 && victim.State != VisitorState.Carried; i++)
            {
                Session.Step();
            }

            Assert.AreEqual(VisitorState.Carried, victim.State, "loaded onto the sled");
            presenter.Sync(Session, 0f);
            source.Fill();
            var carried = Drawn(source, victim.Id);
            Assert.IsTrue(carried.HasValue, "the carried skier is drawn on the sled");
            Assert.AreEqual(math.abs(PatrollerPresenter.SledOffset.z), math.distance(((float3)carried.Value).xz, ((float3)view.Snowmobile.position).xz), 0.5f,
                "behind the snowmobile");
            yield return Capture(new float2(carried.Value.x, carried.Value.z), "patroller-carrying-40m.png");
            Session.Speed.Select(GameSpeed.Paused);

            Session.Rescue.Dismiss(patroller.Id);
            presenter.Sync(Session, 0f);
            yield return null;
            Assert.IsNull(presenter.ViewOf(patroller.Id));
            Assert.IsTrue(parked.gameObject.activeSelf, "a dismissed patroller's sled is back in its spot");
        }

        private static Vector3? Drawn(VisitorRenderSource source, int visitorId)
        {
            foreach (var item in source.Instances)
            {
                if (item.Id == visitorId)
                {
                    return item.Position;
                }
            }

            return null;
        }

        private static IEnumerator Capture(float2 focus, string file)
        {
            const int width = 1280;
            const int height = 720;
            var folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "rescue-review"));
            Directory.CreateDirectory(folder);
            var rig = Object.FindAnyObjectByType<CameraRig>();
            var camera = Camera.main;
            var texture = new RenderTexture(width, height, 24) { antiAliasing = 4 };
            var picture = new Texture2D(width, height, TextureFormat.RGB24, false);
            rig.SetView(new CameraView(focus, 0f, 25f, 40f));
            camera.targetTexture = texture;
            for (var i = 0; i < 3; i++)
            {
                yield return null;
            }

            RenderTexture.active = texture;
            picture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            picture.Apply();
            RenderTexture.active = null;
            camera.targetTexture = null;
            File.WriteAllBytes(Path.Combine(folder, file), picture.EncodeToPNG());
            Object.Destroy(texture);
            Object.Destroy(picture);
        }
    }
}
