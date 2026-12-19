using System.Collections.Generic;
using System.Linq;
using Mogul.Presentation.Staff;
using Mogul.Presentation.Visitors;
using Mogul.Simulation.Visitors.Appearance;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Mogul.Tests
{
    /// <summary>
    /// <see cref="StaffRenderSource"/> (game-art-detail-staff-uniforms 2.2, spec staff-figures "No new materials for
    /// staff"): staff anchors are drawn through the visitor instanced path in their fixed look, with no renderer or
    /// material of their own.
    /// </summary>
    public sealed class StaffRenderSourceTests
    {
        private const string Folder = "Assets/Mogul/Content/Models/Characters/Visitors/";

        private readonly List<GameObject> _objects = new List<GameObject>();
        private VisitorRenderer _renderer;
        private Camera _camera;

        private static VisitorCharacterSet Set => AssetDatabase.LoadAssetAtPath<VisitorCharacterSet>(Folder + "VisitorCharacterSet.asset");

        [SetUp]
        public void SetUp()
        {
            _renderer = new VisitorRenderer(
                Set,
                AssetDatabase.LoadAssetAtPath<Material>("Assets/Mogul/Content/Materials/Visitor.mat"),
                AssetDatabase.LoadAssetAtPath<ComputeShader>("Assets/Mogul/Presentation/Shaders/VisitorCull.compute"));
            _camera = new GameObject("Staff camera").AddComponent<Camera>();
            _camera.enabled = false;
            _camera.fieldOfView = 60f;
            _camera.transform.SetPositionAndRotation(new Vector3(0f, 6f, -12f), Quaternion.Euler(20f, 0f, 0f));
            _objects.Add(_camera.gameObject);
        }

        [TearDown]
        public void TearDown()
        {
            _renderer.Dispose();
            foreach (var o in _objects)
            {
                Object.DestroyImmediate(o);
            }

            _objects.Clear();
        }

        private StaffFigure Figure(StaffKind kind, int id, Vector3 at, string clip, VisitorSex? sex = null)
        {
            var go = new GameObject($"{kind} {id}");
            _objects.Add(go);
            go.transform.position = at;
            return StaffFigure.On(go, kind, id, clip, sex);
        }

        [Test]
        public void TenInstructorsAndFourMechanics_AddNoMaterial_AndUseTheVisitorMaterial()
        {
            var materials = Resources.FindObjectsOfTypeAll<Material>().Length;
            var others = StaffFigure.Active.Count; // anchors other tests left in the scene
            for (var i = 0; i < 10; i++)
            {
                Figure(StaffKind.Instructor, i, new Vector3(i * 1.3f - 6f, 0f, 4f), i % 2 == 0 ? "Ready_Ski" : "Ready_Board", i % 2 == 0 ? VisitorSex.Male : VisitorSex.Female);
            }

            for (var i = 0; i < 4; i++)
            {
                Figure(StaffKind.Worker, 100 + i, new Vector3(i * 1.5f, 0f, 8f), i % 2 == 0 ? "Rest_Stand" : "Rest_Sit");
            }

            var source = new StaffRenderSource();
            source.Fill(Set);
            _renderer.Source = source;
            _renderer.Draw(_camera, 1f);
            _renderer.Draw(_camera, 1.1f);

            Assert.AreEqual(others + 14, source.Count);
            Assert.AreEqual(source.Count, _renderer.Count);
            Assert.AreEqual(materials, Resources.FindObjectsOfTypeAll<Material>().Length, "no material was made");
            Assert.IsTrue(_objects.All(o => o.GetComponentInChildren<Renderer>() == null), "anchors have no renderer");
        }

        [Test]
        public void Instances_CarryTheStaffCharacterClipAndFixedLook()
        {
            var set = Set;
            var worker = Figure(StaffKind.Worker, 3, new Vector3(2f, 0f, 5f), "Rest_Sit");
            worker.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            var instructor = Figure(StaffKind.Instructor, 1, new Vector3(-2f, 0f, 5f), "Run_Straight_Board", VisitorSex.Female);

            var source = new StaffRenderSource();
            source.Fill(set);
            var items = source.Instances.ToArray();
            var w = items.Single(i => i.Id == StaffRenderSource.DrawId(StaffKind.Worker, 3));
            var n = items.Single(i => i.Id == StaffRenderSource.DrawId(StaffKind.Instructor, 1));

            Assert.Less(w.Id, 0, "staff ids are negative");
            Assert.AreEqual(set.IndexOf(worker.Look.CharacterId), w.Character);
            Assert.AreEqual(set.IndexOf("staff.instructor.female"), n.Character);
            Assert.AreEqual(set.Bones.IndexOf("Rest_Sit", VisitorSex.Male), w.Clip);
            Assert.AreEqual(set.Bones.IndexOf("Run_Straight_Board", VisitorSex.Male), n.Clip);
            Assert.AreEqual(StaffLook.For(StaffKind.Worker, 3).PackedColours, w.Colours);
            Assert.AreEqual(Mathf.PI / 2f + Mathf.PI, w.Yaw, 1e-4f, "faces the anchor's forward (the character faces −Z)");
            Assert.AreEqual(worker.transform.position, w.Position);
        }
    }
}
