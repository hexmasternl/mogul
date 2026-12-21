using System.Collections.Generic;
using System.Linq;
using Mogul.Presentation.Buildings;
using Mogul.Presentation.Buildings.Services;
using Mogul.Simulation.Services.SkiSchool;
using Mogul.Simulation.Session;
using Mogul.Simulation.Snow;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Generation;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace Mogul.Tests
{
    /// <summary>
    /// The ski garden and ski school in the world (assets-ski-school tasks 4.1–4.3), on a synthetic uneven field: the
    /// garden draped on the terrain, the snow levels, the presenters, the previews and the instructor figures.
    /// </summary>
    public sealed class SkiSchoolPresentationTests
    {
        public const string PrefabSetPath = "Assets/Mogul/Content/Prefabs/Services/SkiSchool/SkiSchoolPrefabSet.asset";
        private const float Spacing = 2f;
        private const int Size = 301;
        private static readonly float2 GardenSpot = new float2(300f, 300f);
        private static readonly float2 SchoolSpot = FindSchoolSpot();

        private readonly List<GameObject> _made = new List<GameObject>();

        private static SkiSchoolPrefabSet Prefabs => AssetDatabase.LoadAssetAtPath<SkiSchoolPrefabSet>(PrefabSetPath);

        /// <summary>Uneven ground of up to about 25 %: a 15 % slope up +Z with ripples across and along it.</summary>
        public static HeightField UnevenField()
        {
            var f = new HeightField(Size, Size, Spacing);
            for (var z = 0; z < Size; z++)
            {
                for (var x = 0; x < Size; x++)
                {
                    float px = x * Spacing, pz = z * Spacing;
                    f[x, z] = 1200f + 0.15f * pz + 0.6f * math.sin(px / 6f) + 0.4f * math.sin(pz / 5f);
                }
            }

            return f;
        }

        /// <summary>Flat ground at <paramref name="altitude"/>, the size of <see cref="UnevenField"/>.</summary>
        private static HeightField FlatField(float altitude)
        {
            var f = new HeightField(Size, Size, Spacing);
            for (var z = 0; z < Size; z++)
            {
                for (var x = 0; x < Size; x++)
                {
                    f[x, z] = altitude;
                }
            }

            return f;
        }

        /// <summary>A spot near (300, 200) where a school at yaw 0 and 15° is valid on <see cref="UnevenField"/>.</summary>
        private static float2 FindSchoolSpot()
        {
            var field = UnevenField();
            for (var dz = 0f; dz < 60f; dz += 2f)
            {
                for (var dx = 0f; dx < 60f; dx += 1.5f)
                {
                    var p = new float2(300f + dx, 200f - dz);
                    if (SkiSchoolPlacement.Evaluate(field, p, 0f, null, null).IsValid
                        && SkiSchoolPlacement.Evaluate(field, p, 15f, null, null).IsValid)
                    {
                        return p;
                    }
                }
            }

            throw new System.InvalidOperationException("no school spot on the uneven field");
        }

        private static float Ground(HeightField field, Vector3 world) => SkiGardenView.GroundY(field, Mogul.Simulation.Terrain.MapProfile.Base, world.x, world.z);

        [TearDown]
        public void CleanUp()
        {
            foreach (var go in _made)
            {
                if (go != null)
                {
                    Object.DestroyImmediate(go);
                }
            }

            _made.Clear();
        }

        private T Make<T>(T prefab) where T : Component
        {
            var view = Object.Instantiate(prefab);
            _made.Add(view.gameObject);
            return view;
        }

        private T NewObject<T>(string name) where T : Component
        {
            var go = new GameObject(name);
            _made.Add(go);
            return go.AddComponent<T>();
        }

        // --- 4.1 views ----------------------------------------------------------------------------------------------

        [Test]
        public void UnevenField_IsUpTo25Percent()
        {
            var field = UnevenField();
            var steepest = 0f;
            for (var z = 260f; z < 340f; z += 1f)
            {
                for (var x = 280f; x < 320f; x += 1f)
                {
                    steepest = math.max(steepest, SkiGardenPlacement.GradientAt(field, new float2(x, z)));
                }
            }

            Assert.That(steepest, Is.InRange(0.18f, 0.26f));
        }

        [TestCase(0f)]
        [TestCase(30f)]
        [TestCase(195f)]
        public void Garden_OnUnevenGround_NoPostBoardLegOrSupportFloats(float yaw)
        {
            var field = UnevenField();
            var garden = Make(Prefabs.Garden);
            garden.PlaceOn(field, Mogul.Simulation.Terrain.MapProfile.Base, GardenSpot, yaw);
            var rootY = garden.transform.position.y;
            Assert.AreEqual(Ground(field, new Vector3(GardenSpot.x, 0f, GardenSpot.y)), rootY, 1e-4f);
            Assert.AreEqual(yaw, garden.transform.eulerAngles.y, 1e-2f);

            Assert.GreaterOrEqual(garden.DrapedMeshes.Count, 5, "netting and conveyor LOD0/LOD1 and the distant level are draped");
            var feet = 0;
            foreach (var (filter, source, draped) in garden.DrapedMeshes)
            {
                var t = filter.transform;
                var before = source.vertices;
                var after = draped.vertices;
                for (var i = 0; i < before.Length; i++)
                {
                    // The prefab's height above its ground plane is kept above the ground under the vertex.
                    var height = garden.transform.InverseTransformPoint(t.TransformPoint(before[i])).y;
                    var world = t.TransformPoint(after[i]);
                    Assert.AreEqual(height, world.y - Ground(field, world), 2e-3f, $"{filter.name} vertex {i}");
                    if (math.abs(height) < 1e-3f)
                    {
                        feet++;
                    }
                }
            }

            Assert.Greater(feet, 100, "the post feet, panel bottoms and conveyor base sit on the ground");

            var boards = garden.Boards.GetComponentsInChildren<MeshFilter>(true);
            Assert.AreEqual(SkiSchoolCatalogue.GardenBoards * 2, boards.Length, "five boards at LOD0 and LOD1");
            // The figures (gates, arches, tunnel) stand on their own sampled ground like the boards (5.2).
            var figures = garden.Figures.GetComponentsInChildren<MeshFilter>(true);
            Assert.AreEqual(9 * 2, figures.Length, "nine figures at LOD0 and LOD1");
            foreach (var board in boards.Concat(figures))
            {
                var foot = board.transform.position;
                var side = board.transform.right;
                side.y = 0f;
                side = side.normalized * SkiGardenView.BoardLegHalfSpreadM;
                foreach (var p in new[] { foot - side, foot, foot + side })
                {
                    Assert.LessOrEqual(foot.y, Ground(field, p) + 1e-3f, $"{board.name}: its legs reach the ground");
                }

                Assert.Less(Ground(field, foot) - foot.y, 0.6f, $"{board.name}: not sunk into the ground");
            }
        }

        [Test]
        public void Conveyor_FollowsTheSlope_Within30cmAbove_And10cmInto_TheGround()
        {
            var field = UnevenField();
            var garden = Make(Prefabs.Garden);
            const float yaw = 30f;
            garden.PlaceOn(field, Mogul.Simulation.Terrain.MapProfile.Base, GardenSpot, yaw);
            var bottom = SkiSchoolCatalogue.ConveyorBottomLocal;
            // The belt base is straight between the 2 m section ends, which stand on the ground.
            for (var s = 0f; s <= SkiSchoolCatalogue.ConveyorLengthM; s += 0.25f)
            {
                var section = math.min(math.floor(s / 2f), SkiSchoolCatalogue.ConveyorLengthM / 2f - 1f);
                var a = SkiGardenPlacement.ToWorld(GardenSpot, yaw, bottom + new float2(0f, section * 2f));
                var b = SkiGardenPlacement.ToWorld(GardenSpot, yaw, bottom + new float2(0f, section * 2f + 2f));
                var p = SkiGardenPlacement.ToWorld(GardenSpot, yaw, bottom + new float2(0f, s));
                var u = (s - section * 2f) / 2f;
                var baseY = math.lerp(SkiGardenView.GroundY(field, Mogul.Simulation.Terrain.MapProfile.Base, a.x, a.y), SkiGardenView.GroundY(field, Mogul.Simulation.Terrain.MapProfile.Base, b.x, b.y), u);
                var ground = SkiGardenView.GroundY(field, Mogul.Simulation.Terrain.MapProfile.Base, p.x, p.y);
                Assert.LessOrEqual(baseY - ground, 0.3f, $"at {s} m the belt floats");
                Assert.LessOrEqual(ground - baseY, 0.1f, $"at {s} m the belt cuts into the ground");
            }

            var conveyor = garden.Conveyor.GetComponentsInChildren<MeshFilter>().First(f => f.name.EndsWith("_LOD0"));
            var bounds = conveyor.GetComponent<Renderer>().bounds;
            var top = SkiGardenPlacement.ToWorld(GardenSpot, yaw, SkiSchoolCatalogue.ConveyorTopLocal);
            var bottomWorld = SkiGardenPlacement.ToWorld(GardenSpot, yaw, bottom);
            // The hoops and the loading-end canopy stand up to about 2.4 m over the belt (game-art-detail-ski-school 3.2).
            var height = garden.DrapedMeshes.First(d => d.Filter == conveyor).Source.bounds.max.y;
            Assert.AreEqual(SkiGardenView.GroundY(field, Mogul.Simulation.Terrain.MapProfile.Base, top.x, top.y) - SkiGardenView.GroundY(field, Mogul.Simulation.Terrain.MapProfile.Base, bottomWorld.x, bottomWorld.y),
                bounds.size.y - height, 2f, "the conveyor climbs with the slope");

            // Hoops, ridge rail and canopy follow the belt on the slope (5.2): every hoop-height vertex stays at its
            // prefab height above the ground under it, so none leans off the conveyor or sinks into the hill.
            var (_, source, draped) = garden.DrapedMeshes.First(d => d.Filter == conveyor);
            var before = source.vertices;
            var after = draped.vertices;
            var hoops = 0;
            for (var i = 0; i < before.Length; i++)
            {
                if (before[i].y < 1f)
                {
                    continue;
                }

                hoops++;
                var world = conveyor.transform.TransformPoint(after[i]);
                var above = world.y - SkiGardenView.GroundY(field, Mogul.Simulation.Terrain.MapProfile.Base, world.x, world.z);
                Assert.AreEqual(garden.transform.InverseTransformPoint(conveyor.transform.TransformPoint(before[i])).y, above, 2e-3f,
                    $"hoop / canopy vertex {i}");
            }

            Assert.Greater(hoops, 100, "hoops, ridge rail and canopy above 1 m");
        }

        [Test]
        public void SnowLevels_ShowOnBoardsAndSkirts_TheBeltStaysClear()
        {
            var garden = Make(Prefabs.Garden);
            var school = Make(Prefabs.School);
            garden.PlaceOn(UnevenField(), Mogul.Simulation.Terrain.MapProfile.Base, GardenSpot, 0f);
            var palette = AssetDatabase.LoadAssetAtPath<Material>("Assets/Mogul/Content/Materials/MogulPaletteDetail.mat");
            foreach (BuildingSnowLevel level in System.Enum.GetValues(typeof(BuildingSnowLevel)))
            {
                garden.SetSnowLevelOverride(level);
                school.SetSnowLevelOverride(level);
                var roof = garden.RoofMaterial(level);
                Assert.IsNotNull(roof);
                foreach (var group in new[] { garden.Boards, garden.Conveyor, garden.Figures })
                {
                    var lod0 = group.GetComponentsInChildren<Renderer>(true).Where(r => r.name.EndsWith("_LOD0")).ToArray();
                    Assert.IsNotEmpty(lod0);
                    foreach (var r in lod0)
                    {
                        CollectionAssert.Contains(r.sharedMaterials, roof, $"{r.name} shows {level}");
                        Assert.IsFalse(r.sharedMaterials.Any(m => m != roof && garden.IsRoofMaterial(m)), $"{r.name}: one level only");
                    }
                }

                var belt = garden.Conveyor.GetComponentsInChildren<Renderer>(true).First(r => r.name.EndsWith("_LOD0"));
                CollectionAssert.Contains(belt.sharedMaterials, palette, "the belt is on the detail material, never snow");

                foreach (var r in school.RoofRenderers)
                {
                    Assert.AreSame(school.RoofMaterial(level), r.sharedMaterials[school.RoofSlot], $"school roof at {level}");
                }

                Assert.AreEqual(level == BuildingSnowLevel.Heavy, school.HeavyCap.activeSelf);
                Assert.AreSame(school.ImpostorMesh(level), school.Impostor.sharedMesh);
            }
        }

        [Test]
        public void School_StandsOnItsFloor_WithAPlinthBelowTheLowestGround()
        {
            var field = UnevenField();
            var school = Make(Prefabs.School);
            var result = school.Place(field, Mogul.Simulation.Terrain.MapProfile.Base, SchoolSpot, 15f);
            Assert.IsTrue(result.IsValid, result.Issue.ToString());
            Assert.AreEqual(Mogul.Simulation.Terrain.MapProfile.Base.ToWorldY(result.FloorAltitude), school.transform.position.y, 1e-3f);
            Assert.IsNotNull(school.Plinth.sharedMesh);
            Assert.AreEqual(result.FloorAltitude - result.MinGroundAltitude + SkiSchoolView.PlinthBelowM, school.PlinthDepth, 1e-4f);
        }

        /// <summary>
        /// The Heavy banks (game-art-detail-ski-school 5.3): on uneven ground a side's bank is hidden where the floor
        /// stands more than 0.5 m above the terrain under it and kept where it does not; on flat ground all four stay.
        /// </summary>
        [TestCase(15f)]
        [TestCase(105f)]
        public void School_HidesTheBank_OnSidesWhereTheFloorStandsHigh(float yaw)
        {
            var field = UnevenField();
            var school = Make(Prefabs.School);
            Assert.AreEqual(4, school.SnowBanks.Count, "a bank per wall side");
            var result = school.Place(field, Mogul.Simulation.Terrain.MapProfile.Base, SchoolSpot, yaw);
            Assert.AreNotEqual(SkiPlacementIssue.OutsideMap, result.Issue);
            foreach (var bank in school.SnowBanks)
            {
                var filter = bank.GetComponent<MeshFilter>();
                var expected = SkiSchoolView.BankVisible(filter.sharedMesh.bounds, result.FloorAltitude, local =>
                {
                    var world = filter.transform.TransformPoint(local);
                    return field.AltitudeAt(world.x, world.z);
                });
                Assert.AreEqual(expected, bank.gameObject.activeSelf, $"{bank.name} at yaw {yaw}");
            }

            // The rule itself: a bank whose ground lies 0.4 m below the floor stays, 0.6 m below goes.
            var b = new Bounds(new Vector3(0f, 0.2f, 5f), new Vector3(12f, 0.4f, 1f));
            Assert.IsTrue(SkiSchoolView.BankVisible(b, 100f, _ => 99.6f));
            Assert.IsFalse(SkiSchoolView.BankVisible(b, 100f, p => p.x > 5f ? 99.4f : 100f), "one low end is enough");

            var flat = Make(Prefabs.School);
            flat.PlaceAt(Mogul.Simulation.Terrain.MapProfile.Base, SchoolSpot, 0f, 100f, 100f, FlatField(100f));
            Assert.IsTrue(flat.SnowBanks.All(r => r.gameObject.activeSelf), "all banks stay on flat ground");
        }

        // --- 4.2 presenters and previews ----------------------------------------------------------------------------

        /// <summary>
        /// A session on <see cref="UnevenField"/> where every spot is buildable. A session without its own play area falls
        /// back to the static <c>PlayArea.Current</c>, which a Game scene left loaded by an earlier test class still
        /// publishes (the base map's start area, which does not hold these spots); this field has no areas.
        /// </summary>
        private static GameSession Session()
        {
            var session = GameSession.FromMap(UnevenField(), new MapCover());
            session.InPlayArea = _ => true;
            return session;
        }

        [Test]
        public void Building_SpawnsOneViewEach_AtTheSessionsPlacement()
        {
            var session = Session();
            var presenter = NewObject<SkiSchoolPresenter>("Ski school");
            presenter.Prefabs = Prefabs;
            presenter.Attach(session);
            Assert.AreEqual(0, presenter.Gardens.Count);

            var garden = new BuildSkiGardenCommand(GardenSpot, 30f).Execute(session);
            Assert.IsTrue(garden.Built, garden.Placement.Issue.ToString());
            Assert.AreEqual(1, presenter.Gardens.Count);
            var gardenView = presenter.GardenViewOf(garden.Garden.Id);
            Assert.IsNotNull(gardenView);
            Assert.AreEqual(GardenSpot.x, gardenView.transform.position.x, 1e-3f);
            Assert.AreEqual(GardenSpot.y, gardenView.transform.position.z, 1e-3f);
            Assert.AreEqual(30f, gardenView.transform.eulerAngles.y, 1e-2f);
            CollectionAssert.Contains(BuildingSnowViews.All.ToList(), gardenView, "a built garden shows the snow");

            var school = new BuildSkiSchoolCommand(SchoolSpot, 0f).Execute(session);
            Assert.IsTrue(school.Built, school.Placement.Issue.ToString());
            Assert.AreEqual(1, presenter.Schools.Count);
            var schoolView = presenter.SchoolViewOf(school.School.Id);
            Assert.AreEqual(Mogul.Simulation.Terrain.MapProfile.Base.ToWorldY(school.School.FloorAltitude), schoolView.transform.position.y, 1e-3f);
            CollectionAssert.Contains(BuildingSnowViews.All.ToList(), schoolView);

            // A second presenter on the same session (a loaded game) shows what the registries hold.
            var loaded = NewObject<SkiSchoolPresenter>("Loaded");
            loaded.Prefabs = Prefabs;
            loaded.Attach(session);
            Assert.AreEqual(1, loaded.Gardens.Count);
            Assert.AreEqual(1, loaded.Schools.Count);
        }

        [Test]
        public void Previews_DoNotGrowTheSnowViews_AndTintWhenInvalid()
        {
            var session = Session();
            var before = BuildingSnowViews.All.Count;
            var parent = new GameObject("Previews").transform;
            _made.Add(parent.gameObject);
            var garden = SkiSchoolPreview.Create(parent, Prefabs, SkiSchoolItemKind.SkiGarden);
            var school = SkiSchoolPreview.Create(parent, Prefabs, SkiSchoolItemKind.SkiSchool);
            garden.ShowGarden(session.CheckSkiGarden(GardenSpot, 0f), GardenSpot, 0f, session.Field, session.Profile);
            school.ShowSchool(session.CheckSkiSchool(SchoolSpot, 0f), SchoolSpot, 0f, session.Profile);
            Assert.AreEqual(before, BuildingSnowViews.All.Count, "previews are not registered for snow");
            Assert.IsTrue(garden.Garden.IsPreview);
            Assert.IsFalse(SkiGardenView.All.Contains(garden.Garden));
            Assert.IsTrue(garden.IsValid);
            Assert.IsFalse(garden.IsFullyTinted);
            Assert.IsTrue(parent.GetComponentsInChildren<Collider>(true).All(c => !c.enabled));

            Assert.AreEqual(SkiPlacementIssue.NoSkiGarden, school.Issue, "no garden yet");
            Assert.IsTrue(school.IsFullyTinted, "an invalid spot tints the whole preview");
            Assert.AreEqual(GardenSpot.x, garden.Garden.transform.position.x, 1e-3f);
        }

        // --- 4.3 instructors ----------------------------------------------------------------------------------------

        [Test]
        public void Instructors_ThreeInTheNearestGarden_FollowTheCount()
        {
            var session = Session();
            var presenter = NewObject<SkiInstructorPresenter>("Instructors");
            presenter.Attach(session);
            var far = new BuildSkiGardenCommand(new float2(300f, 470f), 0f).Execute(session);
            var near = new BuildSkiGardenCommand(GardenSpot, 0f).Execute(session);
            Assert.IsTrue(far.Built && near.Built);
            var school = new BuildSkiSchoolCommand(SchoolSpot, 0f).Execute(session).School;
            Assert.IsNotNull(school);

            var figures = presenter.FiguresOf(school.Id).ToList();
            Assert.AreEqual(3, figures.Count, "a new school shows its 3 instructors");
            var names = string.Join(" ", figures.Select(f => f.name));
            StringAssert.Contains("Male", names);
            StringAssert.Contains("Female", names);
            StringAssert.Contains("Skis", names);
            StringAssert.Contains("Board", names);
            var footprint = near.Garden.Footprint;
            foreach (var f in figures)
            {
                var p = new float2(f.transform.position.x, f.transform.position.z);
                Assert.Less(math.distance(p, GardenSpot), math.distance(p, far.Garden.Centre), "in the nearest garden");
                var local = math.mul(quaternion.RotateY(math.radians(-near.Garden.YawDegrees)), new float3(p.x - GardenSpot.x, 0f, p.y - GardenSpot.y));
                Assert.LessOrEqual(math.abs(local.x), SkiSchoolCatalogue.GardenWidthM / 2f, f.name);
                Assert.LessOrEqual(math.abs(local.z), SkiSchoolCatalogue.GardenLengthM / 2f, f.name);
                Assert.AreEqual(SkiGardenView.GroundY(session.Field, session.Profile, p.x, p.y), f.transform.position.y, 1e-3f, "standing on the ground");
            }

            Assert.IsTrue(new HireInstructorCommand(school.Id).Execute(session));
            Assert.IsTrue(new HireInstructorCommand(school.Id).Execute(session));
            Assert.AreEqual(5, presenter.FiguresOf(school.Id).Count);
            Assert.AreEqual(5, presenter.FigureCount);
            CollectionAssert.AreEqual(figures, presenter.FiguresOf(school.Id).Take(3).ToList(), "the first three stay");

            Assert.IsTrue(new DismissInstructorCommand(school.Id).Execute(session));
            Assert.IsTrue(new DismissInstructorCommand(school.Id).Execute(session));
            CollectionAssert.AreEqual(figures, presenter.FiguresOf(school.Id).ToList(), "the last two are removed");
        }

        [Test]
        public void Teaching_AnInstructorIsDrawnAtItsGroupsHead_AndReturnsToItsSpotAfterTheSession()
        {
            var session = Session();
            var presenter = NewObject<SkiInstructorPresenter>("Instructors");
            presenter.Attach(session);
            Assert.IsTrue(new BuildSkiGardenCommand(GardenSpot, 0f).Execute(session).Built);
            var school = new BuildSkiSchoolCommand(SchoolSpot, 0f).Execute(session).School;
            var figures = presenter.FiguresOf(school.Id).ToList();
            Assert.IsTrue(presenter.TryStandingPose(figures[1], out var standing));

            var head = GardenSpot + new float2(4f, 6f);
            presenter.Place(new[] { new Mogul.Simulation.Visitors.TeachingInstructor(school.Id, 1, head) });
            var p = figures[1].transform.position;
            Assert.AreEqual(head.x, p.x, 1e-3f);
            Assert.AreEqual(head.y, p.z, 1e-3f);
            Assert.AreEqual(SkiGardenView.GroundY(session.Field, session.Profile, head.x, head.y), p.y, 1e-3f, "on the ground");
            Assert.IsTrue(presenter.TryStandingPose(figures[0], out var first));
            Assert.AreEqual(first.position, figures[0].transform.position, "a free instructor keeps its spot");

            presenter.Place(new Mogul.Simulation.Visitors.TeachingInstructor[0]);
            Assert.AreEqual(standing.position, figures[1].transform.position, "back at its spot after the session");
            Assert.AreEqual(standing.rotation, figures[1].transform.rotation);
        }
    }
}
