using System.Collections.Generic;
using Mogul.Presentation.Selection;
using Mogul.Presentation.Visitors;
using Mogul.Simulation.Viewing;
using NUnit.Framework;
using UnityEngine;

namespace Mogul.Tests
{
    /// <summary>visitor-inspection "Selecting a visitor": taps, drags and build tools through <see cref="WorldSelection"/> (game-play-visitor-inspect 3.1).</summary>
    public sealed class VisitorPickingPlayTests
    {
        private sealed class Crowd : IVisitorRenderSource
        {
            public readonly List<VisitorRenderInstance> Items = new List<VisitorRenderInstance>();

            public int Count => Items.Count;

            public System.ReadOnlySpan<VisitorRenderInstance> Instances => Items.ToArray();
        }

        private GameObject _camera;
        private GameObject _picker;
        private Crowd _crowd;
        private WorldSelection _selection;
        private Camera _cam;

        [SetUp]
        public void SetUp()
        {
            WorldSelectionHub.Reset();
            _camera = new GameObject("Pick camera", typeof(Camera));
            _cam = _camera.GetComponent<Camera>();
            _camera.transform.SetPositionAndRotation(new Vector3(0f, 30f, -60f), Quaternion.Euler(25f, 0f, 0f));
            _picker = new GameObject("Pick", typeof(WorldSelection));
            _selection = _picker.GetComponent<WorldSelection>();
            _selection.Camera = _cam;
            _crowd = new Crowd();
            _selection.VisitorSource = _crowd;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_camera);
            Object.DestroyImmediate(_picker);
            WorldSelectionHub.Reset();
        }

        private Vector2 ScreenOf(Vector3 world, float lift = VisitorPicker.BodyCentreM)
        {
            var p = _cam.WorldToScreenPoint(world + Vector3.up * lift);
            return new Vector2(p.x, p.y);
        }

        [Test]
        public void ATapBesideASkier_SelectsThem_AndADragSelectsNothing()
        {
            _crowd.Items.Add(new VisitorRenderInstance { Id = 12, Position = new Vector3(5f, 0f, 40f), HeightScale = 1f });
            var at = ScreenOf(new Vector3(5f, 0f, 40f));
            _selection.PointerDown(at + new Vector2(15f, 0f));
            Assert.IsTrue(_selection.PointerUp(at + new Vector2(15f, 0f)));
            Assert.AreEqual(new SelectionTarget(SelectionKind.Visitor, 12), WorldSelectionHub.Current);

            WorldSelectionHub.Clear();
            _selection.PointerDown(at);
            _selection.PointerMove(at + new Vector2(60f, 0f));
            Assert.IsFalse(_selection.PointerUp(at + new Vector2(60f, 0f)), "a drag selects nothing");
            Assert.IsNull(WorldSelectionHub.Current);
        }

        [Test]
        public void AnOpenBuildTool_SelectsNothing_AndAnUndrawnVisitorCannotBePicked()
        {
            var at = ScreenOf(new Vector3(5f, 0f, 40f));
            WorldSelectionHub.Blocked = () => true;
            _crowd.Items.Add(new VisitorRenderInstance { Id = 3, Position = new Vector3(5f, 0f, 40f), HeightScale = 1f });
            _selection.PointerDown(at);
            Assert.IsFalse(_selection.PointerUp(at), "a build tool is open");

            WorldSelectionHub.Blocked = null;
            _crowd.Items.Clear(); // a visitor inside a building is not in the render source
            _selection.PointerDown(at);
            Assert.IsFalse(_selection.PointerUp(at));
            Assert.IsNull(WorldSelectionHub.Current);
        }
    }
}
