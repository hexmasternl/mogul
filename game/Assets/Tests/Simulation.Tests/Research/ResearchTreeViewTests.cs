using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Mogul.Simulation.Research;
using Mogul.UI.Hud;
using NUnit.Framework;
using UnityEngine;

namespace Mogul.Tests.Research
{
    /// <summary>
    /// The research tree view's layout, node display, pan, zoom and taps without a running panel (game-research-tree
    /// tasks 4.1–4.3; the play-mode ResearchTreePanelTests drive the same view through real UI events).
    /// </summary>
    public sealed class ResearchTreeViewTests
    {
        private static ResearchTreeLayout Shipped() => ResearchTreeLayout.Compute(ResearchCatalogue.All);

        [Test]
        public void Layout_HasFiveLabelledLanesInOrder_WithEveryNodeInItsBranchLane()
        {
            var layout = Shipped();
            CollectionAssert.AreEqual(new[] { "Lifts", "Pistes & Snow", "Hospitality", "Infrastructure", "Operations" }, layout.Lanes.Select(l => l.Name).ToArray());
            for (var i = 1; i < layout.Lanes.Count; i++)
            {
                Assert.AreEqual(layout.Lanes[i - 1].Top + layout.Lanes[i - 1].Height, layout.Lanes[i].Top, 1e-3f, "lanes stack top to bottom");
            }

            Assert.AreEqual(ResearchCatalogue.All.Count, layout.Nodes.Count);
            foreach (var n in layout.Nodes)
            {
                var lane = layout.Lanes[n.Lane];
                Assert.AreEqual(((ResearchNode)n.Project).BranchKind, lane.Branch, n.Project.Id);
                Assert.GreaterOrEqual(n.Box.yMin, lane.Top, n.Project.Id);
                Assert.LessOrEqual(n.Box.yMax, lane.Top + lane.Height, n.Project.Id);
            }
        }

        [Test]
        public void Layout_PutsEveryNodeRightOfItsPrerequisites_WithoutOverlaps()
        {
            var layout = Shipped();
            foreach (var n in layout.Nodes)
            {
                foreach (var pre in n.Project.Prerequisites)
                {
                    Assert.IsTrue(layout.TryGet(pre, out var p), pre);
                    Assert.Greater(n.Box.xMin, p.Box.xMax, $"{n.Project.Id} right of {pre}");
                }

                foreach (var other in layout.Nodes.Where(o => o.Project != n.Project))
                {
                    Assert.IsFalse(n.Box.Overlaps(other.Box), $"{n.Project.Id} overlaps {other.Project.Id}");
                }
            }

            Assert.IsTrue(layout.TryGet("research.infrastructure.village-connection", out var village));
            Assert.IsTrue(layout.TryGet("research.lifts.gondola", out var gondola));
            Assert.Greater(village.Box.xMin, gondola.Box.xMax, "cross-branch prerequisites count too");
        }

        [Test]
        public void States_EachHaveTheirOwnTextAndIcon()
        {
            var texts = ResearchTreeView.States.Select(ResearchTreeView.StateText).ToArray();
            CollectionAssert.AreEquivalent(new[] { "Locked", "Available", "Queued", "In progress", "Invented", "Coming soon" }, texts);
            CollectionAssert.AllItemsAreUnique(ResearchTreeView.States.Select(ResearchTreeView.StateKey).ToArray());
            Assert.AreEqual("Coming soon", ResearchTreeView.StateText(new ResearchSystem().StateOf("research.snow.grooming-basics")));

            var uss = File.ReadAllText("Assets/Mogul/UI/Hud/ResearchPanel.uss");
            foreach (var state in ResearchTreeView.States.Where(s => s != ResearchNodeState.Invented))
            {
                StringAssert.Contains(".research-tree__state-icon--" + ResearchTreeView.StateKey(state) + " { background-image", uss, state + " has an icon");
            }

            var tree = uss.Substring(uss.IndexOf("/* Research tree view", System.StringComparison.Ordinal));
            Assert.IsFalse(Regex.IsMatch(tree, "#[0-9a-fA-F]{3,8}\\b|rgb\\("), "colours come from the design tokens of both themes");
            foreach (Match m in Regex.Matches(tree, "url\\(\"\\.\\./\\.\\./([^\"]+)\"\\)"))
            {
                Assert.IsTrue(File.Exists("Assets/Mogul/" + m.Groups[1].Value), m.Groups[1].Value);
            }
        }

        private static ResearchTreeCamera Camera()
        {
            var camera = new ResearchTreeCamera();
            camera.SetSizes(new Vector2(360f, 320f), Shipped().Size);
            return camera;
        }

        [Test]
        public void SmallestZoom_KeepsNodeBoxesAndButtonsAt44()
        {
            var camera = Camera();
            for (var i = 0; i < 20; i++)
            {
                camera.ZoomOut();
            }

            Assert.AreEqual(ResearchTreeCamera.MinZoom, camera.Zoom, 1e-6f);
            Assert.GreaterOrEqual(ResearchTreeLayout.NodeWidth * camera.Zoom, 44f);
            Assert.GreaterOrEqual(ResearchTreeLayout.NodeHeight * camera.Zoom, 44f);
            var uss = File.ReadAllText("Assets/Mogul/UI/Hud/ResearchPanel.uss");
            foreach (var rule in new[] { ".research-tree__control {", ".research-tree__card-action {", ".research-tree__card-close {" })
            {
                var body = uss.Substring(uss.IndexOf(rule, System.StringComparison.Ordinal));
                body = body.Substring(0, body.IndexOf('}'));
                StringAssert.Contains("min-width: 48px", body, rule);
                StringAssert.Contains("min-height: 48px", body, rule);
            }
        }

        [Test]
        public void PlusAndMinus_StepTheZoom_AroundTheCentre()
        {
            var camera = Camera();
            camera.Fit();
            var zoom = camera.Zoom;
            var centre = camera.ToContent(camera.Viewport * 0.5f);
            camera.ZoomIn();
            Assert.AreEqual(zoom * ResearchTreeCamera.ZoomStep, camera.Zoom, 1e-4f);
            camera.ZoomOut();
            Assert.AreEqual(zoom, camera.Zoom, 1e-4f);
            Assert.Less(Vector2.Distance(centre, camera.ToContent(camera.Viewport * 0.5f)), 1f, "zoom keeps the centre (when the pan clamp allows)");
        }

        [Test]
        public void Fit_FramesTheTree_AtNoLessThanTheSmallestZoom()
        {
            var big = new ResearchTreeCamera();
            big.SetSizes(new Vector2(2000f, 1200f), Shipped().Size);
            big.Fit();
            Assert.LessOrEqual(Shipped().Size.x * big.Zoom, 2000f + 1e-3f);
            Assert.LessOrEqual(Shipped().Size.y * big.Zoom, 1200f + 1e-3f);
            Assert.GreaterOrEqual(big.Offset.x, -1e-3f, "the whole tree is in view");
            Assert.GreaterOrEqual(big.Offset.y, -1e-3f);

            var small = Camera();
            small.ZoomIn();
            small.Fit();
            Assert.AreEqual(ResearchTreeCamera.MinZoom, small.Zoom, 1e-6f, "in a narrow panel Fit stops at the smallest zoom");
        }

        [Test]
        public void Pan_IsClamped_SoPartOfTheTreeStaysVisible()
        {
            var camera = Camera();
            camera.PanBy(new Vector2(100000f, 100000f));
            Assert.LessOrEqual(camera.Offset.x, camera.Viewport.x - ResearchTreeCamera.KeepVisible + 1e-3f);
            camera.PanBy(new Vector2(-1000000f, -1000000f));
            Assert.GreaterOrEqual(camera.Offset.x + camera.Content.x * camera.Zoom, ResearchTreeCamera.KeepVisible - 1e-3f);
            Assert.GreaterOrEqual(camera.Offset.y + camera.Content.y * camera.Zoom, ResearchTreeCamera.KeepVisible - 1e-3f);
            var before = camera.Offset;
            camera.Arrow(new Vector2(-1f, 0f));
            Assert.Greater(camera.Offset.x, before.x, "the left arrow shows more on the left");
        }

        [Test]
        public void OnePointerDrag_Pans_AndIsNotATap()
        {
            var camera = Camera();
            camera.PanBy(new Vector2(-200f, 0f));
            var gestures = new ResearchTreeGestures(camera);
            var before = camera.Offset;
            gestures.Down(1, new Vector2(200f, 100f), 0);
            gestures.Move(1, new Vector2(230f, 110f));
            gestures.Move(1, new Vector2(260f, 120f));
            Assert.IsTrue(gestures.Dragging);
            Assert.AreEqual(before + new Vector2(60f, 20f), camera.Offset);
            Assert.IsFalse(gestures.Up(1, new Vector2(260f, 120f), 100), "a drag never selects");
        }

        [Test]
        public void ShortStillPress_IsATap_ButASlowOneIsNot()
        {
            var gestures = new ResearchTreeGestures(Camera());
            gestures.Down(1, new Vector2(50f, 50f), 1000);
            gestures.Move(1, new Vector2(55f, 52f));
            Assert.IsTrue(gestures.Up(1, new Vector2(55f, 52f), 1200));
            gestures.Down(1, new Vector2(50f, 50f), 2000);
            Assert.IsFalse(gestures.Up(1, new Vector2(50f, 50f), 2400), "longer than 300 ms");
        }

        [Test]
        public void TwoPointerPinchOutwards_ZoomsInAroundThePinchCentre()
        {
            var camera = Camera();
            camera.Fit();
            var gestures = new ResearchTreeGestures(camera);
            var centre = new Vector2(180f, 160f);
            var anchored = camera.ToContent(centre);
            var zoom = camera.Zoom;
            gestures.Down(1, centre - new Vector2(40f, 0f), 0);
            gestures.Down(2, centre + new Vector2(40f, 0f), 10);
            gestures.Move(2, centre + new Vector2(80f, 0f));
            gestures.Move(1, centre - new Vector2(80f, 0f));
            Assert.Greater(camera.Zoom, zoom * 1.4f, "pinched to double the distance");
            Assert.Less(Vector2.Distance(anchored, camera.ToContent(centre)), 2f, "the content under the pinch centre stays");
            Assert.IsFalse(gestures.Up(2, centre, 50));
            Assert.IsFalse(gestures.Up(1, centre, 60), "a pinch is never a tap");
        }
    }
}
