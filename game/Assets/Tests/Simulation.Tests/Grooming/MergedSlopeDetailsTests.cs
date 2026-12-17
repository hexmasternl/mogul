using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Session;
using Mogul.Simulation.Slopes;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Tests.Slopes;
using Mogul.UI.Details;
using NUnit.Framework;
using Unity.Mathematics;
using static Mogul.Tests.Grooming.GroomingTestWorld;

namespace Mogul.Tests.Grooming
{
    /// <summary>slope-details "Merged slope" and "Host slope" in the slope details panel (game-play-slope-merging task 3.2).</summary>
    public sealed class MergedSlopeDetailsTests
    {
        /// <summary>Host slope 1 down x = 600 (blue above z 750, red below) with slopes merged 200 m along from (500, 1000) and (700, 1000).</summary>
        private static GameSession HostWithTwo(out Slope host, out Slope five, out Slope six)
        {
            var field = SlopeJunctionColourTests.TwoPitches(750f, 16f, 24f);
            var session = GameSession.FromMap(field, new MapCover());
            session.Calendar.Set(At(12, 1, 10));
            var network = session.SlopeNetwork;
            var top = network.AddZone(SlopeJunctionTests.HostTop, 60f);
            var bottom = network.AddZone(SlopeJunctionTests.HostBottom, 60f);
            host = new Slope(network.NextSlopeId, top.Id, bottom.Id, new[] { top.Centre, bottom.Centre }, 30f, field);
            network.AddSlope(host);
            five = SlopeJunctionTests.Merge(network, field, host, new float2(500f, 1000f), 200f);
            var junction = network.FindZone(five.EndZoneId);
            var start = network.AddZone(new float2(700f, 1000f), 60f);
            six = new Slope(network.NextSlopeId, start.Id, junction.Id, new[] { start.Centre, junction.Centre }, 30f, field);
            network.AddSlope(six);
            return session;
        }

        [Test]
        public void MergedSlope_ShowsTheRaisedColourAndWhatItJoins()
        {
            var session = HostWithTwo(out var host, out var five, out _);
            Assert.That(five.SteepnessColour, Is.EqualTo(PisteColour.Blue));

            var panel = new SlopeDetailsContent(() => session, five.Id);
            panel.Refresh();

            Assert.That(panel.ColourLabel.text, Is.EqualTo($"Red (joins Slope {host.Id}; blue on its own)"));
            Assert.That(panel.JunctionShown, Is.True);
            Assert.That(panel.JunctionLabel.text, Is.EqualTo("Joins Slope " + host.Id));
        }

        [Test]
        public void HostSlope_ListsTheSlopesMergedIntoIt()
        {
            var session = HostWithTwo(out var host, out var five, out var six);

            var panel = new SlopeDetailsContent(() => session, host.Id);
            panel.Refresh();

            Assert.That(panel.JunctionLabel.text, Is.EqualTo($"Joined by Slope {five.Id}, Slope {six.Id}"));
            Assert.That(panel.ColourLabel.text, Is.EqualTo("Red"), "the host's own colour, unchanged");
        }

        [Test]
        public void AnOrdinarySlope_HasNoJunctionRow_AndAMoguledRaisedSlopeSaysBoth()
        {
            var session = Session(At(12, 1, 10));
            var plain = BuildSlope(session);
            var panel = new SlopeDetailsContent(() => session, plain.Id);
            panel.Refresh();
            Assert.That(panel.JunctionShown, Is.False);

            Assert.That(SlopeDetailsContent.ColourText(PisteColour.Red, 1, 3, PisteColour.Blue),
                Is.EqualTo("Red (joins Slope 3; blue on its own), currently skis as black"));
            Assert.That(SlopeDetailsContent.ColourText(PisteColour.Red, 0, 3, PisteColour.Red), Is.EqualTo("Red"), "not raised: just its colour");
        }
    }
}
