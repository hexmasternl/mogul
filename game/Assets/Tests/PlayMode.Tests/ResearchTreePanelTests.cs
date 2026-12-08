using System;
using System.Collections;
using System.Linq;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Research;
using Mogul.Simulation.Session;
using Mogul.Simulation.Time;
using Mogul.Tools.Lifts;
using Mogul.UI.Build;
using Mogul.UI.Hud;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>
    /// The research tree view in the Research panel driven through UI events (game-research-tree tasks 4.1–4.3 and the
    /// integration check 5.1).
    /// </summary>
    public sealed class ResearchTreePanelTests : HudFixture
    {
        private const string TBar = "research.lifts.tbar";
        private const string Triple = "research.lifts.triple-chair";
        private const string Quad = "research.lifts.quad-chair";

        private static ResearchPanel Panel => GameUi.Research;

        private static ResearchTreeView Tree => Panel.Tree;

        private static GameSession Game => GameUi.Game;

        private static TowLiftBuildTool Tool => UnityEngine.Object.FindAnyObjectByType<TowLiftBuildTool>();

        private static IEnumerator Settle() { yield return new WaitForSecondsRealtime(0.3f); }

        private static void Send(EventBase evt, VisualElement target)
        {
            using (evt)
            {
                target.SendEvent(evt);
            }
        }

        private static IEnumerator Open()
        {
            Click(GameUi.ResortMenu.Pill, touch: true);
            yield return Settle();
            Click(GameUi.ResortMenu.EntryButton(ResearchPanel.EntryId), touch: true);
            yield return Settle();
            Assert.IsTrue(Panel.IsOpen);
        }

        private static string StateOf(string id) => Tree.NodeOf(id).Q<Label>(ResearchTreeView.NodeName(id) + "-state").text;

        [UnityTest]
        public IEnumerator Open_ShowsFiveLanes_Lines_AndComingSoon()
        {
            yield return NewGame();
            yield return Open();
            foreach (var (id, name) in new[] { ("lifts", "Lifts"), ("snow", "Pistes & Snow"), ("hospitality", "Hospitality"), ("infrastructure", "Infrastructure"), ("operations", "Operations") })
            {
                Assert.AreEqual(name, Tree.Content.Q<Label>("research-tree-lane-label-" + id)?.text, id);
            }

            Assert.AreEqual(ResearchCatalogue.All.Count, Tree.Content.Query(className: "research-tree__node").ToList().Count);
            CollectionAssert.Contains(Tree.Links.ToList(), (TBar, Triple), "a line from the T-bar to the Triple chair");
            Assert.Greater(Tree.NodeOf(Triple).layout.xMin, Tree.NodeOf(TBar).layout.xMax);
            Assert.AreEqual("Coming soon", StateOf("research.lifts.gondola"));
            Assert.AreEqual("Available", StateOf(TBar));
            Assert.AreEqual("Locked", StateOf(Quad));
            Assert.GreaterOrEqual(Tree.ControlOf("fit").worldBound.height, 44f);
        }

        [UnityTest]
        public IEnumerator TapLockedQuad_ListsTripleMissing_AndHasNoResearch()
        {
            yield return NewGame();
            yield return Open();
            Click(Tree.NodeOf(Quad), touch: true);
            yield return Frames(2);
            Assert.AreEqual(Quad, Tree.SelectedId);
            Assert.AreEqual(DisplayStyle.Flex, Tree.Card.resolvedStyle.display);
            StringAssert.Contains("Triple chairlift", Tree.Card.Q<Label>(ResearchTreeView.CardName + "-missing").text);
            Assert.IsNull(Tree.CardAction("research"));
            Assert.IsNull(Tree.CardAction("queue"));
        }

        [UnityTest]
        public IEnumerator ResearchFromTheTBarCard_MakesItInProgress([Values(false, true)] bool touch)
        {
            yield return NewGame();
            yield return Open();
            Click(Tree.NodeOf(TBar), touch);
            yield return Frames(2);
            Assert.IsNotNull(Tree.CardAction("research"));
            Click(Tree.CardAction("research"), touch);
            yield return Frames(2);
            Assert.AreEqual(TBar, Game.Research.ActiveId);
            Assert.AreEqual("In progress", StateOf(TBar));
            Assert.IsNotNull(Tree.NodeOf(TBar).Q(className: "research-tree__state-icon--in-progress"), "an icon, not only colour");
        }

        [UnityTest]
        public IEnumerator DragStartingOnANode_PansAndOpensNoCard()
        {
            yield return NewGame();
            yield return Open();
            var node = Tree.NodeOf(TBar);
            var before = Tree.Camera.Offset;
            var at = node.worldBound.center;
            Send(PointerDownEvent.GetPooled(new Event { type = EventType.MouseDown, mousePosition = at, button = 0, clickCount = 1 }), node);
            Send(PointerMoveEvent.GetPooled(new Event { type = EventType.MouseDrag, mousePosition = at + new Vector2(-40f, 0f), button = 0 }), node);
            Send(PointerMoveEvent.GetPooled(new Event { type = EventType.MouseDrag, mousePosition = at + new Vector2(-80f, 0f), button = 0 }), node);
            Send(PointerUpEvent.GetPooled(new Event { type = EventType.MouseUp, mousePosition = at + new Vector2(-80f, 0f), button = 0, clickCount = 1 }), node);
            yield return Frames(2);
            Assert.Less(Tree.Camera.Offset.x, before.x, "the tree panned");
            Assert.IsFalse(Tree.CardOpen, "a drag never opens a card");
        }

        [UnityTest]
        public IEnumerator EnterOpensTheFocusedNode_EscapeClosesItAndRefocuses()
        {
            yield return NewGame();
            yield return Open();
            var node = Tree.NodeOf(TBar);
            Assert.IsTrue(node.canGrabFocus);
            node.Focus();
            Send(NavigationSubmitEvent.GetPooled(), node);
            yield return Frames(2);
            Assert.AreEqual(TBar, Tree.SelectedId);
            Send(KeyDownEvent.GetPooled('\0', KeyCode.Escape, EventModifiers.None), node);
            yield return Frames(2);
            Assert.IsFalse(Tree.CardOpen, "Escape closes the card");
            Assert.IsTrue(Panel.IsOpen, "and leaves the panel open");
            Assert.AreSame(node, Panel.Panel.focusController.focusedElement, "focus returns to the node");
            Send(KeyDownEvent.GetPooled('\0', KeyCode.Return, EventModifiers.None), node);
            yield return Frames(2);
            Assert.AreEqual(TBar, Tree.SelectedId, "Enter opens it too");
        }

        [UnityTest]
        public IEnumerator OnScreenButtons_ZoomPanAndFit()
        {
            yield return NewGame();
            yield return Open();
            var zoom = Tree.Camera.Zoom;
            Click(Tree.ControlOf("zoom-in"), touch: true);
            yield return null;
            Assert.Greater(Tree.Camera.Zoom, zoom);
            Click(Tree.ControlOf("zoom-out"), touch: true);
            yield return null;
            Assert.AreEqual(zoom, Tree.Camera.Zoom, 1e-4f);
            var offset = Tree.Camera.Offset;
            Click(Tree.ControlOf("right"), touch: true);
            yield return null;
            Assert.Less(Tree.Camera.Offset.x, offset.x, "the right arrow shows more on the right");
            Click(Tree.ControlOf("fit"), touch: true);
            yield return null;
            Assert.GreaterOrEqual(Tree.Camera.Zoom, ResearchTreeCamera.MinZoom);
            yield return null;
            Assert.GreaterOrEqual(Tree.NodeOf(TBar).worldBound.height, 43.5f, "node boxes stay 44 tall in panel pixels");
            Assert.GreaterOrEqual(Tree.NodeOf(TBar).worldBound.width, 43.5f);
        }

        private static void CrossMidnight()
        {
            var day = GameCalendar.DayIndexAt(Game.Calendar.GameSeconds);
            Game.Calendar.Set((day + 1) * GameCalendar.SecondsPerDay - 1);
            for (var guard = 0; GameCalendar.DayIndexAt(Game.Calendar.GameSeconds) == day && guard < 100; guard++)
            {
                Game.Step();
            }
        }

        /// <summary>
        /// Task 5.1: a new game offers only the Button lift among the built lift types (the Double chair is in the start
        /// set but has no build tool yet), Research ▸ the tree, pan and zoom by the on-screen buttons, research the T-bar
        /// at Medium from its card, run the days until it is invented: a notification, the T-bar buildable and the Triple
        /// chair node Available.
        /// </summary>
        [UnityTest]
        public IEnumerator Scenario_ResearchTheTBarFromTheTree()
        {
            yield return NewGame();
            Assert.IsTrue(Game.IsUnlocked(TowLiftCatalogue.ButtonId) && Game.IsUnlocked(Mogul.Simulation.Lifts.Chair.ChairLiftCatalogue.DoubleId));
            Click(GameUi.BuildMenu.BuildButton);
            yield return null;
            Click(GameUi.BuildMenu.TileOf(BuildCategory.Lifts));
            yield return Frames(2);
            Assert.IsFalse(Tool.Picker.IsLocked(TowLiftCatalogue.Button));
            Assert.IsTrue(Tool.Picker.IsLocked(TowLiftCatalogue.TBar));
            Click(Tool.Picker.CancelButton);
            yield return Frames(2);

            yield return Open();
            Click(Panel.BudgetButton(ResearchBudget.Medium), touch: true);
            yield return Frames(2);
            Click(Tree.ControlOf("zoom-in"), touch: true);
            Click(Tree.ControlOf("down"), touch: true);
            Click(Tree.ControlOf("up"), touch: true);
            Click(Tree.ControlOf("fit"), touch: true);
            yield return Frames(2);
            Click(Tree.NodeOf(TBar), touch: true);
            yield return Frames(2);
            Click(Tree.CardAction("research"), touch: true);
            yield return Frames(2);
            Assert.AreEqual(TBar, Game.Research.ActiveId);
            Click(Panel.CloseButton, touch: true);
            yield return Frames(2);

            while (!Game.Research.IsInvented(TBar) && Game.Today < new DateTime(2027, 1, 1))
            {
                CrossMidnight();
            }

            Assert.IsTrue(Game.Research.IsInvented(TBar));
            yield return Frames(3);
            Assert.AreEqual("T-bar lift invented", Hud.Drawer.Queue.Shown.Title, "a notification fires");
            Assert.IsTrue(Game.IsUnlocked(TowLiftCatalogue.TBarId), "the T-bar can be built");
            yield return Open();
            Assert.AreEqual("Available", StateOf(Triple));
            Assert.AreEqual("Invented", StateOf(TBar));
        }
    }
}
