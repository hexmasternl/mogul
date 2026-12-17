using System.Linq;
using Mogul.Simulation.Session;
using Mogul.Simulation.Slopes;
using Mogul.Tools.Terrain;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Slopes
{
    /// <summary>The merge edit in Draw slope: cut, junction zone and Undo (game-play-slope-merging task 2.2).</summary>
    public sealed class SlopeMergeEditTests
    {
        /// <summary>
        /// Draws a slope from <paramref name="start"/> to the host's end zone and bends its line through
        /// <paramref name="bend"/>, so that it runs into the host's strip around z 715.
        /// </summary>
        internal static DrawSlopeOption Drawn(GameSession session, float2 start, float2 bend)
        {
            var option = new DrawSlopeOption(() => session, null, null, null, null);
            option.Tap(start, 4f);
            option.Tap(new float2(600f, 400f), 4f);
            Assert.That(option.Step, Is.EqualTo(3));
            var middle = option.Plan.Profile.PointAt(option.Plan.Length * 0.5f);
            Assert.That(option.TryGrab(middle, 6f), Is.True);
            option.Drag(bend);
            option.Release(bend);
            Assert.That(option.Bends.Count, Is.EqualTo(1));
            return option;
        }

        [Test]
        public void CutAtTheMergePoint_EndsInAJunctionZoneOnTheHost()
        {
            var session = SlopeMergeTests.WithHost(out var host);
            var option = Drawn(session, new float2(300f, 1000f), new float2(600f, 700f));
            var before = option.Estimate;
            var candidate = option.MergeCandidate;
            Assert.That(candidate, Is.Not.Null);
            Assert.That(candidate.Host, Is.SameAs(host));

            Assert.That(option.Merge(), Is.True);

            Assert.That(option.EndZone.IsJunction, Is.True);
            Assert.That(option.EndZone.HostSlopeId, Is.EqualTo(host.Id));
            Assert.That(option.EndZone.Diameter, Is.EqualTo(40f));
            Assert.That(option.EndZone.Centre.x, Is.EqualTo(600f).Within(0.5f), "On the host's centre line.");
            Assert.That(option.Bends, Is.Empty, "The bend point below the merge point is dropped.");
            Assert.That(option.JoinsSlopeId, Is.EqualTo(host.Id));
            Assert.That(option.Estimate.Plan.Length, Is.LessThan(before.Plan.Length));
            Assert.That(option.MergeCandidate, Is.Null, "A merged slope offers no further merge.");

            option.SelectZone(2);
            Assert.That(option.SelectedZoneEditable, Is.False, "The junction zone is shared: not movable or resizable.");

            Assert.That(option.Confirm(), Is.True);
            var built = option.LastResult.Slope;
            var zone = session.SlopeNetwork.FindZone(built.EndZoneId);
            Assert.That(zone.IsJunction, Is.True);
            Assert.That(zone.HostSlopeId, Is.EqualTo(host.Id));
            Assert.That(zone.HostDistance, Is.EqualTo(candidate.HostDistance).Within(0.01f));
            Assert.That(math.distance(zone.Centre, candidate.JunctionCentre), Is.LessThan(0.01f));
        }

        [Test]
        public void SecondSlopeMergesAtTheSamePlace_JoinsTheJunctionZone()
        {
            var session = SlopeMergeTests.WithHost(out var host);
            var first = Drawn(session, new float2(300f, 1000f), new float2(600f, 700f));
            Assert.That(first.Merge(), Is.True);
            Assert.That(first.Confirm(), Is.True);
            var slope5 = first.LastResult.Slope;

            var second = Drawn(session, new float2(900f, 1000f), new float2(600f, 700f));
            var candidate = second.MergeCandidate;
            Assert.That(candidate, Is.Not.Null);
            Assert.That(candidate.JunctionZoneId, Is.EqualTo(slope5.EndZoneId));
            Assert.That(second.Merge(), Is.True);
            Assert.That(second.Confirm(), Is.True);

            Assert.That(second.LastResult.Slope.EndZoneId, Is.EqualTo(slope5.EndZoneId));
            Assert.That(session.SlopeNetwork.JunctionZonesOn(host.Id).Count, Is.EqualTo(1));
            Assert.That(session.SlopeNetwork.SlopesMergedInto(host.Id).Count, Is.EqualTo(2));
        }

        [Test]
        public void UndoAMerge_RunsToTheSharedEndZoneAgain()
        {
            var session = SlopeMergeTests.WithHost(out var host);
            var option = Drawn(session, new float2(300f, 1000f), new float2(600f, 700f));
            var bends = option.Bends.ToArray();
            var end = option.EndZone;
            var price = option.Estimate.Quote.TotalTaler;

            Assert.That(option.Merge(), Is.True);
            Assert.That(option.CanUndo, Is.True);
            option.Undo();

            Assert.That(option.Bends, Is.EqualTo(bends));
            Assert.That(option.EndZone.ZoneId, Is.EqualTo(end.ZoneId));
            Assert.That(option.EndZone.IsJunction, Is.False);
            Assert.That(option.Estimate.Quote.TotalTaler, Is.EqualTo(price));
            Assert.That(option.MergeCandidate, Is.Not.Null);
        }
    }
}
