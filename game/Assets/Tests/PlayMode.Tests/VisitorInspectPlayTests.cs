using System;
using System.Collections;
using System.Linq;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Simulation.Viewing;
using Mogul.Simulation.Visitors;
using Mogul.UI.Details;
using Mogul.UI.Hud;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>
    /// The visitor details panel, the Follow button and chip, and What visitors say (game-play-visitor-inspect tasks 3.2, 4.2 and
    /// 5.1). The content and follow tests use a bare session stepped with a fake world; the feed and chip layout tests use the Game scene.
    /// </summary>
    public sealed class VisitorInspectPlayTests : HudFixture
    {
        private static readonly float2 HotelAt = new float2(1000f, 200f);

        private sealed class SlopeSource : ISlopeSource
        {
            private readonly System.Collections.Generic.List<SourceZone> _zones = new System.Collections.Generic.List<SourceZone>();
            private readonly System.Collections.Generic.List<SourceSlope> _slopes = new System.Collections.Generic.List<SourceSlope>();

            public System.Collections.Generic.IReadOnlyList<SourceZone> Zones => _zones;

            public System.Collections.Generic.IReadOnlyList<SourceSlope> Slopes => _slopes;

            public PisteColour RunColourBelow(int slopeId, float runDistance) => _slopes.Find(s => s.Id == slopeId)?.Colour ?? PisteColour.Green;

            public SlopeSource Zone(int id, float x, float z)
            {
                _zones.Add(new SourceZone(id, new float2(x, z), 30f));
                return this;
            }

            public SlopeSource Slope(int id, PisteColour colour, int from, int to)
            {
                var a = _zones.Find(z => z.Id == from).Centre;
                var b = _zones.Find(z => z.Id == to).Centre;
                var line = new System.Collections.Generic.List<float2>();
                for (var i = 0; i <= 10; i++)
                {
                    line.Add(math.lerp(a, b, i / 10f));
                }

                _slopes.Add(new SourceSlope(id, colour, from, to, line, 15f));
                return this;
            }
        }

        private static GameSession BareSession()
        {
            var f = new HeightField(151, 151, 2f);
            for (var z = 0; z < 151; z++)
            {
                for (var x = 0; x < 151; x++)
                {
                    f[x, z] = 1200f;
                }
            }

            return GameSession.FromMap(f, new MapCover());
        }

        private static FixedVisitorWorld World()
        {
            var lift = new NetworkLift(1, "Dorfbahn", new float2(1000f, 290f), new float2(1000f, 908f), 900f, 3f);
            var zones = new SlopeSource().Zone(1, 1000f, 908f).Zone(2, 1000f, 290f).Slope(1, PisteColour.Blue, 1, 2);
            var network = ResortNetworkBuilder.Build(new[] { lift }, zones,
                new[] { new NetworkPlace(NetworkPlaceKind.Hotel, 1, HotelAt, "Hotel Alpenrose") }, p => p.y < 500f);
            var world = new FixedVisitorWorld { Network = network };
            world.AccommodationList.Add(new VisitorHome(VisitorHomeKind.Hotel, 1, HotelAt, 40, 75.0, "Hotel Alpenrose"));
            return world;
        }

        /// <summary>A stay group of two queueing at the Dorfbahn.</summary>
        internal static (GameSession Session, FixedVisitorWorld World, Visitor Lena, Visitor Other) Queueing()
        {
            var session = BareSession();
            var world = World();
            var now = VisitorSystem.At(VisitorSystem.DayOf(session.Calendar.GameSeconds), 10.0);
            var group = session.Visitors.Spawn(world, VisitorKind.StayGuest, world.AccommodationList[0], 2, 7, now);
            var lena = session.Visitors.Registry.Find(group.Members[0]);
            var other = session.Visitors.Registry.Find(group.Members[1]);
            lena.Skill = VisitorSkill.Intermediate;
            session.Visitors.DropAt(world, lena.Id, world.Network.LiftBase(1), now);
            session.Visitors.DropAt(world, other.Id, world.Network.LiftBase(1), now);
            return (session, world, lena, other);
        }

        // --- 3.2 the details content -----------------------------------------------------------------------------

        [Test]
        public void TheContent_ShowsEveryListedValue_ForAGuestInAQueue()
        {
            var (session, world, lena, other) = Queueing();
            var content = new VisitorDetailsContent(() => session, lena.Id);
            content.Refresh();
            Assert.AreEqual(lena.Name, content.Title);
            Assert.AreEqual((lena.Sport == Mogul.Simulation.Visitors.Appearance.VisitorSport.Ski ? "Skier" : "Snowboarder") + " · Intermediate", content.SportLabel.text);
            Assert.AreEqual("Stay guest", content.KindLabel.text);
            StringAssert.Contains(VisitorMood.BandName(lena.MoodBand), content.MoodLabel.text);
            StringAssert.Contains(VisitorDetailsContent.MoodIcon(lena.MoodBand), content.MoodLabel.text, "the band has an icon");
            Assert.IsTrue(content.Root.Q(VisitorDetailsContent.MoodBarName) != null, "and a bar");
            Assert.AreEqual(VisitorDetailsContent.BudgetName(session.Visitors.Registry.FindGroup(lena.GroupId).Budget ?? VisitorBudget.Standard), content.BudgetLabel.text);
            Assert.AreEqual("Queueing at Dorfbahn", content.ActivityLabel.text);
            Assert.AreEqual("Hotel Alpenrose", content.HomeLabel.text);
            StringAssert.StartsWith("Day 1 of 7, leaves ", content.StayLabel.text);
            StringAssert.Contains("Home by 21:00", content.PlanLabel.text);
            StringAssert.Contains("Tl", content.SpentStayLabel.text);
            Assert.AreEqual(1, content.ThoughtTexts.Count);
            StringAssert.Contains("Nice place, Hotel Alpenrose.", content.ThoughtTexts[0]);
            Assert.AreEqual(1, content.MemberButtons.Count);
            Assert.AreEqual(other.Name, content.MemberButtons[0].text);
        }

        [Test]
        public void BoardingTheLift_ChangesTheActivity_WithoutReopening()
        {
            var (session, world, lena, other) = Queueing();
            var content = new VisitorDetailsContent(() => session, lena.Id);
            content.Refresh();
            Assert.AreEqual("Queueing at Dorfbahn", content.ActivityLabel.text);
            var t = VisitorSystem.At(VisitorSystem.DayOf(session.Calendar.GameSeconds), 10.0);
            for (var i = 0; i < 3000 && lena.State == VisitorState.Queueing; i++)
            {
                session.Visitors.Step(world, t, t + 6, 0.1);
                t += 6;
            }

            content.Refresh();
            Assert.AreEqual("Riding Dorfbahn", content.ActivityLabel.text);
            Assert.IsTrue(content.ThoughtTexts.Any(x => x.Contains("Walked straight onto Dorfbahn") || x.Contains("Waited")), "the boarding wrote a thought");
        }

        [Test]
        public void TappingAMember_SelectsThem_AndEveryControlIsAtLeast44Px()
        {
            var (session, _, lena, other) = Queueing();
            var content = new VisitorDetailsContent(() => session, lena.Id);
            content.Refresh();
            WorldSelectionHub.Reset();
            try
            {
                SelectionTarget? selected = null;
                WorldSelectionHub.Selected += t => selected = t;
                content.SelectMember(other.Id); // what a tap on the member's button does
                Assert.AreEqual(new SelectionTarget(SelectionKind.Visitor, other.Id), selected, "the panel is switched to the member");
            }
            finally
            {
                WorldSelectionHub.Reset();
            }

            foreach (var button in content.MemberButtons.Concat(new[] { content.FollowButton }))
            {
                Assert.IsTrue(button.ClassListContains("details-panel__control"), button.name + " (details-panel__control: 48 px)");
            }
        }

        [Test]
        public void WhenTheVisitorLeaves_TheContentIsNoLongerValid()
        {
            var (session, _, lena, _) = Queueing();
            var content = new VisitorDetailsContent(() => session, lena.Id);
            Assert.IsTrue(content.IsValid);
            session.Visitors.Registry.RemoveGroup(lena.GroupId);
            Assert.IsFalse(content.IsValid, "the details panel then closes");
        }

        // --- 4.2 follow and the chip -----------------------------------------------------------------------------

        private sealed class FakeCamera : ICameraFollow
        {
            public Func<float2?> Target;

            public bool IsFollowing => Target != null;

            public event Action FollowEnded;

            public void Follow(Func<float2?> target) => Target = target;

            public void StopFollowing()
            {
                if (Target == null)
                {
                    return;
                }

                Target = null;
                FollowEnded?.Invoke();
            }

            public void Pan() => StopFollowing();
        }

        [Test]
        public void Follow_ShowsTheChip_AndTheButtonReadsStopFollowing_AndStopEndsIt()
        {
            var (session, _, lena, _) = Queueing();
            var camera = new FakeCamera();
            var hud = new VisualElement();
            using (var follow = new VisitorFollow(hud, () => session, null) { Camera = camera })
            {
                var content = new VisitorDetailsContent(() => session, lena.Id, follow);
                content.Refresh();
                Assert.AreEqual(VisitorFollow.FollowText, content.FollowButton.text);
                content.ToggleFollow();
                Assert.IsTrue(camera.IsFollowing);
                Assert.AreEqual("Following " + lena.Name, follow.ChipText);
                Assert.AreEqual(VisitorFollow.StopFollowingText, content.FollowButton.text);
                Assert.AreEqual(lena.Position, camera.Target().Value, "the camera follows the visitor's position");
                Assert.GreaterOrEqual(follow.StopButton.style.minHeight.value.value, 44f);

                follow.Stop();
                Assert.IsFalse(camera.IsFollowing);
                Assert.IsFalse(follow.IsFollowing);
                content.Refresh();
                Assert.AreEqual(VisitorFollow.FollowText, content.FollowButton.text);
            }
        }

        [Test]
        public void Follow_EndsOnPan_Escape_BuildTool_OtherSelection_AndWhenTheVisitorLeaves_ButNotWhenAPanelIsOpen()
        {
            var (session, _, lena, other) = Queueing();
            var camera = new FakeCamera();
            var hud = new VisualElement();
            var panelOpen = false;
            WorldSelectionHub.Reset();
            using (var follow = new VisitorFollow(hud, () => session, () => panelOpen) { Camera = camera })
            {
                follow.Start(lena.Id);
                camera.Pan();
                Assert.IsFalse(follow.IsFollowing, "a pan");

                follow.Start(lena.Id);
                panelOpen = true;
                follow.Tick(false);
                follow.Tick(true); // Escape closes the open panel first
                Assert.IsTrue(follow.IsFollowing, "Escape with a panel open");
                panelOpen = false;
                follow.Tick(false);
                follow.Tick(true);
                Assert.IsFalse(follow.IsFollowing, "Escape with no panel open");

                follow.Start(lena.Id);
                WorldSelectionHub.Blocked = () => true;
                follow.Tick(false);
                Assert.IsFalse(follow.IsFollowing, "a build tool opened");
                WorldSelectionHub.Blocked = null;

                follow.Start(lena.Id);
                WorldSelectionHub.Select(new SelectionTarget(SelectionKind.Visitor, lena.Id));
                Assert.IsTrue(follow.IsFollowing, "selecting the followed visitor changes nothing");
                WorldSelectionHub.Select(new SelectionTarget(SelectionKind.Visitor, other.Id));
                Assert.IsFalse(follow.IsFollowing, "another selection");

                follow.Start(lena.Id);
                WorldSelectionHub.Clear();
                Assert.IsTrue(follow.IsFollowing, "closing the panel keeps following");
                session.Visitors.Registry.RemoveGroup(lena.GroupId);
                follow.Tick(false);
                Assert.IsFalse(follow.IsFollowing, "the visitor left the resort");
                Assert.IsFalse(camera.IsFollowing);
            }

            WorldSelectionHub.Reset();
        }

        [Test]
        public void IndoorsTheChipNamesTheBuilding()
        {
            var session = BareSession();
            var world = World();
            var now = VisitorSystem.At(VisitorSystem.DayOf(session.Calendar.GameSeconds), 10.0);
            var group = session.Visitors.Spawn(world, VisitorKind.StayGuest, world.AccommodationList[0], 1, 7, now);
            var lena = session.Visitors.Registry.Find(group.Members[0]);
            Assert.AreEqual(VisitorState.InAccommodation, lena.State);
            var camera = new FakeCamera();
            using (var follow = new VisitorFollow(new VisualElement(), () => session, null) { Camera = camera })
            {
                follow.Start(lena.Id);
                Assert.AreEqual(lena.Name + " is in Hotel Alpenrose", follow.ChipText);
                Assert.AreEqual(lena.Position, camera.Target().Value, "the camera holds at the building");
            }
        }

        // --- 5.1 What visitors say (Game scene) ------------------------------------------------------------------

        private static ResortMenuController Menu => GameUi.ResortMenu;

        private static VisitorFeedPanel Feed => GameUi.VisitorFeed;

        private sealed class RecordingCamera : ICameraControls
        {
            public float2? Focused;
            public CameraView View => default;
            public CameraView TargetView => default;
            public float3 FocusPosition => default;
            public float3 CameraPosition => default;
            public float ZoomLevel => 0f;
            public bool IgnoreLimits { get; set; }
            public void Zoom(float steps) { }
            public void Rotate(float degrees) { }
            public void Tilt(float degrees) { }
            public void ResetHeading() { }
            public void SetView(CameraView view) { }
            public void FocusOn(float2 point) => Focused = point;
        }

        [UnityTest]
        public IEnumerator TheEntry_OpensTheFeed_WhichListsTheBusyLift_AndShowMeMovesTheCamera()
        {
            yield return NewGame();
            Assert.AreEqual(1, SaveFixture.BuildTowLifts(1));
            yield return Frames(3);
            var session = GameUi.Game;
            var network = session.VisitorWorld.Network;
            var lift = network.Lifts.Values.First();
            var now = session.Calendar.GameSeconds;
            session.Visitors.Step(session.VisitorWorld, now, now + 6); // reads the network the names come from
            for (var id = 1; id <= 34; id++)
            {
                session.Visitors.Feed.Record(id, new Thought(now - 600, ThoughtKind.LongWait, ThoughtSubjectKind.Lift, lift.Id, id % 2 == 0 ? 16 : 18, false));
            }

            var recorder = new RecordingCamera();
            var real = CameraControls.Current;
            CameraControls.Current = recorder;
            try
            {
                yield return TapTheResortPill(true);
                yield return new WaitForSecondsRealtime(0.3f);
                Assert.GreaterOrEqual(Menu.EntryButton(VisitorFeedPanel.EntryId).worldBound.height, 44f);
                Click(Menu.EntryButton(VisitorFeedPanel.EntryId), true);
                yield return new WaitForSecondsRealtime(0.3f);
                Assert.IsTrue(Feed.IsOpen);
                Assert.AreEqual("Waited too long at " + lift.Name, Feed.SummaryTexts[0]);
                Assert.AreEqual("34 visitors · avg 17 min", Feed.DetailText(0));
                Assert.GreaterOrEqual(Feed.ShowMeButton(0).worldBound.height, 44f);
                Assert.GreaterOrEqual(Feed.CloseButton.worldBound.height, 44f);
                Click(Feed.ShowMeButton(0), true);
                Assert.AreEqual(lift.Entrance, recorder.Focused.Value, "the lift's base station");
            }
            finally
            {
                CameraControls.Current = real;
            }
        }

        [UnityTest]
        public IEnumerator TheFeed_SaysNothingYet_ClosesWithTheButton_AndEscape()
        {
            yield return NewGame();
            Click(Menu.Pill, false);
            yield return new WaitForSecondsRealtime(0.3f);
            Click(Menu.EntryButton(VisitorFeedPanel.EntryId), false);
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.IsTrue(Feed.IsOpen);
            Assert.AreEqual(VisitorFeedPanel.EmptyText, Feed.EmptyLabel.text);
            Assert.IsTrue(IsShown(Feed.EmptyLabel));
            Assert.AreEqual(0, Feed.RowCount);
            Click(Feed.CloseButton, false);
            yield return null;
            Assert.IsFalse(Feed.IsOpen);

            Feed.Open();
            yield return null;
            using (var evt = NavigationCancelEvent.GetPooled())
            {
                Feed.Panel.SendEvent(evt);
            }

            yield return null;
            Assert.IsFalse(Feed.IsOpen, "Escape closes it");
        }

        [UnityTest]
        public IEnumerator TheFollowChip_DoesNotOverlapTheTopHud_At1280x720And1440x1080()
        {
            yield return NewGame();
            var session = GameUi.Game;
            var group = session.Visitors.Registry.AddGroup(new VisitorGroup { Kind = VisitorKind.DayVisitor, HomeKind = VisitorHomeKind.ParkingLot, HomeId = 1, StayDays = 1 });
            var visitor = session.Visitors.Registry.AddMember(group, new Visitor { Sex = Mogul.Simulation.Visitors.Appearance.VisitorSex.Female, AppearanceSeed = 77, Position = new float2(10f, 10f) });
            foreach (var size in new[] { new Vector2Int(1280, 720), new Vector2Int(1440, 1080) })
            {
                UseClearedScreenSize(size.x, size.y);
                yield return Frames(3);
                GameUi.Follow.Camera = new FakeCamera();
                Assert.IsTrue(GameUi.Follow.Start(visitor.Id));
                yield return Frames(3);
                GameUi.Follow.Layout();
                yield return Frames(2);
                var chip = GameUi.Follow.Chip.worldBound;
                Assert.Greater(chip.width, 0f);
                AssertNoOverlap(chip, GameUi.Root.Q("hud-top-area").worldBound, "the chip and the top HUD row at " + size);
                Assert.GreaterOrEqual(GameUi.Follow.StopButton.worldBound.height + 0.5f, 44f);
                GameUi.Follow.Stop();
            }
        }

        [UnityTest]
        public IEnumerator SelectingAVisitor_OpensThePanel_FollowShowsTheChip_AndClosingThePanelKeepsFollowing()
        {
            yield return NewGame();
            Debug.Log("VDJX step 1");
            var session = GameUi.Game;
            var group = session.Visitors.Registry.AddGroup(new VisitorGroup { Kind = VisitorKind.DayVisitor, HomeKind = VisitorHomeKind.ParkingLot, HomeId = 1, StayDays = 1 });
            var visitor = session.Visitors.Registry.AddMember(group, new Visitor { Sex = Mogul.Simulation.Visitors.Appearance.VisitorSex.Male, AppearanceSeed = 99, Position = new float2(20f, 20f) });
            var camera = new FakeCamera();
            GameUi.Follow.Camera = camera;
            Assert.IsTrue(WorldSelectionHub.Select(new SelectionTarget(SelectionKind.Visitor, visitor.Id)));
            yield return Frames(2);
            Debug.Log("VDJX step 2");
            Assert.IsTrue(GameUi.Details.IsOpen);
            Assert.AreEqual(visitor.Name, GameUi.Details.Title.text);
            var content = (VisitorDetailsContent)GameUi.Details.Content;
            Click(content.FollowButton, true);
            yield return Frames(2);
            Debug.Log("VDJX step 3");
            Assert.IsTrue(GameUi.Follow.IsFollowing);
            Assert.AreEqual("Following " + visitor.Name, GameUi.Follow.ChipText);
            Click(GameUi.Details.CloseButton, true);
            yield return Frames(2);
            Debug.Log("VDJX step 4");
            Assert.IsFalse(GameUi.Details.IsOpen);
            Assert.IsTrue(GameUi.Follow.IsFollowing, "closing the panel keeps following");
            Click(GameUi.Follow.StopButton, true);
            yield return Frames(2);
            Debug.Log("VDJX step 5");
            Assert.IsFalse(GameUi.Follow.IsFollowing);
            Assert.IsFalse(camera.IsFollowing);
        }
    }
}
