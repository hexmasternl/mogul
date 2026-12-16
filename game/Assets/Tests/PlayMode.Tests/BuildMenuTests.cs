using System;
using System.Collections;
using Mogul.UI.Build;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>A build tool for play-mode tests: shows a Confirm button in the tool layer and ends when told.</summary>
    public sealed class FakePlayTool : IBuildTool
    {
        public bool IsActive { get; private set; }

        public int Begins { get; private set; }

        public event Action Ended;

        public void Begin(VisualElement layer)
        {
            Begins++;
            IsActive = true;
            layer?.Add(new Button(End) { name = "fake-tool-confirm", text = "Confirm" });
        }

        public void End()
        {
            if (!IsActive)
            {
                return;
            }

            IsActive = false;
            Ended?.Invoke();
        }
    }

    /// <summary>The Build button and its row (spec build-menu; game-player-hud task 5.3).</summary>
    public sealed class BuildMenuTests : HudFixture
    {
        private static BuildMenuController BuildMenu => GameUi.BuildMenu;

        private static VisualElement Focused => (VisualElement)HudRoot.focusController.focusedElement;

        private static void Send(EventBase evt, VisualElement target)
        {
            using (evt)
            {
                target.SendEvent(evt);
            }
        }

        private static IEnumerator Settle() { yield return new WaitForSecondsRealtime(0.3f); }

        private IEnumerator NewGameWithOpenRow()
        {
            yield return NewGame();
            UseClearedScreenSize(1920, 1080);
            yield return Frames(2);
            Click(BuildMenu.BuildButton);
            yield return Settle();
        }

        [UnityTest]
        public IEnumerator Build_OpensAndClosesTheRow_AndTogglesItsSelectedState([Values(false, true)] bool touch)
        {
            yield return NewGame();
            yield return Frames(2);
            Assert.IsFalse(BuildMenu.IsOpen);
            Assert.IsFalse(IsShown(BuildMenu.Row), "closed at the start");

            Click(BuildMenu.BuildButton, touch);
            yield return Settle();
            Assert.IsTrue(BuildMenu.IsOpen);
            Assert.IsTrue(IsShown(BuildMenu.Row));
            Assert.IsTrue(BuildMenu.BuildButton.ClassListContains(BuildMenuController.SelectedClass), "Build shows as selected");
            Assert.LessOrEqual(BuildMenu.Row.worldBound.yMax, BuildMenu.BuildButton.worldBound.yMin, "the row is above Build");

            Click(BuildMenu.BuildButton, touch);
            yield return Settle();
            Assert.IsFalse(BuildMenu.IsOpen);
            Assert.IsFalse(IsShown(BuildMenu.Row), "folded away and display: none");
            Assert.IsFalse(BuildMenu.BuildButton.ClassListContains(BuildMenuController.SelectedClass));
        }

        [UnityTest]
        public IEnumerator Options_AreInOrder_AtLeast72Square_With8PxGaps()
        {
            yield return NewGameWithOpenRow();
            var previous = (Rect?)null;
            foreach (var (category, label) in new[] { (BuildCategory.Slopes, "Slopes"), (BuildCategory.Lifts, "Lifts"), (BuildCategory.Accommodation, "Accommodation"), (BuildCategory.Services, "Services"), (BuildCategory.FoodAndDrink, "Food & drink") })
            {
                var tile = BuildMenu.TileOf(category);
                var rect = tile.worldBound;
                Assert.GreaterOrEqual(tile.layout.width, 72f, label + " width");
                Assert.GreaterOrEqual(tile.layout.height, 72f, label + " height");
                Assert.AreEqual(label, tile.Q<Label>(className: "build-tile__label").text);
                Assert.IsNotNull(tile.Q(className: "build-tile__icon").resolvedStyle.backgroundImage.vectorImage, label + " icon");
                if (previous.HasValue)
                {
                    Assert.GreaterOrEqual(rect.xMin - previous.Value.xMax, 8f - 0.5f, label + " gap");
                    Assert.Greater(rect.xMin, previous.Value.xMin, "left to right");
                }

                previous = rect;
            }
        }

        [UnityTest]
        public IEnumerator DisabledOption_IsInert_AndTheRowStaysOpen([Values(false, true)] bool touch)
        {
            yield return NewGame();
            // The Game scene registers a tool for every category (the terrain editor is Slopes); take one away.
            Assert.IsTrue(BuildMenu.Registry.Unregister(BuildCategory.Slopes));
            UseClearedScreenSize(1920, 1080);
            yield return Frames(2);
            Click(BuildMenu.BuildButton);
            yield return Settle();
            var slopes = BuildMenu.TileOf(BuildCategory.Slopes);
            Assert.IsFalse(slopes.enabledSelf);
            Click(slopes, touch);
            yield return Settle();
            Assert.IsTrue(BuildMenu.IsOpen, "the row stays open");
            Assert.IsNull(BuildMenu.Active, "no tool starts");
            Assert.IsFalse(BuildMenu.Choose(BuildCategory.Slopes));
        }

        [UnityTest]
        public IEnumerator ChoosingLifts_ClosesTheRow_StartsTheTool_HidesBuild_AndEndingBringsBuildBack([Values(false, true)] bool touch)
        {
            yield return NewGame();
            var tool = new FakePlayTool();
            BuildMenu.Registry.Register(BuildCategory.Lifts, tool);
            UseClearedScreenSize(1920, 1080);
            yield return Frames(2);
            Click(BuildMenu.BuildButton, touch);
            yield return Settle();

            Click(BuildMenu.TileOf(BuildCategory.Lifts), touch);
            yield return Frames(2);
            Assert.AreEqual(1, tool.Begins, "the Lifts tool starts");
            Assert.AreSame(tool, BuildMenu.Active);
            Assert.IsFalse(BuildMenu.IsOpen, "the row folds away");
            Assert.IsFalse(BuildMenu.BuildButtonVisible);
            Assert.IsFalse(IsShown(BuildMenu.BuildButton), "Build steps aside for the tool");
            Assert.IsFalse(IsShown(BuildMenu.Row));
            Assert.IsNotNull(BuildMenu.Layer.Q<Button>("fake-tool-confirm"), "the tool's controls are in the layer");

            Click(BuildMenu.Layer.Q<Button>("fake-tool-confirm"), touch);
            yield return Frames(2);
            Assert.IsNull(BuildMenu.Active);
            Assert.IsTrue(IsShown(BuildMenu.BuildButton), "Build is back");
            Assert.IsFalse(BuildMenu.IsOpen, "with the row closed");
            Assert.IsFalse(IsShown(BuildMenu.Row));
            Assert.IsFalse(BuildMenu.BuildButton.ClassListContains(BuildMenuController.SelectedClass));
            Assert.AreEqual(0, BuildMenu.Layer.childCount);
        }

        [UnityTest]
        public IEnumerator Escape_ClosesTheRow_AndFocusesBuild()
        {
            yield return NewGameWithOpenRow();
            BuildMenu.TileOf(BuildCategory.Lifts).Focus();
            yield return null;
            Send(NavigationCancelEvent.GetPooled(), Focused);
            yield return Settle();
            Assert.IsFalse(BuildMenu.IsOpen);
            Assert.AreSame(BuildMenu.BuildButton, Focused);
        }

        [UnityTest]
        public IEnumerator TabAndArrows_ReachEveryEnabledOption_AndSubmitStartsIt()
        {
            yield return NewGame();
            var tools = new[] { new FakePlayTool(), new FakePlayTool(), new FakePlayTool(), new FakePlayTool(), new FakePlayTool() };
            BuildMenu.Registry.Register(BuildCategory.Slopes, tools[0]);
            BuildMenu.Registry.Register(BuildCategory.Lifts, tools[1]);
            BuildMenu.Registry.Register(BuildCategory.Accommodation, tools[2]);
            BuildMenu.Registry.Register(BuildCategory.Services, tools[3]);
            BuildMenu.Registry.Register(BuildCategory.FoodAndDrink, tools[4]);
            UseClearedScreenSize(1920, 1080);
            yield return Frames(2);

            BuildMenu.BuildButton.Focus();
            Send(NavigationSubmitEvent.GetPooled(), Focused);
            yield return Settle();
            Assert.IsTrue(BuildMenu.IsOpen, "Submit on Build opens the row");

            // Arrows: Up from Build into the row, then Right through every option, Down back to Build.
            Send(NavigationMoveEvent.GetPooled(NavigationMoveEvent.Direction.Up), Focused);
            yield return null;
            Assert.AreSame(BuildMenu.TileOf(BuildCategory.Slopes), Focused);
            Send(NavigationMoveEvent.GetPooled(NavigationMoveEvent.Direction.Right), Focused);
            yield return null;
            Assert.AreSame(BuildMenu.TileOf(BuildCategory.Lifts), Focused);
            Send(NavigationMoveEvent.GetPooled(NavigationMoveEvent.Direction.Right), Focused);
            yield return null;
            Assert.AreSame(BuildMenu.TileOf(BuildCategory.Accommodation), Focused);
            Send(NavigationMoveEvent.GetPooled(NavigationMoveEvent.Direction.Right), Focused);
            yield return null;
            Assert.AreSame(BuildMenu.TileOf(BuildCategory.Services), Focused);
            Send(NavigationMoveEvent.GetPooled(NavigationMoveEvent.Direction.Left), Focused);
            yield return null;
            Assert.AreSame(BuildMenu.TileOf(BuildCategory.Accommodation), Focused);
            Send(NavigationMoveEvent.GetPooled(NavigationMoveEvent.Direction.Left), Focused);
            yield return null;
            Assert.AreSame(BuildMenu.TileOf(BuildCategory.Lifts), Focused);
            Send(NavigationMoveEvent.GetPooled(NavigationMoveEvent.Direction.Down), Focused);
            yield return null;
            Assert.AreSame(BuildMenu.BuildButton, Focused);

            // Tab order: Slopes, Lifts, Accommodation, Services, Food & drink, Build.
            BuildMenu.TileOf(BuildCategory.Slopes).Focus();
            yield return null;
            var tabOrder = new VisualElement[]
            {
                BuildMenu.TileOf(BuildCategory.Lifts), BuildMenu.TileOf(BuildCategory.Accommodation),
                BuildMenu.TileOf(BuildCategory.Services), BuildMenu.TileOf(BuildCategory.FoodAndDrink), BuildMenu.BuildButton,
            };
            foreach (var expected in tabOrder)
            {
                Send(NavigationMoveEvent.GetPooled(NavigationMoveEvent.Direction.Next), Focused);
                yield return null;
                Assert.AreSame(expected, Focused, "Tab reaches " + expected.name);
            }

            // Submit on an option starts its tool.
            BuildMenu.TileOf(BuildCategory.Accommodation).Focus();
            yield return null;
            Send(NavigationSubmitEvent.GetPooled(), Focused);
            yield return Frames(2);
            Assert.AreEqual(1, tools[2].Begins);
            tools[2].End();
        }
    }
}
