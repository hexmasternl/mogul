using Mogul.Simulation.Lifts;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Lifts.Detachable;
using Mogul.Simulation.Session;
using Mogul.Simulation.Slopes;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Tests.Terrain;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Slopes
{
    /// <summary>
    /// Aerial lifts respect built slopes (game-play-piste-lift-connections task 5.2): stations and towers keep 5 m from
    /// a slope's middle section, the cable may pass over it, and zones and end sections are free. One slope from
    /// (600, 1000) to (600, 400) with 60 m zones: middle section from z 920 down to z 480, strip edges at x 585 and 615.
    /// </summary>
    public sealed class LiftSlopeClearanceTests
    {
        private static GameSession WithSlope()
        {
            var session = GameSession.FromMap(FlattenCheckTests.Slope(15f), new MapCover());
            SlopeOccupancyTests.AddSlope(session, new float2(600f, 1000f), new float2(600f, 400f));
            return session;
        }

        private static readonly ChairTower[] TowerOnTheSlope = { new ChairTower(150f, 10) };

        [Test]
        public void ChairliftTowerOnTheMiddleIsRefused_BaseStationInTheEndZoneIsNot()
        {
            var session = WithSlope();
            var across = new ChairLiftLine(ChairLiftCatalogue.DoubleId, new float2(450f, 700f), new float2(750f, 700f), TowerOnTheSlope);
            Assert.That(session.CableLiftSlopeBreach(across), Is.Not.Null, "a tower in the middle of the slope");

            var fromTheEnd = new ChairLiftLine(ChairLiftCatalogue.DoubleId, new float2(600f, 405f), new float2(900f, 405f), new ChairTower[0]);
            Assert.That(session.CableLiftSlopeBreach(fromTheEnd), Is.Null, "a base station in the end zone");

            var over = new ChairLiftLine(ChairLiftCatalogue.DoubleId, new float2(450f, 700f), new float2(750f, 700f), new ChairTower[0]);
            Assert.That(session.CableLiftSlopeBreach(over), Is.Null, "the cable alone may pass over the slope");
        }

        [Test]
        public void DetachableTowerOnTheMiddleIsRefused_BaseStationInTheEndZoneIsNot()
        {
            var session = WithSlope();
            var across = new DetachableLiftLine(DetachableLiftCatalogue.QuadId, new float2(450f, 700f), new float2(750f, 700f),
                new[] { new ChairTower(150f, DetachableLiftCatalogue.MinTowerHeight) });
            Assert.That(session.CableLiftSlopeBreach(across), Is.Not.Null);

            var fromTheEnd = new DetachableLiftLine(DetachableLiftCatalogue.QuadId, new float2(600f, 405f), new float2(900f, 405f), new ChairTower[0]);
            Assert.That(session.CableLiftSlopeBreach(fromTheEnd), Is.Null);
        }

        [Test]
        public void GondolaSiteRefusesATowerOnTheMiddle_ButNotAStationInTheEndZone()
        {
            var site = WithSlope().GondolaSite();
            Assert.That(site.OnSlope(new OrientedRect(new float2(600f, 700f), new float2(1f, 0f), 2f, 2f)), Is.True, "a tower on the middle section");
            Assert.That(site.OnSlope(new OrientedRect(new float2(618f, 700f), new float2(1f, 0f), 2f, 2f)), Is.True, "1 m beside the strip is within 5 m");
            Assert.That(site.OnSlope(new OrientedRect(new float2(630f, 700f), new float2(1f, 0f), 2f, 2f)), Is.False, "13 m beside the strip is fine");
            Assert.That(site.OnSlope(new OrientedRect(new float2(600f, 405f), new float2(0f, 1f), 12f, 8f)), Is.False, "a station in the end zone");
        }

        [Test]
        public void CableCarSiteRefusesATowerOnTheMiddle_ButNotAStationInTheEndZone()
        {
            var site = WithSlope().CableCarSite();
            Assert.That(site.OnSlope(new OrientedRect(new float2(600f, 700f), new float2(1f, 0f), 3f, 3f)), Is.True, "a tower on the middle section");
            Assert.That(site.OnSlope(new OrientedRect(new float2(600f, 405f), new float2(0f, 1f), 15f, 10f)), Is.False, "a base station in the end zone");
        }
    }
}
