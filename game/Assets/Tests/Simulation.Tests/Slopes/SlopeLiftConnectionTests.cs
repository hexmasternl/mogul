using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Session;
using Mogul.Simulation.Slopes;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Tests.Terrain;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Slopes
{
    /// <summary>Lift exits and entrances connect slope zones (game-play-slope-creator task 2.2).</summary>
    public sealed class SlopeLiftConnectionTests
    {
        internal static readonly float2 TBarBase = new float2(600f, 300f);
        internal static readonly float2 TBarTop = new float2(600f, 700f);

        internal static GameSession SessionWithTBar(out int liftId)
        {
            var session = GameSession.FromMap(FlattenCheckTests.Slope(15f), new MapCover());
            session.DebugInvent(Mogul.Simulation.Research.ResearchCatalogue.TBarLiftId); // the T-bar needs research (game-play-research-panel)
            var result = new BuildTowLiftCommand(TowLiftCatalogue.TBarId, TBarBase, TBarTop).Execute(session);
            Assert.That(result.Built, Is.True, string.Join(", ", result.Plan.Issues));
            liftId = result.Lift.Id;
            return session;
        }

        [Test]
        public void ExitLiesPastTheTopAndEntranceBehindTheBase()
        {
            var ends = LiftEnds.FromLine(3, "T-bar 1", TBarBase, TBarTop);
            Assert.That(ends.Exit.y, Is.EqualTo(TBarTop.y + LiftEnds.ExitBeyondTop).Within(1e-3f));
            Assert.That(ends.Entrance.y, Is.EqualTo(TBarBase.y - LiftEnds.EntranceBehindBase).Within(1e-3f));
            Assert.That(ends.Exit.x, Is.EqualTo(600f).Within(1e-3f));
        }

        [Test]
        public void LiftsAreNamedByTypeAndNumber()
        {
            var session = SessionWithTBar(out var id);
            var ends = session.LiftEnds();
            Assert.That(ends.Count, Is.EqualTo(1));
            Assert.That(ends[0].LiftId, Is.EqualTo(id));
            Assert.That(ends[0].Name, Is.EqualTo("T-bar 1"));
        }

        [Test]
        public void ZonesBuiltAfterTheLiftConnectWhenConnected()
        {
            var session = SessionWithTBar(out var id);
            var top = session.SlopeNetwork.AddZone(TBarTop + new float2(0f, 20f), 60f);
            var bottom = session.SlopeNetwork.AddZone(TBarBase + new float2(15f, -20f), 60f);
            session.ConnectSlopeZones();
            Assert.That(top.ExitLifts, Is.EqualTo(new[] { id }));
            Assert.That(top.EntranceLifts, Is.Empty);
            Assert.That(bottom.EntranceLifts, Is.EqualTo(new[] { id }));
        }

        [Test]
        public void LiftBuiltAfterTheSlopeConnects()
        {
            var session = GameSession.FromMap(FlattenCheckTests.Slope(15f), new MapCover());
            var bottom = session.SlopeNetwork.AddZone(TBarBase + new float2(0f, -15f), 60f);
            session.ConnectSlopeZones();
            Assert.That(bottom.EntranceLifts, Is.Empty);

            session.DebugInvent(Mogul.Simulation.Research.ResearchCatalogue.TBarLiftId); // the T-bar needs research (game-play-research-panel)
            var result = new BuildTowLiftCommand(TowLiftCatalogue.TBarId, TBarBase, TBarTop).Execute(session);
            Assert.That(result.Built, Is.True);
            Assert.That(bottom.EntranceLifts, Is.EqualTo(new[] { result.Lift.Id }), "Building a lift reconnects the zones.");
        }
    }
}
