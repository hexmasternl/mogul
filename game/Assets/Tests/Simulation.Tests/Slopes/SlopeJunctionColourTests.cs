using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Slopes;
using Mogul.Simulation.Terrain;
using Mogul.Tests.Terrain;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Slopes
{
    /// <summary>Steepness colour, way-on colour and the raised colour of merged slopes (game-play-slope-merging task 1.2).</summary>
    public sealed class SlopeJunctionColourTests
    {
        /// <summary>
        /// A 1,200 m field rising along +Z: <paramref name="above"/> degrees north of <paramref name="breakZ"/>,
        /// <paramref name="below"/> degrees south of it.
        /// </summary>
        internal static HeightField TwoPitches(float breakZ, float above, float below) =>
            TerrainFlattenTests.Field((x, z) => 1400f + (z - breakZ) * math.tan(math.radians(z >= breakZ ? above : below)), 601, 2f);

        [Test]
        public void SteepPitchAboveTheJunction_DoesNotCountForTheWayOn()
        {
            // Junction 250 m along the run lies at z = 720; red only above z = 750.
            var field = TwoPitches(750f, 24f, 16f);
            var network = SlopeJunctionTests.Host(field, out var host);
            Assert.That(host.Colour, Is.EqualTo(PisteColour.Red));

            Assert.That(network.WayOnColour(host, 250f), Is.EqualTo(PisteColour.Blue));
        }

        [Test]
        public void ChainedJunctions_FollowTheHostsOwnWayOn()
        {
            // Blue (18°) above z = 550, red (24°) below.
            var field = TwoPitches(550f, 18f, 24f);
            var network = SlopeJunctionTests.Host(field, out var slope2);
            var slope3 = SlopeJunctionTests.Merge(network, field, slope2, new float2(300f, 1000f), 300f);
            var slope5 = SlopeJunctionTests.Merge(network, field, slope3, new float2(100f, 1100f), 100f);
            Assert.That(slope3.SteepnessColour, Is.EqualTo(PisteColour.Blue));

            Assert.That(network.WayOnFrom(slope5.EndZoneId, out var host, out var distance), Is.True);
            Assert.That(host, Is.SameAs(slope3));
            Assert.That(network.WayOnColour(host, distance), Is.EqualTo(PisteColour.Red), "Slope 3 is blue below the junction, slope 2 red below slope 3's.");
            Assert.That(slope5.Colour, Is.EqualTo(PisteColour.Red));
        }

        [Test]
        public void RedIntoBlue_StaysRedAndTheHostIsUnchanged()
        {
            // Red (24°) above z = 700, blue (16°) below; the junction lies at z = 570.
            var field = TwoPitches(700f, 24f, 16f);
            var network = SlopeJunctionTests.Host(field, out var host);
            var hostBefore = host.Colour;
            var merged = SlopeJunctionTests.Merge(network, field, host, new float2(500f, 1000f), 400f);

            Assert.That(network.WayOnColour(host, 400f), Is.EqualTo(PisteColour.Blue));
            Assert.That(merged.SteepnessColour, Is.EqualTo(PisteColour.Red));
            Assert.That(merged.Colour, Is.EqualTo(PisteColour.Red));
            Assert.That(network.IsRaised(merged), Is.False);
            Assert.That(host.Colour, Is.EqualTo(hostBefore));
            Assert.That(host.Colour, Is.EqualTo(host.SteepnessColour));
        }

        [Test]
        public void BlueIntoRed_IsRaisedToRed()
        {
            // Blue (16°) above z = 750, red (24°) below; the junction lies at z = 770.
            var field = TwoPitches(750f, 16f, 24f);
            var network = SlopeJunctionTests.Host(field, out var host);
            var merged = SlopeJunctionTests.Merge(network, field, host, new float2(500f, 1000f), 200f);

            Assert.That(merged.SteepnessColour, Is.EqualTo(PisteColour.Blue), "slope-network Merged slope raised: its steepness colour is blue");
            Assert.That(merged.Colour, Is.EqualTo(PisteColour.Red), "... and its colour is red");
            Assert.That(network.IsRaised(merged), Is.True);
            Assert.That(host.Colour, Is.EqualTo(PisteColour.Red));
        }

        [Test]
        public void ColourIsRecomputedWhenTheNetworkChanges()
        {
            var field = TwoPitches(750f, 16f, 24f);
            var network = SlopeJunctionTests.Host(field, out var host);
            var merged = SlopeJunctionTests.Merge(network, field, host, new float2(500f, 1000f), 200f);
            Assert.That(merged.Colour, Is.EqualTo(PisteColour.Red));

            // A slope outside any network keeps its steepness colour.
            var loose = new Slope(99, merged.StartZoneId, merged.EndZoneId, merged.ControlPoints, merged.Width, field);
            Assert.That(loose.Colour, Is.EqualTo(PisteColour.Blue));
        }
    }
}
