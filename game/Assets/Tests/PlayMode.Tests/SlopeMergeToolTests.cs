using System.Collections;
using System.Linq;
using Mogul.Presentation.Session;
using Mogul.Presentation.Slopes;
using Mogul.Simulation.Session;
using Mogul.Simulation.Slopes;
using Mogul.Tools.Terrain;
using Mogul.UI.Build;
using Mogul.UI.Build.Terrain;
using Mogul.UI.Game;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Mogul.Tests
{
    /// <summary>
    /// Merging in Draw slope in the Game scene (game-play-slope-merging tasks 2.4 and 2.5), driven by taps only: the
    /// Merge into Slope N button, the merge-point mark, the confirmation when the colour rises, Confirm and the junction
    /// zone drawn with the host. The base map decides whether the way on is harder than the new slope, so the
    /// confirmation path runs when the terrain raises the colour and the at-once path otherwise (the EditMode
    /// SlopeMergeConfirmTests cover both on fixed hills).
    /// </summary>
    public sealed class SlopeMergeToolTests : SaveFixture
    {
        private InputTestFixture _input;
        private Touchscreen _touch;

        [TearDown]
        public void ResetInput()
        {
            _input?.TearDown();
            _input = null;
            CurrentGame.Changed -= HoldTheClock;
        }

        [UnityTearDown]
        public IEnumerator LeaveTheGame() => LeaveToEmptyScene();

        private static GameSceneController Hud => Object.FindAnyObjectByType<GameSceneController>();

        private static TerrainEditorTool Tool => Object.FindAnyObjectByType<TerrainEditorTool>();

        private static DrawSlopeOption Slope => Tool.Slope;

        private static void HoldTheClock(GameSession session)
        {
            if (SimulationRunner.Current != null)
            {
                SimulationRunner.Current.GameSpeed = 0f;
            }
        }

        private IEnumerator StartGame()
        {
            _input = new InputTestFixture();
            _input.Setup();
            _touch = InputSystem.AddDevice<Touchscreen>();
            InputSystem.AddDevice<Mouse>();
            Boot();
            yield return LoadMainMenu();
            Click(Q("new-game"));
            yield return WaitForGameScene();
            yield return WaitFor(() => Hud != null && Hud.BuildMenu != null && Tool != null, "the HUD and the terrain editor");
            HoldTheClock(Game);
            CurrentGame.Changed += HoldTheClock;
            Game.InPlayArea = _ => true;
            Game.BalanceTaler = 5_000_000;
        }

        private static IEnumerator OpenTerrain()
        {
            var menu = Hud.BuildMenu;
            if (!menu.IsOpen)
            {
                Click(menu.BuildButton);
            }

            yield return null;
            Click(menu.TileOf(BuildCategory.Slopes));
            yield return null;
            yield return null;
        }

        private IEnumerator Tap(Vector2 screen)
        {
            _input.BeginTouch(1, screen, queueEventOnly: true, screen: _touch);
            yield return null;
            _input.EndTouch(1, screen, queueEventOnly: true, screen: _touch);
            yield return null;
            yield return null;
        }

        private IEnumerator TouchDrag(Vector2 from, Vector2 to)
        {
            _input.BeginTouch(1, from, queueEventOnly: true, screen: _touch);
            yield return null;
            for (var i = 1; i <= 12; i++)
            {
                _input.MoveTouch(1, Vector2.Lerp(from, to, i / 12f), queueEventOnly: true, screen: _touch);
                yield return null;
            }

            _input.EndTouch(1, to, queueEventOnly: true, screen: _touch);
            yield return null;
            yield return null;
        }

        private static Vector2 ScreenOf(float2 map)
        {
            var world = new Vector3(map.x, Game.Field.AltitudeAt(map.x, map.y), map.y);
            foreach (var hit in Physics.RaycastAll(new Ray(new Vector3(map.x, 20000f, map.y), Vector3.down), 40000f))
            {
                if (hit.collider is TerrainCollider)
                {
                    world = hit.point;
                    break;
                }
            }

            var s = Tool.Camera.WorldToScreenPoint(world);
            return new Vector2(s.x, s.y);
        }

        private static bool OnScreen(float2 map)
        {
            var s = ScreenOf(map);
            return s.x > Screen.width * 0.2f && s.x < Screen.width * 0.8f && s.y > Screen.height * 0.25f && s.y < Screen.height * 0.75f;
        }

        /// <summary>
        /// Builds a host slope in view and finds a second start beside its top from which a slope bent onto the host's
        /// centre line can merge into it: (host, new start, bend point). Inconclusive when the base map offers none.
        /// </summary>
        private static (Slope Host, float2 Start, float2 Bend) BuildHostAndFindMerge()
        {
            var field = Game.Field;
            var points = new System.Collections.Generic.List<float2>();
            for (var y = 0.3f; y <= 0.72f; y += 0.042f)
            {
                for (var x = 0.25f; x <= 0.75f; x += 0.05f)
                {
                    if (Tool.ScreenToMap(new Vector2(Screen.width * x, Screen.height * y), out var map))
                    {
                        points.Add(map);
                    }
                }
            }

            var tries = 0;
            foreach (var top in points.OrderByDescending(p => field.AltitudeAt(p.x, p.y)))
            {
                foreach (var bottom in points)
                {
                    var d = math.distance(top, bottom);
                    if (d < 250f || d > 450f || field.AltitudeAt(bottom.x, bottom.y) > field.AltitudeAt(top.x, top.y) - 30f || ++tries > 300)
                    {
                        continue;
                    }

                    if (!Game.PlanSlope(new SlopeRequest(top, SlopeLimits.ZoneDefault, bottom, SlopeLimits.ZoneDefault)).IsValid)
                    {
                        continue;
                    }

                    var down = math.normalize(bottom - top);
                    var side = new float2(-down.y, down.x);
                    foreach (var offset in new[] { 110f, -110f, 150f, -150f })
                    {
                        var start = top + side * offset + down * 20f;
                        var bend = math.lerp(top, bottom, 0.45f);
                        if (!OnScreen(start) || !OnScreen(bend) || Game.SlopeNetwork.ZoneAt(start) != null
                            || field.AltitudeAt(start.x, start.y) < field.AltitudeAt(bend.x, bend.y) + 20f)
                        {
                            continue;
                        }

                        var hostResult = Game.BuildSlope(new SlopeRequest(top, SlopeLimits.ZoneDefault, bottom, SlopeLimits.ZoneDefault));
                        Assert.IsTrue(hostResult.Built, string.Join(", ", hostResult.Estimate.Plan.Issues.Select(i => i.Text)));
                        return (hostResult.Slope, start, bend);
                    }
                }
            }

            Assert.Inconclusive($"no host slope with room for a second slope beside it in view ({points.Count} points, {tries} plans)");
            return default;
        }

        /// <summary>Draws the new slope by taps and a drag: start, the host's end zone, then the line bent onto the host.</summary>
        private IEnumerator DrawIntoHost(Slope host, float2 start, float2 bend)
        {
            yield return OpenTerrain();
            var endZone = Game.SlopeNetwork.FindZone(host.EndZoneId);
            yield return Tap(ScreenOf(start));
            yield return Tap(ScreenOf(endZone.Centre));
            Assert.AreEqual(3, Slope.Step, "both zones placed by taps");
            Assert.AreEqual(endZone.Id, Slope.EndZone.ZoneId, "the end snaps to the host's end zone");
            var middle = Slope.Plan.Profile.PointAt(Slope.Plan.Length * 0.4f);
            yield return TouchDrag(ScreenOf(middle), ScreenOf(bend));
            yield return null;
            if (Slope.MergeCandidate == null)
            {
                Assert.Inconclusive("the bent line does not enter the host's strip above its end section on this map");
            }
        }

        [UnityTest]
        public IEnumerator NoCandidate_NoMergeButton()
        {
            yield return StartGame();
            var (host, start, _) = BuildHostAndFindMerge();
            yield return OpenTerrain();
            // A slope from the new start that ends in a zone of its own.
            var end = start + (Game.SlopeNetwork.FindZone(host.EndZoneId).Centre - Game.SlopeNetwork.FindZone(host.StartZoneId).Centre) * 0.6f;
            yield return Tap(ScreenOf(start));
            yield return Tap(ScreenOf(end));
            if (Slope.Step != 3)
            {
                Assert.Inconclusive("the second end is not below the start on this map");
            }

            Assert.IsNull(Slope.MergeCandidate);
            Assert.AreEqual(DisplayStyle.None, Tool.ActionButtons[DrawSlopeOption.MergeActionId].resolvedStyle.display, "no Merge button");
            Assert.IsNull(Slope.View.MergePointShown, "no merge point mark");
        }

        [UnityTest]
        public IEnumerator MergeButton_MarksThePoint_AndMergesByTap_WithTheConfirmationWhenTheColourRises()
        {
            yield return StartGame();
            var texture = UseScreenSize(1280, 720);
            yield return null;
            var (host, start, bend) = BuildHostAndFindMerge();
            yield return DrawIntoHost(host, start, bend);
            yield return null;

            var merge = Tool.ActionButtons[DrawSlopeOption.MergeActionId];
            Assert.AreEqual(DisplayStyle.Flex, merge.resolvedStyle.display, "Button appears");
            Assert.AreEqual("Merge into Slope " + host.Id, merge.text);
            Assert.GreaterOrEqual(merge.layout.width + 0.5f, 44f, "44 px wide");
            Assert.GreaterOrEqual(merge.layout.height + 0.5f, 44f, "44 px high");
            Assert.IsNotNull(Slope.View.MergePointShown, "the merge point is marked on the preview");
            Assert.Less(math.distance(Slope.View.MergePointShown.Value, Slope.MergeCandidate.MergePoint), 0.01f);

            var price = Slope.Estimate.Quote.TotalTaler;
            var bends = Slope.Bends.Count;
            var raises = Slope.MergeCandidate.WayOnColour
                         > Game.PlanSlope(SlopeMerging.Cut(Slope.Request(), Slope.Estimate.Plan, Slope.MergeCandidate)).Profile.Colour;
            Click(merge, touch: true);
            yield return null;
            yield return null;

            if (raises)
            {
                // Blue into red, cancelled: the slope stays as it was.
                Assert.IsTrue(Slope.MergeConfirmOpen, "the confirmation opens");
                var colour = SlopeEditText.ColourName(Slope.MergeConfirmColour).ToLowerInvariant();
                Assert.AreEqual($"This slope will become {colour}, because the slope it joins is {colour} below the junction.", Tool.StepBar.Reason);
                var ok = Tool.ActionButtons[DrawSlopeOption.MergeConfirmActionId];
                var cancel = Tool.ActionButtons[DrawSlopeOption.MergeCancelActionId];
                foreach (var b in new[] { ok, cancel })
                {
                    Assert.AreEqual(DisplayStyle.Flex, b.resolvedStyle.display, b.name);
                    Assert.GreaterOrEqual(b.layout.width + 0.5f, 44f, b.name);
                    Assert.GreaterOrEqual(b.layout.height + 0.5f, 44f, b.name);
                }

                Click(cancel, touch: true);
                yield return null;
                Assert.IsFalse(Slope.MergeConfirmOpen);
                Assert.AreEqual(0, Slope.JoinsSlopeId, "Cancel leaves the slope unmerged");
                Assert.AreEqual(bends, Slope.Bends.Count);
                Assert.AreEqual(price, Slope.Estimate.Quote.TotalTaler, "at its old price");

                // Blue into red, confirmed.
                Click(merge, touch: true);
                yield return null;
                Click(ok, touch: true);
                yield return null;
                yield return null;
                Assert.AreEqual(host.Id, Slope.JoinsSlopeId, "merged");
                StringAssert.Contains($"(joins Slope {host.Id})", Tool.DifficultyLabel.text, "the raised colour");
                Assert.IsTrue(Tool.DifficultyLabel.ClassListContains("slope-difficulty--" + Slope.Colour.ToString().ToLowerInvariant()), "the swatch");
            }
            else
            {
                // Red into blue: merged at once with no confirmation, its colour kept.
                Assert.IsFalse(Slope.MergeConfirmOpen, "no confirmation");
                Assert.AreEqual(host.Id, Slope.JoinsSlopeId, "merged at once");
                Assert.AreEqual(Slope.Plan.Profile.Colour, Slope.Colour, "the colour stays");
            }

            StringAssert.StartsWith("Joins Slope " + host.Id, Tool.StepBar.Figures);
            Assert.Less(Slope.Estimate.Quote.TotalTaler, price, "the shortened slope costs less");
            Assert.AreEqual(DisplayStyle.None, merge.resolvedStyle.display, "no second merge");
            texture.Release();
        }

        // --- 2.5 ---------------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator ConfirmAMergedSlope_ChargesTheShownPrice_DrawsTheJunctionWithTheHost_AndColoursTheMarkers()
        {
            yield return StartGame();
            var (host, start, bend) = BuildHostAndFindMerge();
            yield return DrawIntoHost(host, start, bend);
            Click(Tool.ActionButtons[DrawSlopeOption.MergeActionId], touch: true);
            yield return null;
            if (Slope.MergeConfirmOpen)
            {
                Click(Tool.ActionButtons[DrawSlopeOption.MergeConfirmActionId], touch: true);
                yield return null;
            }

            Assert.AreEqual(host.Id, Slope.JoinsSlopeId, "merged");
            Assert.IsTrue(Slope.CanConfirm, Slope.Reason);
            var price = Slope.Estimate.Quote.TotalTaler;
            var balance = Game.BalanceTaler;
            Click(Tool.StepBar.ConfirmButton, touch: true);
            yield return null;
            yield return null;

            var built = Slope.LastResult?.Slope;
            Assert.IsNotNull(built, "the merged slope is built");
            Assert.AreEqual(balance - price, Game.BalanceTaler, "the balance dropped by the shown price");
            var junction = Game.SlopeNetwork.FindZone(built.EndZoneId);
            Assert.IsTrue(junction.IsJunction, "the slope ends in a junction zone");
            Assert.AreEqual(host.Id, junction.HostSlopeId);

            var view = Object.FindAnyObjectByType<SlopeNetworkView>();
            Assert.IsNotNull(view);
            Assert.IsTrue(view.Zones.ContainsKey(junction.Id), "the junction zone is drawn");
            var material = view.Zones[junction.Id].GetComponent<MeshRenderer>().sharedMaterial;
            Assert.AreSame(view.Strips[host.Id].GetComponent<MeshRenderer>().sharedMaterial, material, "one area of slope snow with the host");
            Assert.AreSame(view.Strips[built.Id].GetComponent<MeshRenderer>().sharedMaterial, material);
            yield return null;
            Assert.AreEqual(built.Colour, view.Markers.ColourShown(built.Id), "markers in the network colour");
            Assert.AreEqual(host.Colour, view.Markers.ColourShown(host.Id));
        }

        // --- 3.4 ---------------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator DemolishTheHost_ItsConfirmationListsTheMergedSlope_AndConfirmLeavesItADeadEnd()
        {
            yield return StartGame();
            var (host, start, bend) = BuildHostAndFindMerge();
            yield return DrawIntoHost(host, start, bend);
            Click(Tool.ActionButtons[DrawSlopeOption.MergeActionId], touch: true);
            yield return null;
            if (Slope.MergeConfirmOpen)
            {
                Click(Tool.ActionButtons[DrawSlopeOption.MergeConfirmActionId], touch: true);
                yield return null;
            }

            Click(Tool.StepBar.ConfirmButton, touch: true);
            yield return null;
            yield return null;
            var merged = Slope.LastResult?.Slope;
            Assert.IsNotNull(merged, "the merged slope is built");
            var junctionId = merged.EndZoneId;

            var panel = new Mogul.UI.Details.SlopeDetailsContent(() => Game, host.Id);
            panel.Refresh();
            panel.Actions.Open(); // the panel is not attached to the HUD here: its Demolish button's handler
            yield return null;
            Assert.IsTrue(panel.Actions.IsOpen, "the confirmation opens");
            Assert.AreEqual(DisplayStyle.Flex, panel.Actions.WarningsLabel.style.display.value);
            StringAssert.Contains("will become a dead end", panel.Actions.WarningsLabel.text, "the merged slope is listed");
            Assert.AreEqual(1, panel.Actions.Quote.Warnings.Count(w => w.EndsWith("will become a dead end")), "one merged slope, listed once");

            panel.Actions.Confirm(); // the Confirm button's handler
            yield return null;
            yield return null;
            Assert.IsTrue(Game.SlopeNetwork.FindSlope(host.Id) == null || Game.IsSlopeClosing(host.Id), "the host is gone or closing");
            if (Game.SlopeNetwork.FindSlope(host.Id) == null)
            {
                var zone = Game.SlopeNetwork.FindZone(junctionId);
                Assert.IsNotNull(zone, "the merged slope keeps its end zone");
                Assert.IsFalse(zone.IsJunction, "an ordinary end zone now");
                Assert.AreEqual(merged.SteepnessColour, merged.Colour, "its own colour again");
            }
        }
    }
}
