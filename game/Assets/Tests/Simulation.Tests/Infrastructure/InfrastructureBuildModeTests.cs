using System.Linq;
using Mogul.Simulation.Infrastructure;
using Mogul.Simulation.Session;
using Mogul.Tools.Services;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.Tests.Infrastructure
{
    /// <summary>The Road, Bus stop and Shuttle line cards and their placement (game-play-parking-roads-shuttle 6.2, 6.3).</summary>
    public sealed class InfrastructureBuildModeTests
    {
        private GameObject _host;

        [TearDown]
        public void TearDown()
        {
            if (_host != null)
            {
                Object.DestroyImmediate(_host);
            }
        }

        private InfrastructureBuildMode Mode(GameSession session, string key)
        {
            _host = new GameObject("infrastructure test");
            var tool = _host.AddComponent<ServiceBuildTool>();
            tool.StepBarAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/Mogul/UI/Build/BuildStepBar.uxml");
            var mode = _host.AddComponent<InfrastructureBuildMode>();
            mode.SessionOverride = session;
            mode.BeginPlacement(tool, key, null);
            return mode;
        }

        [Test]
        public void TheCards_LockTheShuttleUntilResearched()
        {
            var session = RoadTests.Session();
            _host = new GameObject("cards");
            var mode = _host.AddComponent<InfrastructureBuildMode>();
            mode.SessionOverride = session;
            var cards = mode.Cards.ToList();
            Assert.AreEqual(3, cards.Count);
            Assert.IsFalse(cards[0].IsLocked, "roads are in the start set");
            Assert.AreEqual(InfrastructureBuildMode.NeedsShuttleResearch, cards[1].LockedCaption);
            Assert.AreEqual(InfrastructureBuildMode.NeedsShuttleResearch, cards[2].LockedCaption);
            Assert.IsTrue(session.Research.Invent(InfrastructureItems.ShuttleResearchId));
            Assert.IsTrue(mode.Cards.All(c => !c.IsLocked));
        }

        [Test]
        public void ARoad_IsDrawnUndoneAndConfirmed()
        {
            var session = RoadTests.Session();
            var mode = Mode(session, InfrastructureBuildMode.RoadKey);
            mode.TapMap(new float2(305f, 100f)); // snaps onto the valley road at x = 300
            Assert.AreEqual(1, mode.Points.Count);
            Assert.AreEqual(300f, mode.Points[0].x, 0.01f);
            Assert.IsNull(mode.Plan);
            Assert.IsFalse(mode.StepBar.IsValid);

            mode.TapMap(new float2(400f, 100f));
            Assert.IsNotNull(mode.Plan);
            Assert.IsTrue(mode.Plan.IsValid, RoadIssueText.Format(mode.Plan.FirstIssue));
            Assert.AreEqual(100f, mode.Plan.LengthM, 0.5f);
            StringAssert.Contains("100 m", mode.StepBar.Figures);
            Assert.AreEqual(session.QuoteRoad(mode.Plan.LengthM).TotalTaler, mode.StepBar.Quote.TotalTaler);
            Assert.Greater(mode.PreviewShapes, 1, "the start and the segment are drawn");

            mode.TapMap(new float2(400f, 200f));
            Assert.AreEqual(3, mode.Points.Count);
            mode.Undo();
            Assert.AreEqual(2, mode.Points.Count, "Undo last point");

            var balance = session.BalanceTaler;
            mode.Confirm();
            Assert.IsNotNull(mode.BuiltRoad, "Confirm builds the road");
            Assert.AreEqual(2, session.Roads.Roads.Count);
            Assert.Less(session.BalanceTaler, balance, "the road is paid for");
            mode.EndPlacement();
            Assert.AreEqual(0, mode.PreviewShapes, "nothing of the preview is left");
        }

        [Test]
        public void ARoad_OffTheRoadNetwork_CannotStart()
        {
            var session = RoadTests.Session();
            var mode = Mode(session, InfrastructureBuildMode.RoadKey);
            mode.TapMap(new float2(450f, 100f));
            mode.TapMap(new float2(500f, 100f));
            Assert.IsFalse(mode.Plan.IsValid);
            Assert.AreEqual(RoadIssueText.Format(RoadIssue.StartOffRoad), mode.StepBar.Reason);
            var balance = session.BalanceTaler;
            mode.Confirm();
            Assert.IsNull(mode.BuiltRoad);
            Assert.AreEqual(balance, session.BalanceTaler);
            mode.EndPlacement();
            Assert.AreEqual(1, session.Roads.Roads.Count, "Cancel leaves no road");
        }

        [Test]
        public void ABusStop_SnapsBesideTheRoad_AndIsPlaced()
        {
            var session = ShuttleTests.Unlocked();
            var mode = Mode(session, InfrastructureBuildMode.BusStopKey);
            mode.TapMap(new float2(450f, 100f));
            Assert.IsFalse(mode.StopPlan.IsValid, "too far from a road");
            Assert.AreEqual(BusStopIssueText.Format(BusStopIssue.NotByRoad), mode.StepBar.Reason);
            mode.TapMap(new float2(309f, 100f));
            Assert.IsTrue(mode.StopPlan.IsValid, mode.StopPlan.Issue.ToString());
            Assert.Greater(mode.StopPlan.Centre.x, 300f, "beside the road on the tapped side");
            mode.Confirm();
            Assert.IsNotNull(mode.BuiltStop);
            Assert.AreEqual(1, session.Shuttle.Stops.Count);
        }

        [Test]
        public void AShuttleLine_IsPickedStopByStop()
        {
            var (session, a, b) = ShuttleTests.TwoStops();
            var mode = Mode(session, InfrastructureBuildMode.ShuttleLineKey);
            Assert.AreEqual(InfrastructureBuildMode.AddStopText, mode.LineIssue);
            Assert.IsTrue(mode.PickStopNear(a.Centre + new float2(3f, 0f)));
            Assert.IsFalse(mode.PickStop(a.Id), "a stop is picked once");
            Assert.AreEqual(1, mode.LineStops.Count);
            mode.Undo();
            Assert.AreEqual(0, mode.LineStops.Count, "Undo last stop");
            mode.TapMap(a.Centre);
            mode.TapMap(b.Centre);
            Assert.IsNull(mode.LineIssue, mode.LineIssue);
            Assert.AreEqual(session.QuoteBus().TotalTaler, mode.StepBar.Quote.TotalTaler, "one bus comes with the line");
            mode.Confirm();
            Assert.IsNotNull(mode.BuiltLine);
            Assert.AreEqual(1, session.Shuttle.Lines.Count);
            Assert.AreEqual(1, session.Shuttle.Lines[0].Buses.Count);
        }
    }
}
