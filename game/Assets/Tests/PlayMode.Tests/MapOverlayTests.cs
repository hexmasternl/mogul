using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Mogul.Presentation.Overlays;
using Mogul.Presentation.Session;
using Mogul.Simulation.Session;
using Mogul.Simulation.Viewing;
using Mogul.Simulation.Visitors;
using Mogul.UI.Details;
using Mogul.UI.Game;
using Mogul.UI.Hud;
using Mogul.UI.Settings;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using UnityEngine.UIElements;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Mogul.Tests
{
    /// <summary>
    /// The map overlays in the Game scene (game-ui-map-overlays 1.2, 1.3, 2.1–2.3, 5.2, 6.1, 7.1; map-overlays spec): the
    /// terrain tint, the world labels, the Overlays button with its column and legend, and the five overlays.
    /// </summary>
    public sealed class MapOverlayTests : HudFixture
    {
        [TearDown]
        public void Cleanup() => Time.captureDeltaTime = 0f;

        private static GameSession Session => SimulationRunner.Current.Session;

        private static MapOverlayService Overlays => GameUi.Overlays;

        private static MapOverlayControl Control => GameUi.OverlayControl;

        private static OverlayLabelLayer Labels => GameUi.OverlayLabels;

        private static MapOverlayPresenter Presenter => MapOverlayPresenter.Current;

        private static bool IsShown(VisualElement e)
        {
            for (var v = e; v != null; v = v.parent)
            {
                if (v.resolvedStyle.display == DisplayStyle.None)
                {
                    return false;
                }
            }

            return true;
        }

        private static void AssertHitTarget(VisualElement e, string what)
        {
            Assert.GreaterOrEqual(e.layout.width + 0.5f, 44f, what + " width");
            Assert.GreaterOrEqual(e.layout.height + 0.5f, 44f, what + " height");
        }

        private static void HoldTheClock()
        {
            SimulationRunner.Current.GameSpeed = 0f;
        }

        // --- 1.2 Terrain tint --------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator AKnownClassPattern_TintsTheExpectedGround_AndTurningOffClearsTheFlag()
        {
            yield return NewGame();
            var renderer = Presenter.Renderer;
            Assert.IsFalse(renderer.IsOn, "no tint in a new game");
            Assert.AreEqual(0f, Shader.GetGlobalFloat(TerrainOverlayRenderer.OnId));

            var grid = new OverlayClassGrid(new float2(1000f, 1000f), 8f, 4, 4);
            grid.Set(1, 2, 3); // red
            grid.Set(2, 2, 5); // too steep (hatched)
            renderer.Show(grid, OverlayLegends.Steepness, false);
            Assert.IsTrue(renderer.IsOn);
            Assert.AreEqual(1f, Shader.GetGlobalFloat(TerrainOverlayRenderer.OnId), "the terrain pass is on");
            Assert.AreSame(renderer.Texture, Shader.GetGlobalTexture(TerrainOverlayRenderer.ClassesId));
            var pixels = renderer.Texture.GetPixelData<byte>(0);
            Assert.AreEqual(3, pixels[2 * 4 + 1], "the class reached the texture");
            Assert.AreEqual(5, pixels[2 * 4 + 2]);
            Assert.AreEqual(0, pixels[0]);

            var ground = new Color(0.9f, 0.9f, 0.9f, 1f);
            var red = OverlayLegends.Steepness[2].Day;
            var expected = Color.Lerp(ground, new Color(red.x, red.y, red.z), red.w);
            var tinted = renderer.TintAt(grid.CentreOf(1, 2), ground);
            Assert.AreEqual(expected.r, tinted.r, 1e-3f, "the red cell is tinted red");
            Assert.AreEqual(expected.b, tinted.b, 1e-3f);
            Assert.AreEqual(ground, renderer.TintAt(grid.CentreOf(0, 0), ground), "class 0 is not tinted");
            Assert.AreEqual(ground, renderer.TintAt(new float2(10f, 10f), ground), "outside the grid is not tinted");
            Assert.IsTrue(renderer.IsHatched(5), "too steep is hatched");

            var uploads = renderer.Uploads;
            renderer.Upload();
            Assert.AreEqual(uploads, renderer.Uploads, "nothing changed, nothing uploaded");
            grid.Set(3, 3, 1);
            renderer.Upload();
            Assert.AreEqual(uploads + 1, renderer.Uploads, "a dirty cell is uploaded");
            Assert.AreEqual(1, renderer.Texture.GetPixelData<byte>(0)[3 * 4 + 3]);

            renderer.Hide();
            Assert.IsFalse(renderer.IsOn);
            Assert.AreEqual(0f, Shader.GetGlobalFloat(TerrainOverlayRenderer.OnId), "the terrain pass is off again");
            Assert.AreEqual(ground, renderer.TintAt(grid.CentreOf(1, 2), ground));
        }

        // --- 1.3 Labels, 6.1 Queue times ----------------------------------------------------------------------------

        private static int LiftAt(float2 offset)
        {
            var focus = Mogul.Presentation.Viewing.CameraRig.Current.View.Focus + offset;
            var line = new Mogul.Simulation.Lifts.Chair.ChairLiftLine(Mogul.Simulation.Lifts.Chair.ChairLiftCatalogue.DoubleId, focus - new float2(0f, 150f),
                focus + new float2(0f, 150f), new[] { new Mogul.Simulation.Lifts.Chair.ChairTower(100f, 10), new Mogul.Simulation.Lifts.Chair.ChairTower(200f, 10) });
            var lift = Session.Lifts.AddChairLift(Mogul.Simulation.Lifts.Chair.ChairCablePath.Build(line, Session.Field));
            Object.FindAnyObjectByType<Mogul.Presentation.Selection.LiftSelectionPresenter>().Refresh();
            return lift.Id;
        }

        private static float Capacity(int lift) => Session.Lifts.FindChairLift(lift).Capacity;

        private static int PeopleFor(int lift, int minutes) => (int)System.Math.Floor(Capacity(lift) * minutes / 60f);

        private static void Queue(int lift, int people) => Session.Visitors.Queues[lift] = Enumerable.Range(900_000, people).ToList();

        private static void RunAtTen()
        {
            Session.Calendar.Set(VisitorSystem.At(VisitorSystem.DayOf(Session.Calendar.GameSeconds), 10.0));
            Session.Maintenance.BreakdownScale = 0;
            Session.Speed.Select(GameSpeed.Play);
            Time.captureDeltaTime = 1f / 60f;
        }

        private static bool LabelReads(int lift, string text)
        {
            Labels.Refresh();
            return Labels.Shown.TryGetValue(lift, out var label) && label.Text.text == text;
        }

        [UnityTest]
        public IEnumerator QueueTimes_ShortAndLongWaits_OpenTheLift_BrokenDown_AndBadgesMakeWay()
        {
            yield return NewGame();
            var a = LiftAt(new float2(-60f, 0f));
            var b = LiftAt(new float2(60f, 0f));
            RunAtTen();
            Queue(a, PeopleFor(a, 3));
            Queue(b, PeopleFor(b, 24));
            // The badges refresh every 0.25 s of real time; batch frames are far shorter, so refresh them here.
            yield return WaitFor(() =>
            {
                GameUi.WaitBadges.Refresh();
                return GameUi.WaitBadges.Shown.ContainsKey(b);
            }, "lift B shows its wait badge", 600);

            Click(Control.Button);
            yield return null;
            Assert.IsTrue(Control.Shows(MapOverlayIds.QueueTimes), "with the statistics, Queue times is offered");
            Click(Control.ButtonOf(MapOverlayIds.QueueTimes));
            yield return null;
            Assert.AreEqual(MapOverlayIds.QueueTimes, Overlays.ActiveId);
            Assert.IsTrue(GameUi.WaitBadges.Suppressed, "the badges are hidden: one wait label per lift");
            Assert.AreEqual(DisplayStyle.None, GameUi.WaitBadges.Layer.resolvedStyle.display);

            yield return WaitFor(() => LabelReads(a, "3 min") && LabelReads(b, "24 min"), "both labels", 600);
            yield return Frames(3);
            var labelA = Labels.Shown[a];
            var labelB = Labels.Shown[b];
            Assert.IsTrue(labelA.Icon.ClassListContains(OverlayLegends.QueueTimes[0].IconClass), "the under-5 icon");
            Assert.IsTrue(labelB.Icon.ClassListContains(OverlayLegends.IconUrgent), "the 20-or-more icon");
            Assert.IsTrue(labelB.Button.ClassListContains(OverlayStyle.RingClass("invalid")), "the 20-or-more colour");
            Assert.IsTrue(IsShown(labelB.Button), "in front of the camera");
            AssertHitTarget(labelB.Button, "queue label");

            // Paused: the labels stay with their last waits.
            Session.Speed.Select(GameSpeed.Paused);
            yield return Frames(5);
            Assert.IsTrue(LabelReads(b, "24 min"), "paused labels keep the waits");
            Session.Speed.Select(GameSpeed.Play);

            Click(labelB.Button);
            yield return null;
            Assert.IsTrue(GameUi.Details.IsOpen, "tapping the label opens the lift's panel");
            Assert.AreEqual(b, ((LiftDetailsContent)GameUi.Details.Content).LiftId);
            Assert.AreEqual(MapOverlayIds.QueueTimes, Overlays.ActiveId, "the overlay stays on");

            Session.Maintenance.BreakDown(a);
            yield return WaitFor(() => LabelReads(a, "Stopped"), "a broken-down lift reads Stopped", 600);
            Assert.IsTrue(Labels.Shown[a].Icon.ClassListContains(OverlayLegends.IconDismiss), "the stopped icon");

            Overlays.SetActive(null);
            yield return null;
            Assert.IsFalse(GameUi.WaitBadges.Suppressed, "the badges come back");
            Assert.AreEqual(0, Labels.Shown.Count, "the labels are gone");
        }

        [UnityTest]
        public IEnumerator Labels_HideBehindTheCamera_AreHitTargets_AndAllocateNothingAfterWarmUp()
        {
            yield return NewGame();
            var lift = LiftAt(float2.zero);
            RunAtTen(); // the lift joins the network on the next simulation step
            yield return WaitFor(() => Session.Visitors.Network != null && Session.Visitors.Network.Lifts.ContainsKey(lift), "the lift in the network", 600);
            Assert.IsTrue(Overlays.SetActive(MapOverlayIds.QueueTimes));
            Labels.Refresh();
            yield return Frames(3);
            Assert.IsTrue(Labels.Shown.TryGetValue(lift, out var label), "a label for the lift");
            AssertHitTarget(label.Button, "label");
            Assert.AreEqual(PickingMode.Position, label.Button.pickingMode, "a button: taps never reach the world");

            var camera = Camera.main;
            var world = label.World;
            label.World = camera.transform.position - camera.transform.forward * 200f;
            Labels.Place(camera);
            Assert.AreEqual(DisplayStyle.None, label.Button.style.display.value, "behind the camera: hidden");
            label.World = world;
            Labels.Place(camera);
            Assert.AreEqual(DisplayStyle.Flex, label.Button.style.display.value, "in front again: shown");

            var layer = Labels; // looked up once: finding the scene controller allocates
            layer.Refresh();
            layer.Place(camera);
            Assert.That(() =>
            {
                layer.Refresh();
                layer.Place(camera);
            }, Is.Not.AllocatingGCMemory());
        }

        [UnityTest]
        public IEnumerator WithoutStatistics_QueueTimesIsUnavailable_AndItsButtonIsNotShown()
        {
            yield return NewGame();
            var none = new QueueTimesOverlay(() => null, () => null);
            Assert.IsFalse(none.IsAvailable, "no game, no statistics");
            var fake = new UnavailableOverlay();
            Overlays.Register(fake);
            Click(Control.Button);
            yield return null;
            Assert.IsFalse(Control.Shows(fake.Id), "an unavailable overlay has no button");
            Assert.IsFalse(Overlays.SetActive(fake.Id));
            Overlays.Unregister(fake.Id);
        }

        private sealed class UnavailableOverlay : IMapOverlay
        {
            public string Id => "unavailable";
            public string Title => "Unavailable";
            public string IconClass => "hud-icon--info";
            public bool IsAvailable => false;
            public IReadOnlyList<OverlayBand> Legend => OverlayLegends.QueueTimes;
            public void Activate() { }
            public void Deactivate() { }
            public void Refresh(float realDeltaTime) { }
        }

        // --- 2.1 Overlays button, one at a time ---------------------------------------------------------------------

        [UnityTest]
        public IEnumerator TheOverlaysButton_UnfoldsTheColumn_AndFoldingKeepsTheOverlayOn()
        {
            yield return NewGame();
            Assert.IsFalse(Control.IsOpen);
            AssertHitTarget(Control.Button, "Overlays button");
            Click(Control.Button);
            yield return Frames(2);
            Assert.IsTrue(Control.IsOpen);
            foreach (var id in MapOverlayIds.BuiltIn)
            {
                var button = Control.ButtonOf(id);
                Assert.IsNotNull(button, id);
                Assert.IsTrue(IsShown(button), id + " is shown");
                AssertHitTarget(button, id);
                Assert.IsNotNull(button.Q(className: "hud-icon"), id + " has an icon");
                Assert.IsFalse(string.IsNullOrEmpty(button.Q<Label>().text), id + " has a name");
                Assert.Less(button.worldBound.yMax, Control.Button.worldBound.yMin + 1f, id + " is above the Overlays button");
            }

            CollectionAssert.AreEqual(new[] { "Steepness", "Snow depth", "Guest density", "Queue times", "Locked areas" },
                MapOverlayIds.BuiltIn.Select(id => Control.ButtonOf(id).Q<Label>().text));

            Click(Control.ButtonOf(MapOverlayIds.Steepness), touch: true);
            yield return null;
            Assert.AreEqual(MapOverlayIds.Steepness, Overlays.ActiveId);
            Click(Control.Button, touch: true);
            yield return null;
            Assert.IsFalse(Control.IsOpen, "folded");
            Assert.AreEqual(MapOverlayIds.Steepness, Overlays.ActiveId, "the overlay stays on");
            Assert.IsTrue(Control.ButtonIcon.ClassListContains("hud-icon--slopes"), "the Overlays button shows the steepness icon");
            Assert.IsTrue(Control.Button.ClassListContains("overlays-button--selected"), "with a selected ring");
        }

        [UnityTest]
        public IEnumerator SwitchingOverlays_LeavesOnlyOneOn_AndTappingTheActiveOneTurnsItOff()
        {
            yield return NewGame();
            Click(Control.Button);
            yield return null;
            Click(Control.ButtonOf(MapOverlayIds.SnowDepth));
            yield return null;
            Assert.IsTrue(Presenter.SnowDepth.IsActive);
            Click(Control.ButtonOf(MapOverlayIds.GuestDensity));
            yield return null;
            Assert.IsFalse(Presenter.SnowDepth.IsActive, "snow depth is gone");
            Assert.IsTrue(Presenter.GuestDensity.IsActive, "only guest density is shown");
            Assert.AreSame(Presenter.GuestDensity.Grid, Presenter.Renderer.Grid);
            Assert.AreEqual(1, MapOverlayIds.BuiltIn.Count(id => Control.ButtonOf(id).ClassListContains("overlay-button--active")));
            Assert.IsTrue(Control.ButtonOf(MapOverlayIds.GuestDensity).ClassListContains("overlay-button--active"), "marked by fill and ring");

            Click(Control.ButtonOf(MapOverlayIds.GuestDensity));
            yield return null;
            Assert.IsNull(Overlays.Active, "no overlay is shown");
            Assert.IsFalse(Presenter.Renderer.IsOn);
            Assert.AreEqual(0, MapOverlayIds.BuiltIn.Count(id => Control.ButtonOf(id).ClassListContains("overlay-button--active")));
        }

        // --- 2.2 Legend --------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator TheLegend_ListsTheBands_Collapses_AndClosesTheOverlay()
        {
            yield return NewGame();
            Assert.IsFalse(IsShown(Control.Legend), "no legend without an overlay");
            Overlays.SetActive(MapOverlayIds.Steepness);
            yield return Frames(2);
            Assert.IsTrue(IsShown(Control.Legend));
            Assert.AreEqual("Steepness", Control.LegendTitle.text);
            CollectionAssert.AreEqual(new[] { "Green up to 12°", "Blue 12–20°", "Red 20–28°", "Black 28–38°", "Too steep over 38°" },
                Control.LegendRows.Select(r => r.Q<Label>("overlay-legend-label").text));
            foreach (var row in Control.LegendRows)
            {
                Assert.IsNotNull(row.Q("overlay-swatch"), "a swatch");
                Assert.IsNotNull(row.Q("overlay-band-icon"), "an icon");
            }

            AssertHitTarget(Control.CollapseButton, "collapse");
            AssertHitTarget(Control.CloseButton, "close");
            Click(Control.CollapseButton, touch: true);
            yield return Frames(2);
            Assert.IsTrue(Control.IsLegendCollapsed);
            Assert.IsFalse(IsShown(Control.LegendBody), "only the title bar stays");
            Assert.IsTrue(IsShown(Control.LegendTitle));
            Assert.AreEqual(MapOverlayIds.Steepness, Overlays.ActiveId, "the overlay stays on");
            Click(Control.CollapseButton);
            yield return Frames(2);
            Assert.IsTrue(IsShown(Control.LegendBody), "expanded again");

            Overlays.SetActive(MapOverlayIds.QueueTimes);
            yield return Frames(2);
            Assert.AreEqual("Queue times", Control.LegendTitle.text, "the legend follows the overlay");
            Click(Control.CloseButton);
            yield return Frames(2);
            Assert.IsNull(Overlays.Active, "no overlay is shown");
            Assert.IsFalse(IsShown(Control.Legend), "and the legend is gone");
        }

        // --- 2.3 Layout and theme ----------------------------------------------------------------------------------

        private static Rect SafeContent => HudRoot.Q("content").worldBound;

        private static void AssertInside(Rect outer, Rect inner, string what)
        {
            Assert.GreaterOrEqual(inner.xMin, outer.xMin - 0.5f, what + " left");
            Assert.GreaterOrEqual(inner.yMin, outer.yMin - 0.5f, what + " top");
            Assert.LessOrEqual(inner.xMax, outer.xMax + 0.5f, what + " right");
            Assert.LessOrEqual(inner.yMax, outer.yMax + 0.5f, what + " bottom");
        }

        [UnityTest]
        public IEnumerator TheColumnAndLegend_FitEveryWindowShape_WithTheBuildRowOpen_AtTheLargestScale()
        {
            yield return NewGame();
            var largest = GameSettings.AllowedUiScales[GameSettings.AllowedUiScales.Count - 1];
            App.Settings.Set(App.Settings.Current.WithUiScale(largest));
            Overlays.SetActive(MapOverlayIds.Steepness);
            Control.Open();
            GameUi.BuildMenu.Open();
            foreach (var size in new[] { new Vector2Int(1280, 720), new Vector2Int(1440, 1080), new Vector2Int(2560, 1080), new Vector2Int(1920, 1080) })
            {
                var texture = UseClearedScreenSize(size.x, size.y);
                yield return new WaitForSecondsRealtime(0.3f);
                yield return Frames(3);
                var where = $"{size.x}×{size.y} at {largest}%";
                var ours = new Dictionary<string, Rect>
                {
                    ["Overlays button"] = Control.Button.worldBound,
                    ["overlay column"] = Control.Column.worldBound,
                    ["legend"] = Control.Legend.worldBound,
                };
                var theirs = new Dictionary<string, Rect>
                {
                    ["Build button"] = GameUi.BuildMenu.BuildButton.worldBound,
                    ["camera controls"] = HudRoot.Q("camera-controls-strip").worldBound,
                    ["money pill"] = Hud.MoneyPill.worldBound,
                    ["speed controls"] = GameUi.SpeedControls.Root.worldBound,
                    ["Main menu"] = Hud.MainMenuButton.worldBound,
                };
                foreach (Mogul.UI.Build.BuildCategory c in Mogul.UI.Build.BuildMenuController.Order)
                {
                    theirs[c + " tile"] = GameUi.BuildMenu.TileOf(c).worldBound;
                }

                foreach (var (name, rect) in ours)
                {
                    Assert.Greater(rect.width, 0f, $"{where}: {name} is laid out");
                    AssertInside(SafeContent, rect, $"{where}: {name}");
                    foreach (var (other, otherRect) in theirs)
                    {
                        AssertNoOverlap(rect, otherRect, $"{where}: {name} and {other}");
                    }
                }

                AssertNoOverlap(Control.Column.worldBound, Control.Legend.worldBound, $"{where}: column and legend");
                if (size.x == 1440)
                {
                    Capture(texture, "map-overlays-1440x1080-" + largest);
                }

                App.Ui.Panel.targetTexture = null;
                Object.Destroy(texture);
            }
        }

        [UnityTest]
        public IEnumerator TheTintAndLegend_SwitchToNightInTheSameFrame()
        {
            yield return NewGame();
            Overlays.SetActive(MapOverlayIds.Steepness);
            yield return null;
            var green = OverlayLegends.Steepness[0];
            Assert.AreEqual(green.Day.x, Presenter.Renderer.PaletteOf(1).x, 1e-4f, "Day piste green");
            App.Settings.Set(App.Settings.Current.WithTheme(Theme.Night));
            Assert.IsTrue(Overlays.Night, "the service follows the theme at once");
            Assert.AreEqual(green.Night.x, Presenter.Renderer.PaletteOf(1).x, 1e-4f, "Night piste green on the terrain in the same frame");
            Assert.IsTrue(HudRoot.ClassListContains("theme-night") || HudRoot.panel.visualTree.Q(className: "theme-night") != null,
                "the legend's swatches use token classes, which the theme class restyles in the same frame");
            var swatch = Control.LegendRows.First().Q("overlay-swatch-fill");
            Assert.IsTrue(swatch.ClassListContains(OverlayStyle.SwatchClass("piste-green")));
            App.Settings.Set(App.Settings.Current.WithTheme(Theme.Day));
            Assert.IsFalse(Overlays.Night);
        }

        // --- 3.1 Steepness in the game, 4.1 Snow depth, 5.2 Guest density -------------------------------------------

        [UnityTest]
        public IEnumerator Steepness_TintsOnlyThePlayArea_WithTheSlopeCreatorsClasses()
        {
            yield return NewGame();
            Overlays.SetActive(MapOverlayIds.Steepness);
            Presenter.Steepness.CompleteNow();
            var grid = Presenter.Steepness.Grid;
            var focus = Mogul.Presentation.Viewing.CameraRig.Current.View.Focus;
            Assert.IsTrue(Session.PlayArea.Contains(focus));
            Assert.IsTrue(grid.CellAt(focus, out var x, out var z));
            var expected = Mogul.Simulation.Slopes.SteepnessClasses.Classify(Presenter.Steepness.Classes.SteepnessOfCell(x, z));
            Assert.AreEqual(expected, grid[x, z], "the slope creator's class at the camera focus");
            var outside = new float2(50f, 50f);
            Assert.IsFalse(Session.PlayArea.Contains(outside));
            Assert.AreEqual(0, grid.ClassAt(outside), "no tint outside the play area");
        }

        [UnityTest]
        public IEnumerator SnowDepth_ShadesByHeight_AndFollowsFreshSnowWithinASecond()
        {
            yield return NewGame();
            HoldTheClock();
            var village = Mogul.Presentation.Viewing.CameraRig.Current.View.Focus;
            Session.SnowDepths.Restore(114f, 58f);
            Overlays.SetActive(MapOverlayIds.SnowDepth);
            var overlay = Presenter.SnowDepth;
            var expectedBefore = (byte)(Mogul.Simulation.Snow.SnowDepthAtHeight.BandOf(SnowDepthOverlay.DepthAt(Session, village)) + 1);
            Assert.AreEqual(expectedBefore, overlay.Grid.ClassAt(village));
            var updates = overlay.Updates;
            Session.SnowDepths.Restore(114f, 62f);
            yield return new WaitForSecondsRealtime(1.1f); // at most once a second; batch frames are far shorter than a real one
            yield return null;
            Assert.Greater(overlay.Updates, updates, "the shading followed within one second");
            Assert.AreEqual(62f, overlay.ShownValleyCm);
            var expectedAfter = (byte)(Mogul.Simulation.Snow.SnowDepthAtHeight.BandOf(SnowDepthOverlay.DepthAt(Session, village)) + 1);
            Assert.AreEqual(expectedAfter, overlay.Grid.ClassAt(village));
        }

        private static void AddOnTheGround(int count, VisitorState state, float2 at, float spread)
        {
            var registry = Session.Visitors.Registry;
            var group = registry.AddGroup(new VisitorGroup());
            for (var i = 0; i < count; i++)
            {
                var v = registry.AddMember(group, new Visitor());
                v.State = state;
                v.Position = at + new float2(i % 6, i / 6) * spread;
            }
        }

        [UnityTest]
        public IEnumerator GuestDensity_ACrowdAtALiftIsMostCrowded_AndRidersAreNotCounted()
        {
            yield return NewGame();
            HoldTheClock();
            var focus = Mogul.Presentation.Viewing.CameraRig.Current.View.Focus;
            var station = focus + new float2(12f, 12f);
            var line = focus + new float2(400f, 12f);
            AddOnTheGround(40, VisitorState.Queueing, station, 0.5f);
            AddOnTheGround(30, VisitorState.Riding, line, 4f);
            Overlays.SetActive(MapOverlayIds.GuestDensity);
            yield return new WaitForSecondsRealtime(0.3f);
            yield return null;
            var overlay = Presenter.GuestDensity;
            Assert.GreaterOrEqual(overlay.Recounts, 2, "recounted every 0.25 s of real time");
            var grid = overlay.Grid;
            var crowded = (byte)(OverlayLegends.GuestDensity.Count); // the last band, class = band + 1
            Assert.AreEqual(crowded, grid.ClassAt(station), "the base station cell is in the most crowded band");
            Assert.IsTrue(grid.CellAt(station, out var x, out var z));
            Assert.AreEqual(crowded, grid[x + 1, z], "and the cells around it");
            Assert.AreEqual(crowded, grid[x, z - 1]);
            Assert.AreEqual(0, grid.ClassAt(line), "riders are not counted: the ground under the lift line is untinted");
            Assert.AreEqual(0, grid.ClassAt(focus + new float2(-400f, -400f)), "empty slopes are untinted");
            Assert.AreSame(grid, Presenter.Renderer.Grid);
        }

        // --- 7.1 Locked areas -------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator LockedAreas_NewGame_GreysOtherAreas_ForSaleOpensTheExpansionPanel_AndARevealFollows()
        {
            yield return NewGame();
            HoldTheClock();
            var area = Session.PlayArea;
            var start = area.Definition.Get(area.Definition.StartAreaId);
            Overlays.SetActive(MapOverlayIds.LockedAreas);
            var overlay = Presenter.LockedAreas;
            Assert.AreEqual(LockedAreasOverlay.Revealed, overlay.Grid.ClassAt(AreaRaster.Centre(start)), "the start area is not greyed");
            var offered = Session.Unlocks.OfferedAreaId;
            foreach (var a in area.Definition.Areas.Where(a => !area.IsRevealed(a.Id)))
            {
                var expected = a.Id == offered ? LockedAreasOverlay.ForSale : LockedAreasOverlay.Locked;
                Assert.AreEqual(expected, overlay.Grid.ClassAt(AreaRaster.Centre(a)), a.Name + " is greyed and hatched");
            }

            Assert.IsTrue(Presenter.Renderer.IsHatched(LockedAreasOverlay.Locked));
            Labels.Refresh();
            var lockedCount = area.Definition.Areas.Count(a => !area.IsRevealed(a.Id));
            Assert.AreEqual(lockedCount, Labels.Shown.Count, "every locked area shows its name");
            Assert.IsTrue(Labels.Shown.Values.Any(l => l.Text.text == area.Definition.Get(offered).Name + " · For sale"), "the offered area is for sale");

            Assert.IsTrue(Labels.Shown.ContainsKey(GameUi.LockedAreaLabels.OfferedKey), "the For sale label");
            GameUi.LockedAreaLabels.Clicked(GameUi.LockedAreaLabels.OfferedKey); // the label button's click (the area may be off-screen)
            yield return null;
            Assert.IsTrue(GameUi.Expansion.IsOpen, "tapping For sale opens the expansion panel");
            GameUi.Expansion.Close();

            var updates = overlay.Updates;
            area.Reveal(offered);
            yield return WaitFor(() => overlay.Updates > updates, "the overlay follows the reveal", 120);
            Assert.AreEqual(LockedAreasOverlay.Revealed, overlay.Grid.ClassAt(AreaRaster.Centre(area.Definition.Get(offered))), "no longer greyed");
            Labels.Refresh();
            Assert.AreEqual(lockedCount - 1, Labels.Shown.Count);
        }

// --- 8.1 Integration: touch only, a busy resort, and what the overlays cost -------------------------------------

        [UnityTest]
        public IEnumerator TouchOnly_StepThroughEveryOverlay_InABusyResort_AndRecordTheCost()
        {
            yield return NewGame();
            var focus = Mogul.Presentation.Viewing.CameraRig.Current.View.Focus;
            var lifts = new List<int>();
            for (var i = 0; i < 10; i++)
            {
                lifts.Add(LiftAt(new float2(-450f + i * 100f, (i % 2) * 40f)));
            }

            for (var i = 0; i < 10; i++)
            {
                AddOnTheGround(50, i % 3 == 0 ? VisitorState.Queueing : i % 3 == 1 ? VisitorState.Skiing : VisitorState.Walking,
                    focus + new float2(-400f + i * 90f, -200f + (i % 4) * 100f), 6f);
            }

            RunAtTen();
            yield return WaitFor(() => Session.Visitors.Network != null && Session.Visitors.Network.Lifts.Count >= 10, "ten lifts in the network", 600);
            Session.Speed.Select(GameSpeed.Paused);
            Presenter.Steepness.Bind();

            Click(Control.Button, touch: true);
            yield return null;
            var report = new System.Text.StringBuilder("Map overlay cost (editor, batch mode; service tick + labels per frame):\n");
            foreach (var id in MapOverlayIds.BuiltIn)
            {
                Click(Control.ButtonOf(id), touch: true);
                yield return null;
                Assert.AreEqual(id, Overlays.ActiveId, id + " by touch");
                if (id == MapOverlayIds.Steepness)
                {
                    Presenter.Steepness.CompleteNow(); // the one-off classification runs within its own budget; measure the steady state
                }

                yield return Frames(30);
                var watch = new System.Diagnostics.Stopwatch();
                var camera = Camera.main;
                var layer = Labels;
                var service = Overlays;
                const int frames = 120;
                for (var f = 0; f < frames; f++)
                {
                    watch.Start();
                    service.Tick(1f / 60f);
                    layer.Tick(1f / 60f, camera);
                    watch.Stop();
                    yield return null;
                }

                var ms = watch.Elapsed.TotalMilliseconds / frames;
                report.AppendLine($"  {id}: {ms:0.000} ms/frame, labels {layer.Shown.Count}");
                Assert.Less(ms, 4.0, id + " stays well inside the frame in the editor");
            }

            Debug.Log(report.ToString());

            Click(Control.ButtonOf(MapOverlayIds.SnowDepth), touch: true);
            yield return null;
            Click(Control.CollapseButton, touch: true);
            yield return null;
            Assert.IsTrue(Control.IsLegendCollapsed, "collapse by touch");
            Click(Control.CloseButton, touch: true);
            yield return null;
            Assert.IsNull(Overlays.Active, "close by touch");

            Click(Control.ButtonOf(MapOverlayIds.GuestDensity), touch: true);
            yield return null;
            Assert.IsTrue(WorldSelectionHub.Select(new SelectionTarget(SelectionKind.Lift, lifts[3])));
            yield return null;
            Assert.IsTrue(GameUi.Details.IsOpen, "a lift opens with guest density on");
            Assert.AreEqual(MapOverlayIds.GuestDensity, Overlays.ActiveId);
        }

        // --- Selection and saving -------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator WithAnOverlayOn_SelectingAnObjectStillOpensItsPanel_AndLeavingTheGameDropsIt()
        {
            yield return NewGame();
            var lift = LiftAt(float2.zero);
            Overlays.SetActive(MapOverlayIds.GuestDensity);
            Assert.IsTrue(WorldSelectionHub.Select(new SelectionTarget(SelectionKind.Lift, lift)));
            yield return null;
            Assert.IsTrue(GameUi.Details.IsOpen, "the details panel opens");
            Assert.AreEqual(MapOverlayIds.GuestDensity, Overlays.ActiveId, "and the overlay stays on");

            var service = Overlays;
            yield return LeaveTheGame();
            Assert.IsNull(service.Active, "leaving the game turns the overlay off: it is never saved");
            Assert.IsFalse(MapOverlayService.HasCurrent && MapOverlayService.Current == service, "the next game gets a fresh service with none on");
        }

        // --- Roads overlay (game-ui-roads-overlay 3.1) -----------------------------------------------------------------

        private static RoadsOverlay Roads => Presenter.Roads;

        /// <summary>A 120 m road leaving the main road at right angles from the middle of its longest stretch.</summary>
        private static float2[] ABranchRoad()
        {
            var main = Session.Roads.MainRoad ?? Session.Roads.Roads[0];
            var best = 0;
            for (var i = 1; i + 1 < main.Points.Count; i++)
            {
                if (math.distance(main.Points[i], main.Points[i + 1]) > math.distance(main.Points[best], main.Points[best + 1]))
                {
                    best = i;
                }
            }

            var a = main.Points[best];
            var b = main.Points[best + 1];
            var start = (a + b) * 0.5f;
            var dir = math.normalize(b - a);
            var side = new float2(-dir.y, dir.x);
            var centre = new float2(Mogul.Simulation.Terrain.MapAltitude.MapSize * 0.5f);
            if (math.dot(centre - start, side) < 0f)
            {
                side = -side; // towards the middle of the map, so the road stays on it
            }

            return new[] { start, start + side * 60f, start + side * 120f };
        }

        private static bool IsTintedAsRoad(IReadOnlyList<float2> line)
        {
            for (var i = 0; i + 1 < line.Count; i++)
            {
                for (var t = 0f; t <= 1f; t += 0.05f)
                {
                    if (Roads.Grid.ClassAt(math.lerp(line[i], line[i + 1], t)) != RoadsOverlay.Road)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        [UnityTest]
        public IEnumerator Roads_RegistersLast_TurnsOnAndOff_AndReplacesSteepness()
        {
            yield return NewGame();
            Assert.IsNotNull(Overlays.Find(MapOverlayIds.Roads), "registered with the id roads");
            Assert.AreSame(Roads, Overlays.Find(MapOverlayIds.Roads));
            Assert.AreEqual(MapOverlayIds.Roads, Overlays.Overlays.Last().Id, "after Amenities");
            Assert.IsTrue(Roads.IsAvailable, "always available");

            Click(Control.Button, touch: true);
            yield return Frames(2);
            var button = Control.ButtonOf(MapOverlayIds.Roads);
            Assert.IsNotNull(button);
            Assert.IsTrue(IsShown(button));
            Assert.AreEqual("Roads", button.Q<Label>().text);
            Assert.IsNotNull(button.Q(className: OverlayLegends.IconRoad), "the road icon");
            var others = Overlays.Overlays.Where(o => o.Id != MapOverlayIds.Roads).Select(o => Control.ButtonOf(o.Id)).Where(b => b != null && IsShown(b));
            foreach (var other in others)
            {
                Assert.AreSame(button.parent, other.parent, "same column");
                Assert.Greater(button.parent.IndexOf(button), button.parent.IndexOf(other), "Roads is the last button");
            }

            Click(button, touch: true);
            yield return null;
            Assert.AreEqual(MapOverlayIds.Roads, Overlays.ActiveId, "on");
            Assert.IsTrue(Roads.IsActive);
            Assert.AreSame(Roads.Grid, Presenter.Renderer.Grid);
            Assert.AreEqual(RoadsOverlay.CellSize, Roads.Grid.CellSize);
            Assert.IsTrue(button.ClassListContains("overlay-button--active"));
            Assert.AreEqual("Roads", Control.LegendTitle.text);
            CollectionAssert.AreEqual(new[] { "Road Drivable, 6 m", "Service road Groomers only" },
                Control.LegendRows.Select(r => r.Q<Label>("overlay-legend-label").text));
            Assert.IsTrue(Presenter.Renderer.IsHatched(RoadsOverlay.ServiceRoad), "the service road is hatched");
            Assert.IsFalse(Presenter.Renderer.IsHatched(RoadsOverlay.Road));

            Click(button, touch: true);
            yield return null;
            Assert.IsNull(Overlays.Active, "tapping it again turns it off");
            Assert.IsFalse(Presenter.Renderer.IsOn);

            Click(Control.ButtonOf(MapOverlayIds.Steepness), touch: true);
            yield return null;
            Click(button, touch: true);
            yield return null;
            Assert.IsFalse(Presenter.Steepness.IsActive, "the steepness tint is gone");
            Assert.AreEqual(MapOverlayIds.Roads, Overlays.ActiveId, "only roads is shown");
            Assert.AreEqual(1, Overlays.Overlays.Count(o => Control.ButtonOf(o.Id) != null && Control.ButtonOf(o.Id).ClassListContains("overlay-button--active")));
        }

        [UnityTest]
        public IEnumerator Roads_OnTheCommittedBaseMap_ClassifiesExactlyTheRasterisedRoadCells()
        {
            yield return NewGame();
            HoldTheClock();
            Assert.IsNotNull(Session.Cover, "the committed base map has its cover");
            var service = Session.Cover.Tracks.Where(t => t.Kind == Mogul.Simulation.Terrain.Generation.TrackKind.Road).ToList();
            Assert.IsNotEmpty(service, "the base map has a service road");
            Assert.IsNotEmpty(Session.Roads.Roads, "the valley road");

            Overlays.SetActive(MapOverlayIds.Roads);
            yield return null;
            var grid = Roads.Grid;
            var roadMask = new byte[grid.CellsX * grid.CellsZ];
            var serviceMask = new byte[roadMask.Length];
            foreach (var road in Session.Roads.Roads)
            {
                RoadRaster.Mark(road.Points, Mogul.Simulation.Infrastructure.RoadNetwork.Width, grid.Origin, grid.CellSize, grid.CellsX, grid.CellsZ, roadMask, 1);
            }

            foreach (var track in service)
            {
                RoadRaster.Mark(track.Points, track.Width, grid.Origin, grid.CellSize, grid.CellsX, grid.CellsZ, serviceMask, 1);
            }

            int roads = 0, services = 0, mismatches = 0;
            for (var i = 0; i < roadMask.Length; i++)
            {
                var expected = roadMask[i] == 1 ? RoadsOverlay.Road : serviceMask[i] == 1 ? RoadsOverlay.ServiceRoad : RoadsOverlay.Dimmed;
                if (grid.Classes[i] != expected)
                {
                    mismatches++;
                }

                roads += expected == RoadsOverlay.Road ? 1 : 0;
                services += expected == RoadsOverlay.ServiceRoad ? 1 : 0;
            }

            Assert.AreEqual(0, mismatches, "every cell is Road, Service road or Dimmed exactly as RoadRaster gives");
            Assert.Greater(roads, 0);
            Assert.Greater(services, 0);
            Assert.IsTrue(IsTintedAsRoad(Session.Roads.Roads[0].Points), "the valley road is tinted without a gap");

            // Walking paths are only dimmed where no road crosses them.
            foreach (var path in Session.Cover.Tracks.Where(t => t.Kind == Mogul.Simulation.Terrain.Generation.TrackKind.Path))
            {
                foreach (var p in path.Points)
                {
                    if (grid.CellAt(p, out var x, out var z) && roadMask[z * grid.CellsX + x] == 0 && serviceMask[z * grid.CellsX + x] == 0)
                    {
                        Assert.AreEqual(RoadsOverlay.Dimmed, grid[x, z], "a walking path is not a road");
                    }
                }
            }

            var ground = new Color(0.9f, 0.9f, 0.95f);
            Assert.AreNotEqual(ground, Presenter.Renderer.TintAt(grid.CentreOf(0, 0), ground), "the map corner, outside the play area, is dimmed");
        }

        [UnityTest]
        public IEnumerator Roads_ARoadBuiltWhileOn_IsTintedWithinASecond_AndOneBuiltWhileOff_OnActivation()
        {
            yield return NewGame();
            HoldTheClock();
            Overlays.SetActive(MapOverlayIds.Roads);
            yield return null;
            var first = ABranchRoad();
            Assert.IsFalse(IsTintedAsRoad(new[] { first[1], first[2] }), "not a road yet");
            var started = Time.realtimeSinceStartup;
            Session.Roads.Add(first);
            yield return WaitFor(() => IsTintedAsRoad(first), "the new road is tinted", 120);
            Assert.Less(Time.realtimeSinceStartup - started, 1f, "within one second");

            Overlays.SetActive(null);
            yield return null;
            var second = first.Select(p => p + math.normalize(first[2] - first[0]).yx * new float2(1f, -1f) * 40f).ToArray();
            second[0] = first[1]; // starts on the first road
            Session.Roads.Add(second);
            yield return null;
            Overlays.SetActive(MapOverlayIds.Roads);
            Assert.IsTrue(IsTintedAsRoad(second), "from the first frame the overlay is shown");
        }

        // --- Roads overlay budget (game-ui-roads-overlay 3.2) ----------------------------------------------------------

        [UnityTest]
        public IEnumerator Roads_PanningFor300Frames_AllocatesNothing_AndStaysWithinOneMillisecond()
        {
            yield return NewGame();
            HoldTheClock();

            // First activation: the 2048 × 2048 grid, the classification and the full upload.
            var watch = System.Diagnostics.Stopwatch.StartNew();
            Overlays.SetActive(MapOverlayIds.Roads);
            watch.Stop();
            var first = watch.Elapsed.TotalMilliseconds;
            yield return null;
            Overlays.SetActive(null);
            yield return null;

            // Turning it on again: nothing changed, so only the full upload of the shown grid.
            watch.Restart();
            Overlays.SetActive(MapOverlayIds.Roads);
            watch.Stop();
            var again = watch.Elapsed.TotalMilliseconds;
            Debug.Log($"Roads overlay activation (editor): first {first:0.0} ms (grid, classes, upload), again {again:0.0} ms (upload), "
                      + $"grid {Roads.Grid.CellsX}×{Roads.Grid.CellsZ}");
            Assert.Less(again, 50.0, "the activation upload is inside the 50 ms limit (design §1; else fall back to 3 m cells)");
            Assert.Less(first, 250.0, "the first activation stays short");

            var rig = Mogul.Presentation.Viewing.CameraRig.Current;
            var service = Overlays;
            service.Tick(1f / 60f);
            Assert.That(() => service.Tick(1f / 60f), Is.Not.AllocatingGCMemory(), "no managed allocation per frame");

            var cost = new System.Diagnostics.Stopwatch();
            const int frames = 300;
            for (var f = 0; f < frames; f++)
            {
                rig.KeyPan(new float2(f < frames / 2 ? 1f : -1f, 0.3f), 1f / 60f);
                cost.Start();
                service.Tick(1f / 60f);
                cost.Stop();
                yield return null;
            }

            var ms = cost.Elapsed.TotalMilliseconds / frames;
            Debug.Log($"Roads overlay steady cost while panning: {ms:0.000} ms/frame");
            Assert.Less(ms, 1.0, "the overlay's per-frame cost is within 1 ms");
            Assert.AreEqual(MapOverlayIds.Roads, service.ActiveId);
        }

        // --- Roads overlay UI checks (game-ui-roads-overlay 4.1–4.3) ---------------------------------------------------

        [UnityTest]
        public IEnumerator Roads_TouchOnly_OpenTurnOnCollapseAndClose_WithHitTargets()
        {
            yield return NewGame();
            Click(Control.Button, touch: true);
            yield return Frames(2);
            Assert.IsTrue(Control.IsOpen, "the column opens by touch");
            var button = Control.ButtonOf(MapOverlayIds.Roads);
            AssertHitTarget(button, "Roads button");
            Click(button, touch: true);
            yield return Frames(2);
            Assert.AreEqual(MapOverlayIds.Roads, Overlays.ActiveId, "on by touch");
            Assert.IsTrue(IsShown(Control.Legend));
            AssertHitTarget(Control.CollapseButton, "legend collapse");
            AssertHitTarget(Control.CloseButton, "legend close");
            foreach (var row in Control.LegendRows)
            {
                Assert.IsNotNull(row.Q("overlay-swatch"), "a swatch");
                Assert.IsNotNull(row.Q("overlay-band-icon"), "an icon");
            }

            Click(Control.CollapseButton, touch: true);
            yield return Frames(2);
            Assert.IsTrue(Control.IsLegendCollapsed, "collapsed by touch");
            Assert.AreEqual(MapOverlayIds.Roads, Overlays.ActiveId, "the overlay stays on");
            Click(Control.CloseButton, touch: true);
            yield return Frames(2);
            Assert.IsNull(Overlays.Active, "closed by touch");
            Assert.IsFalse(IsShown(Control.Legend));
        }

        [UnityTest]
        public IEnumerator Roads_TheColumnWithSevenButtonsAndTheLegend_FitAt1440x1080_AtTheLargestScale()
        {
            yield return NewGame();
            var largest = GameSettings.AllowedUiScales[GameSettings.AllowedUiScales.Count - 1];
            App.Settings.Set(App.Settings.Current.WithUiScale(largest));
            Overlays.SetActive(MapOverlayIds.Roads);
            Control.Open();
            GameUi.BuildMenu.Open();
            var texture = UseClearedScreenSize(1440, 1080);
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Frames(3);
            var shown = Overlays.Overlays.Count(o => o.IsAvailable && Control.ButtonOf(o.Id) != null && IsShown(Control.ButtonOf(o.Id)));
            Assert.GreaterOrEqual(shown, 6, "the column holds every available overlay, Roads included");
            Assert.IsTrue(IsShown(Control.ButtonOf(MapOverlayIds.Roads)));
            var where = $"1440×1080 at {largest}%";
            var ours = new Dictionary<string, Rect>
            {
                ["Overlays button"] = Control.Button.worldBound,
                ["overlay column"] = Control.Column.worldBound,
                ["Roads button"] = Control.ButtonOf(MapOverlayIds.Roads).worldBound,
                ["legend"] = Control.Legend.worldBound,
            };
            var theirs = new Dictionary<string, Rect>
            {
                ["Build button"] = GameUi.BuildMenu.BuildButton.worldBound,
                ["camera controls"] = HudRoot.Q("camera-controls-strip").worldBound,
                ["money pill"] = Hud.MoneyPill.worldBound,
                ["speed controls"] = GameUi.SpeedControls.Root.worldBound,
                ["Main menu"] = Hud.MainMenuButton.worldBound,
            };
            foreach (Mogul.UI.Build.BuildCategory c in Mogul.UI.Build.BuildMenuController.Order)
            {
                theirs[c + " tile"] = GameUi.BuildMenu.TileOf(c).worldBound;
            }

            foreach (var (name, rect) in ours)
            {
                Assert.Greater(rect.width, 0f, $"{where}: {name} is laid out");
                AssertInside(SafeContent, rect, $"{where}: {name}");
                foreach (var (other, otherRect) in theirs)
                {
                    AssertNoOverlap(rect, otherRect, $"{where}: {name} and {other}");
                }
            }

            AssertNoOverlap(Control.Column.worldBound, Control.Legend.worldBound, $"{where}: column and legend");
            Capture(texture, "roads-overlay-1440x1080-" + largest);
            App.Ui.Panel.targetTexture = null;
            Object.Destroy(texture);
        }

        [UnityTest]
        public IEnumerator Roads_TheTintAndLegend_SwitchToNightInTheSameFrame()
        {
            yield return NewGame();
            Overlays.SetActive(MapOverlayIds.Roads);
            yield return Frames(2);
            var palette = OverlayLegends.RoadsPalette;
            for (var k = 1; k <= palette.Count; k++)
            {
                Assert.AreEqual(palette[k - 1].Day.x, Presenter.Renderer.PaletteOf(k).x, 1e-4f, $"class {k} Day");
                Assert.AreEqual(palette[k - 1].Day.w, Presenter.Renderer.PaletteOf(k).w, 1e-4f, $"class {k} Day opacity");
            }

            var rows = Control.LegendRows.ToList();
            Assert.AreEqual(2, rows.Count, "Road and Service road; the dimming is not listed");
            Assert.IsTrue(rows[0].Q("overlay-swatch-fill").ClassListContains(OverlayStyle.SwatchClass("road")));
            Assert.IsTrue(rows[1].Q("overlay-swatch-fill").ClassListContains(OverlayStyle.SwatchClass("service-road")));
            var texture = UseClearedScreenSize(1440, 1080);
            yield return Frames(3);
            Capture(texture, "roads-overlay-day");

            App.Settings.Set(App.Settings.Current.WithTheme(Theme.Night));
            Assert.IsTrue(Overlays.Night, "the service follows the theme at once");
            for (var k = 1; k <= palette.Count; k++)
            {
                Assert.AreEqual(palette[k - 1].Night.x, Presenter.Renderer.PaletteOf(k).x, 1e-4f, $"class {k} Night in the same frame");
                Assert.AreEqual(palette[k - 1].Night.z, Presenter.Renderer.PaletteOf(k).z, 1e-4f, $"class {k} Night in the same frame");
            }

            Assert.IsTrue(HudRoot.ClassListContains("theme-night") || HudRoot.panel.visualTree.Q(className: "theme-night") != null,
                "the swatches use token classes, which the theme class restyles in the same frame");
            yield return Frames(3);
            Capture(texture, "roads-overlay-night");
            App.Ui.Panel.targetTexture = null;
            Object.Destroy(texture);
            App.Settings.Set(App.Settings.Current.WithTheme(Theme.Day));
            Assert.IsFalse(Overlays.Night);
        }
    }
}
