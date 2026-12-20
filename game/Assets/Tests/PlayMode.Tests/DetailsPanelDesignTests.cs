using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Mogul.Presentation.Session;
using Mogul.Simulation.Services;
using Mogul.Simulation.Session;
using Mogul.Simulation.Slopes;
using Mogul.Simulation.Viewing;
using Mogul.UI.Details;
using Mogul.UI.Settings;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>
    /// The details panel follows the design system's details panel component (game-ui-details-panel-design; specs
    /// object-details-panel "Details panel look", "Details panel height follows content", "Details panel layout").
    /// </summary>
    public sealed class DetailsPanelDesignTests : HudFixture
    {
        private static GameSession Session => SimulationRunner.Current.Session;

        private static DetailsPanel Details => GameUi.Details;

        private static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;

        private static readonly Dictionary<Theme, (string Dusk, string Gold, string Surface200, string Ink)> Tokens = new()
        {
            [Theme.Day] = ("#13345c", "#f5b942", "#eaf3fc", "#0d2a4a"),
            [Theme.Night] = ("#1d4778", "#f5b942", "#12263f", "#e4eefa"),
        };

        private static BuiltServiceBuilding Build(string designId)
        {
            var design = ServiceBuildingCatalogue.Get(designId);
            var spot = ServiceBuildingPresenterTests.FindSpot(Session, design, 0f, r => r.IsValid, null);
            var result = new BuildServiceBuildingCommand(designId, spot, 0f).Execute(Session);
            Assert.IsTrue(result.Built);
            return result.Building;
        }

        private static IEnumerator OpenLift()
        {
            var lift = WorldSelectionTests.ChairInView();
            Assert.IsTrue(WorldSelectionHub.Select(new SelectionTarget(SelectionKind.Lift, lift)));
            Assert.IsTrue(Details.IsOpen);
            yield return Frames(3);
        }

        private static bool Opaque(Color c) => c.a > 0.01f;

        private static void AssertColor(Color expected, Color actual, string what) =>
            Assert.IsTrue(Mathf.Abs(expected.r - actual.r) < 0.01f && Mathf.Abs(expected.g - actual.g) < 0.01f &&
                          Mathf.Abs(expected.b - actual.b) < 0.01f, $"{what}: expected {expected}, was {actual}");

        /// <summary>Elements of the body that paint a background, outside controls (buttons keep their own fills).</summary>
        private static IEnumerable<VisualElement> BodyFills()
        {
            var body = Details.Panel.Q("details-body");
            foreach (var e in body.Query<VisualElement>().ToList())
            {
                var inControl = false;
                for (var p = e; p != null && p != body; p = p.parent)
                {
                    if (p is Button || p is Scroller)
                    {
                        inControl = true;
                        break;
                    }
                }

                if (!inControl && IsShown(e) && Opaque(e.resolvedStyle.backgroundColor))
                {
                    yield return e;
                }
            }
        }

        [UnityTest]
        public IEnumerator Colours_FollowTheTokens_InDayAndNight([Values(Theme.Day, Theme.Night)] Theme theme)
        {
            yield return NewGame();
            App.Settings.Set(App.Settings.Current.WithTheme(theme));
            var texture = UseClearedScreenSize(1280, 720);
            yield return OpenLift();
            Capture(texture, "details-lift-" + theme.ToString().ToLowerInvariant());
            var t = Tokens[theme];

            var bar = Details.Panel.Q(className: "panel__title-bar");
            AssertColor(Hex(t.Dusk), bar.resolvedStyle.backgroundColor, $"{theme}: title bar dusk");
            AssertColor(Hex(t.Gold), Details.Title.resolvedStyle.color, $"{theme}: title gold");
            AssertColor(Hex(t.Surface200), Details.Panel.resolvedStyle.backgroundColor, $"{theme}: panel surface-200");

            // Nothing in the body paints over the panel's surface-200 (the cause of the dark body, game-ui-details-panel-design 2.1).
            foreach (var e in BodyFills())
            {
                AssertColor(Hex(t.Surface200), e.resolvedStyle.backgroundColor,
                    $"{theme}: {e.GetType().Name} '{e.name}' [{string.Join(" ", e.GetClasses())}] paints the body");
            }

            var value = Details.Panel.Q("details-body").Q<Label>(className: "details-panel__value");
            Assert.IsNotNull(value, "a fact row");
            AssertColor(Hex(t.Ink), value.resolvedStyle.color, $"{theme}: value ink");
        }

        // ---------- 2.2: the height follows the content, up to the free space ----------

        private void SetScale(int percent) => App.Settings.Set(App.Settings.Current.WithUiScale(percent));

        private static float Height => Details.Frame.layout.height;

        private static void AssertWithinTheFreeSpace(string where)
        {
            Assert.IsFalse(float.IsNaN(Details.MaxHeight), $"{where}: the panel has a maximum height");
            Assert.LessOrEqual(Height, Details.MaxHeight + 1f, $"{where}: no taller than the free space");
            var frame = Details.Frame.worldBound;
            var close = Details.CloseButton.worldBound;
            Assert.IsTrue(frame.Contains(close.min) && frame.Contains(close.max - Vector2.one * 0.5f), $"{where}: the close button is inside the panel");
            Assert.Greater(Details.Panel.Q(className: "panel__title-bar").layout.height, 43.5f, $"{where}: the title bar keeps its height");
        }

        [UnityTest]
        public IEnumerator FewFacts_GiveAShorterPanel_ThanALift_AndNeitherExceedsTheFreeSpace_AtEveryScale()
        {
            yield return NewGame();
            var texture = UseClearedScreenSize(1280, 720);
            var station = Build(ServiceBuildingCatalogue.MedicalCentreId); // few facts (the rescue station gained its patrol rows in game-play-ski-patrol-rescue)
            var lift = WorldSelectionTests.ChairInView();
            foreach (var scale in GameSettings.AllowedUiScales)
            {
                SetScale(scale);
                Assert.IsTrue(WorldSelectionHub.Select(new SelectionTarget(SelectionKind.ServiceBuilding, station.Id)));
                yield return Frames(4);
                var where = $"1280×720 at {scale}%";
                AssertWithinTheFreeSpace(where + ", medical centre");
                var shortHeight = Height;
                Assert.Less(shortHeight, Details.MaxHeight - 0.5f, $"{where}: the medical centre's panel does not fill the free space");

                Assert.IsTrue(WorldSelectionHub.Select(new SelectionTarget(SelectionKind.Lift, lift)));
                yield return Frames(4);
                AssertWithinTheFreeSpace(where + ", lift");
                Assert.Greater(Height, shortHeight + 0.5f, $"{where}: the lift panel with its blocks is taller");
                if (scale == GameSettings.AllowedUiScales[GameSettings.AllowedUiScales.Count - 1])
                {
                    Capture(texture, $"details-lift-1280x720-{scale}");
                }
            }

            App.Ui.Panel.targetTexture = null;
            Object.Destroy(texture);
        }

        [UnityTest]
        public IEnumerator OverflowingPanel_StopsAtTheFreeSpace_ScrollsItsBody_AndKeepsTheCloseButton()
        {
            yield return NewGame();
            UseClearedScreenSize(1280, 720);
            SetScale(GameSettings.AllowedUiScales[GameSettings.AllowedUiScales.Count - 1]);
            yield return OpenLift();
            for (var i = 0; i < 40; i++)
            {
                DetailsRows.Row(Details.Body, "Extra fact " + i).text = i.ToString();
            }

            yield return Frames(4);
            AssertWithinTheFreeSpace("overflowing lift panel");
            Assert.AreEqual(Details.MaxHeight, Height, 1f, "the panel stops at its maximum");
            var viewport = Details.Body.contentViewport.layout.height;
            Assert.Greater(Details.Body.contentContainer.layout.height, viewport + 1f, "the content is taller than the body");

            Details.Body.scrollOffset = new Vector2(0f, 200f);
            yield return Frames(2);
            Assert.Greater(Details.Body.scrollOffset.y, 100f, "the body scrolls");
            AssertWithinTheFreeSpace("scrolled");
        }

        // ---------- 3.1: compact fact rows, full-size controls ----------

        [UnityTest]
        public IEnumerator FactRows_AreCompact_AndEveryButtonIsAHitTarget([Values(85, 130)] int scale)
        {
            yield return NewGame();
            UseClearedScreenSize(1280, 720);
            SetScale(scale);
            yield return OpenLift();
            var rows = Details.Body.Query(className: DetailsRows.RowClass).Where(IsShown).ToList();
            Assert.Greater(rows.Count, 5, "the lift has fact rows");
            foreach (var row in rows.Where(r => r.Q<Button>() == null))
            {
                Assert.Less(row.layout.height, 44f, $"{scale}%: fact row '{row.Q<Label>()?.text}' is compact");
            }

            var key = Details.Body.Q<Label>(className: "details-panel__key");
            Assert.AreEqual(14f, key.resolvedStyle.fontSize, 0.01f, "keys use the 14px label style");
            Assert.AreEqual(TextAnchor.MiddleRight, Details.Body.Q<Label>(className: "details-panel__value").resolvedStyle.unityTextAlign);

            foreach (var button in Details.Panel.Query<Button>().Where(IsShown).ToList())
            {
                Assert.GreaterOrEqual(button.layout.width + 0.5f, 44f, $"{scale}%: {button.name} '{button.text}' width");
                Assert.GreaterOrEqual(button.layout.height + 0.5f, 44f, $"{scale}%: {button.name} '{button.text}' height");
            }
        }

        // ---------- 3.2: a lift, building, slope and visitor panel, for the task notes ----------

        /// <summary>A slope beside the game's chair lift, from its top back to its base.</summary>
        private static Slope SlopeBesideTheChair()
        {
            var lift = WorldSelectionTests.ChairInView();
            var ends = Session.LiftEnds().First(e => e.LiftId == lift);
            Session.BalanceTaler = 50_000_000;
            foreach (var x in new[] { 30f, -30f, 60f, -60f })
            {
                var side = new Unity.Mathematics.float2(x, 0f);
                var result = Session.BuildSlope(new SlopeRequest(ends.Exit + side, 80f, ends.Entrance + side, 80f, null, 20f));
                if (result.Built)
                {
                    return result.Slope;
                }
            }

            Assert.Inconclusive("no slope fits beside the chair lift");
            return null;
        }

        [UnityTest]
        public IEnumerator Screenshots_OfALift_ABuilding_ASlope_AndAVisitor([Values(Theme.Day, Theme.Night)] Theme theme)
        {
            yield return NewGame();
            App.Settings.Set(App.Settings.Current.WithTheme(theme));
            var texture = UseClearedScreenSize(1280, 720);
            var suffix = theme.ToString().ToLowerInvariant();

            yield return OpenLift();
            Capture(texture, "details-3.2-lift-" + suffix);

            var station = Build(ServiceBuildingCatalogue.RescueStationId);
            Assert.IsTrue(WorldSelectionHub.Select(new SelectionTarget(SelectionKind.ServiceBuilding, station.Id)));
            yield return Frames(3);
            Capture(texture, "details-3.2-building-" + suffix);

            var slope = SlopeBesideTheChair();
            Details.Show(new SlopeDetailsContent(() => Session, slope.Id));
            yield return Frames(3);
            Capture(texture, "details-3.2-slope-" + suffix);

            var (visitors, _, lena, _) = VisitorInspectPlayTests.Queueing();
            Details.Show(new VisitorDetailsContent(() => visitors, lena.Id));
            yield return Frames(3);
            Capture(texture, "details-3.2-visitor-" + suffix);
            Assert.IsTrue(Details.IsOpen);
        }
    }
}
