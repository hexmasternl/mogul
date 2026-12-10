using Mogul.Presentation.Selection;
using Mogul.Simulation.Viewing;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using static Mogul.Tests.Grooming.GroomingTestWorld;

namespace Mogul.Tests.Grooming
{
    /// <summary>slope-details "Selecting a slope" (task 4.1): tap, drag and build tool, on a WorldSelection with a fake ground.</summary>
    public sealed class SlopeSelectionTests
    {
        private GameObject _go;
        private WorldSelection _selection;

        [SetUp]
        public void SetUp()
        {
            WorldSelectionHub.Reset();
            _go = new GameObject("selection");
            _go.AddComponent<Camera>();
            _selection = _go.AddComponent<WorldSelection>();
            _selection.Camera = _go.GetComponent<Camera>();
            _selection.GroundAt = _ => new float2(600f, 700f);
            _selection.SlopeAt = p => p.Equals(new float2(600f, 700f)) ? 7 : 0;
        }

        [TearDown]
        public void TearDown()
        {
            WorldSelectionHub.Reset();
            Object.DestroyImmediate(_go);
        }

        [Test]
        public void TapOnASlope_SelectsIt()
        {
            _selection.PointerDown(new Vector2(200f, 200f));
            Assert.That(_selection.PointerUp(new Vector2(202f, 201f)), Is.True);
            Assert.That(WorldSelectionHub.Current, Is.EqualTo(new SelectionTarget(SelectionKind.Slope, 7)));
        }

        [Test]
        public void DragAcrossASlope_SelectsNothing()
        {
            _selection.PointerDown(new Vector2(200f, 200f));
            _selection.PointerMove(new Vector2(320f, 260f));
            Assert.That(_selection.PointerUp(new Vector2(400f, 300f)), Is.False);
            Assert.That(WorldSelectionHub.Current, Is.Null);
        }

        [Test]
        public void WithABuildToolOpen_TheSlopeIsNotSelected()
        {
            WorldSelectionHub.Blocked = () => true;
            _selection.PointerDown(new Vector2(200f, 200f));
            Assert.That(_selection.PointerUp(new Vector2(200f, 200f)), Is.False);
            Assert.That(WorldSelectionHub.Current, Is.Null);
        }

        [Test]
        public void TapBesideEverySlope_SelectsNothing()
        {
            _selection.GroundAt = _ => new float2(10f, 10f);
            _selection.PointerDown(new Vector2(200f, 200f));
            Assert.That(_selection.PointerUp(new Vector2(200f, 200f)), Is.False);
        }

        [Test]
        public void SlopeAt_FindsTheSlopeUnderAPoint_AndTheHighlightDrawsItsOutline()
        {
            var session = Session(At(12, 3, 11));
            var slope = BuildSlope(session, 600f, 1000f, 400f, 30f);
            Assert.That(session.SlopeNetwork.SlopeAt(new float2(605f, 700f)), Is.SameAs(slope));
            Assert.That(session.SlopeNetwork.SlopeAt(new float2(700f, 700f)), Is.Null);

            var highlight = _go.AddComponent<SlopeSelectionHighlight>();
            highlight.Show(slope);
            Assert.That(highlight.SlopeId, Is.EqualTo(slope.Id));
            Assert.That(highlight.PointCount, Is.GreaterThan(4), "an outline around the strip");
            highlight.Hide();
            Assert.That(highlight.PointCount, Is.EqualTo(0));
        }
    }
}
