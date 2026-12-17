using System.Linq;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Grooming;
using Mogul.Simulation.Session;
using Mogul.Simulation.Slopes;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Tests.Slopes;
using NUnit.Framework;
using Unity.Mathematics;
using static Mogul.Tests.Grooming.GroomingTestWorld;

namespace Mogul.Tests.Grooming
{
    /// <summary>Current colour and grooming candidates of merged slopes (game-play-slope-merging task 1.3).</summary>
    public sealed class MergedSlopeGroomingTests
    {
        /// <summary>A session with a host slope down x = 600 and a slope from (500, 1000) merged into it <paramref name="runDistance"/> m along.</summary>
        private static GameSession Merged(float breakZ, float above, float below, float runDistance, out Slope host, out Slope merged)
        {
            var field = SlopeJunctionColourTests.TwoPitches(breakZ, above, below);
            var session = GameSession.FromMap(field, new MapCover());
            session.InPlayArea = _ => true;
            session.Calendar.Set(At(12, 1, 10));
            var network = session.SlopeNetwork;
            var top = network.AddZone(SlopeJunctionTests.HostTop, 60f);
            var bottom = network.AddZone(SlopeJunctionTests.HostBottom, 60f);
            host = new Slope(network.NextSlopeId, top.Id, bottom.Id, new[] { top.Centre, bottom.Centre }, 30f, field);
            host.RecordBuiltOn(Day(12, 1));
            network.AddSlope(host);
            merged = SlopeJunctionTests.Merge(network, field, host, new float2(500f, 1000f), runDistance);
            merged.RecordBuiltOn(Day(12, 1));
            return session;
        }

        [Test]
        public void RaisedMergedSlopeWithMoguls_SkisOneColourHarderThanItsRaisedColour()
        {
            // Blue above z = 750, red below; the junction lies at z = 770.
            var session = Merged(750f, 16f, 24f, 200f, out _, out var merged);
            session.Grooming.Of(merged.Id).GroomingOn = false;
            session.Calendar.Set(At(12, 6, 8));
            Assert.That(session.Grooming.MogulLevel(merged.Id), Is.EqualTo(1));

            Assert.That(merged.SteepnessColour, Is.EqualTo(PisteColour.Blue));
            Assert.That(merged.Colour, Is.EqualTo(PisteColour.Red));
            Assert.That(session.Grooming.CurrentColour(merged), Is.EqualTo(PisteColour.Black));
        }

        [Test]
        public void TwoSlopesInTheGroomingRun_AreSeparateCandidatesWithTheirOwnArea()
        {
            var session = Merged(750f, 16f, 24f, 200f, out var host, out var merged);

            var candidates = session.Grooming.Candidates();

            Assert.That(candidates.Select(c => c.SlopeId), Is.EquivalentTo(new[] { host.Id, merged.Id }));
            var mergedCandidate = candidates.Single(c => c.SlopeId == merged.Id);
            var hostCandidate = candidates.Single(c => c.SlopeId == host.Id);
            Assert.That(mergedCandidate.AreaHectares, Is.EqualTo(merged.Length * merged.Width / 10_000.0).Within(1e-6));
            Assert.That(hostCandidate.AreaHectares, Is.EqualTo(host.Length * host.Width / 10_000.0).Within(1e-6), "The host keeps its full area.");
        }

        [Test]
        public void GroomerKind_FollowsTheSteepnessColour()
        {
            // Red (24°) above z = 750, black (32°) below: the merged slope skis as black but is red by its own steepness.
            var session = Merged(750f, 24f, 32f, 200f, out var host, out var merged);
            Assert.That(merged.Colour, Is.EqualTo(PisteColour.Black));
            Assert.That(merged.SteepnessColour, Is.EqualTo(PisteColour.Red));

            var candidate = session.Grooming.Candidates().Single(c => c.SlopeId == merged.Id);

            Assert.That(candidate.Colour, Is.EqualTo(PisteColour.Red));
            Assert.That(GroomerKinds.CanGroom(GroomerKind.Standard, candidate.Colour), Is.True, "A standard groomer can still groom it.");
            Assert.That(GroomerKinds.CanGroom(GroomerKind.Standard, session.Grooming.Candidates().Single(c => c.SlopeId == host.Id).Colour), Is.False);
        }
    }
}
