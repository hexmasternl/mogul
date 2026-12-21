using System.Collections;
using System.Collections.Generic;
using System.IO;
using Mogul.Presentation.Viewing;
using Mogul.Presentation.Maintenance;
using Mogul.Presentation.Session;
using Mogul.Presentation.Staff;
using Mogul.Presentation.Visitors;
using Mogul.Simulation.Maintenance;
using Mogul.Simulation.Services;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Viewing;
using Mogul.Simulation.Visitors.Appearance;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>
    /// The staff in the running game (game-art-detail-staff-uniforms 4.1 and 5.1): a mechanic rides to a lift at the
    /// fastest speed on the worker figure, seated on the snowmobile, then works standing at the station; five
    /// instructors and a crowd of 36 visitors in random looks stand nearby. Captures from the game camera at 40, 150 m
    /// and the default 450 m go to art/blender/characters/staff/review/ (game_*.png), and the mechanic must read red,
    /// the instructors orange in the 40 m capture. Slow: run by name.
    /// </summary>
    [Category("Slow")]
    public sealed class StaffInGameCheckTests : HudFixture
    {
        private const int Width = 1920;
        private const int Height = 1080;

        private static GameSession Session => SimulationRunner.Current.Session;

        private static string ReviewFolder => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "art", "blender", "characters", "staff", "review"));

        [UnityTest]
        public IEnumerator MechanicReadsRed_InstructorsOrange_AmongVisitors()
        {
            yield return NewGame();
            yield return null;
            var design = ServiceBuildingCatalogue.Get(ServiceBuildingCatalogue.MaintenanceGarageId);
            var spot = ServiceBuildingPresenterTests.FindSpot(Session, design, 0f, r => r.IsValid);
            var garage = new BuildServiceBuildingCommand(ServiceBuildingCatalogue.MaintenanceGarageId, spot, 0f).Execute(Session).Building;
            var lift = WorldSelectionTests.ChairInView();
            var maintenance = Session.Maintenance;
            maintenance.BreakdownScale = 0;
            var mechanic = new HireMechanicCommand(garage.Id).Execute(Session);
            maintenance.SetCondition(lift, 70.0);
            maintenance.FindWorkForIdleMechanics();
            Assert.AreEqual(MechanicActivity.Riding, mechanic.Activity);

            Session.Speed.Select(GameSpeed.Fastest);
            var rig = Object.FindAnyObjectByType<CameraRig>();
            var camera = Camera.main;
            var texture = new RenderTexture(Width, Height, 24) { antiAliasing = 4 };
            var picture = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            Directory.CreateDirectory(ReviewFolder);
            try
            {
                // Riding at the fastest speed, seated on the snowmobile, until well away from the garage.
                var start = mechanic.Position;
                for (var i = 0; i < 600 && mechanic.IsRiding && math.distance(start.xz, mechanic.Position.xz) < 40f; i++)
                {
                    yield return null;
                }

                Session.Speed.Select(GameSpeed.Paused);

                Assert.IsTrue(mechanic.IsRiding, "still riding after 20 frames");
                var view = Object.FindAnyObjectByType<MechanicPresenter>().ViewOf(mechanic.Id);
                var staff = view.Figure.GetComponent<StaffFigure>();
                Assert.IsNotNull(staff, "the mechanic is a staff figure anchor");
                Assert.AreEqual(StaffKind.Worker, staff.Kind);
                Assert.IsNull(view.Figure.GetComponentInChildren<Renderer>(), "no renderer per mechanic");
                Assert.AreEqual(MechanicView.SittingClip, staff.Clip);
                yield return Capture(rig, camera, texture, picture, mechanic.Position.xz, 25f, 40f, null, "game_mechanic_riding_40m.png");
                Session.Speed.Select(GameSpeed.Fastest);

                // Working at the station, standing.
                // The rest of the ride: straight to the station (the clock may stand still at night).
                maintenance.AdvanceMechanics(mechanic.RemainingSeconds + MaintenanceSystem.StepOffSeconds + 1.0);

                Assert.AreEqual(MechanicActivity.Working, mechanic.Activity);
                Session.Speed.Select(GameSpeed.Paused); // hold the scene for the pictures
                yield return null;
                Assert.AreEqual(MechanicView.StandingClip, staff.Clip);

                // Five instructors in a row and 36 random visitors around the working mechanic.
                var at = (float2)((float3)view.Figure.position).xz;
                var anchors = new List<GameObject>();
                for (var i = 0; i < 5; i++)
                {
                    var p = at + new float2(-6f + i * 1.3f, -7f);
                    var go = new GameObject($"Check instructor {i}");
                    go.transform.SetPositionAndRotation(Ground(p), Quaternion.Euler(0f, 180f, 0f));
                    var (sex, board) = Mogul.Presentation.Buildings.Services.SkiInstructorPresenter.VariantAt(i);
                    StaffFigure.On(go, StaffKind.Instructor, 9000 + i, board ? "Ready_Board" : "Ready_Ski", sex);
                    anchors.Add(go);
                }

                using var crowd = VisitorRenderAssets.Load().CreateRenderer();
                crowd.Source = Crowd(at);
                try
                {
                    yield return Capture(rig, camera, texture, picture, at + new float2(0f, -4f), 25f, 40f, crowd, "game_staff_check_40m.png");
                    var worker = Hue(camera, picture, view.Figure.position);
                    var instructor = Hue(camera, picture, anchors[0].transform.position);
                    Debug.Log($"[StaffInGameCheck] worker hue {worker:0} deg, instructor hue {instructor:0} deg");
                    Assert.That(worker < 15f || worker > 340f, $"the mechanic reads red (hue {worker:0})");
                    Assert.That(instructor, Is.InRange(15f, 45f), "the instructors read orange");
                    yield return Capture(rig, camera, texture, picture, at, 32f, 150f, crowd, "game_staff_check_150m.png");
                    yield return Capture(rig, camera, texture, picture, at, 25f, 450f, crowd, "game_staff_check_450m.png");
                }
                finally
                {
                    foreach (var go in anchors)
                    {
                        Object.Destroy(go);
                    }
                }
            }
            finally
            {
                camera.targetTexture = null;
                Object.Destroy(texture);
                Object.Destroy(picture);
                Session.Speed.Select(GameSpeed.Paused); // hold the scene for the pictures
            }
        }

        private static Vector3 Ground(float2 p) => new Vector3(p.x, Session.Profile.ToWorldY(Session.Field.AltitudeAt(p.x, p.y)), p.y);

        private static IEnumerator Capture(CameraRig rig, Camera camera, RenderTexture texture, Texture2D picture, float2 focus, float pitch,
            float distance, VisitorRenderer crowd, string file)
        {
            rig.SetView(new CameraView(focus, 0f, pitch, distance));
            camera.targetTexture = texture;
            for (var i = 0; i < 3; i++)
            {
                crowd?.Draw(camera, Time.time);
                yield return null;
            }

            RenderTexture.active = texture;
            picture.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            picture.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(ReviewFolder, file), picture.EncodeToPNG());
        }

        /// <summary>The hue (degrees) of the most saturated pixel around a figure's chest.</summary>
        private static float Hue(Camera camera, Texture2D picture, Vector3 feet)
        {
            var best = -1f;
            var hue = -1f;
            for (var h = 1.0f; h <= 1.4f; h += 0.1f)
            {
                var s = camera.WorldToScreenPoint(feet + Vector3.up * h);
                for (var dx = -3; dx <= 3; dx++)
                {
                    var c = picture.GetPixel((int)s.x + dx, (int)s.y);
                    Color.RGBToHSV(c, out var hh, out var ss, out var vv);
                    if (ss * vv > best)
                    {
                        best = ss * vv;
                        hue = hh * 360f;
                    }
                }
            }

            return hue;
        }

        private static IVisitorRenderSource Crowd(float2 at)
        {
            var set = VisitorRenderAssets.Load().CharacterSet;
            var random = new System.Random(36);
            var items = new VisitorRenderInstance[36];
            for (var i = 0; i < items.Length; i++)
            {
                var sex = random.Next(2) == 0 ? VisitorSex.Female : VisitorSex.Male;
                var sport = random.Next(3) == 0 ? VisitorSport.Snowboard : VisitorSport.Ski;
                var look = VisitorAppearanceGenerator.Create(sex, sport, false, (ulong)(i + 1) * 7919UL);
                var p = at + new float2((i % 6 - 2.5f) * 2.2f + (float)random.NextDouble(), 4f + (i / 6) * 2.4f);
                items[i] = new VisitorRenderInstance
                {
                    Id = 50000 + i,
                    Position = Ground(p),
                    Yaw = (float)random.NextDouble() * 6.28f,
                    HeightScale = look.HeightScale,
                    Character = set.IndexOf(look.CharacterId),
                    Clip = set.Bones.IndexOf(sport == VisitorSport.Snowboard ? "Ready_Board" : "Ready_Ski", VisitorSex.Male),
                    Colours = look.PackedColours,
                };
            }

            return new Items(items);
        }

        private sealed class Items : IVisitorRenderSource
        {
            private readonly VisitorRenderInstance[] _items;

            public Items(VisitorRenderInstance[] items) => _items = items;

            public int Count => _items.Length;

            public System.ReadOnlySpan<VisitorRenderInstance> Instances => _items;
        }
    }
}
