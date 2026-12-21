using Mogul.Presentation.Slopes;
using Mogul.Simulation.Economy.ResortValue;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace Mogul.Tests.Slopes
{
    /// <summary>Markers of a merged slope show its network colour (game-play-slope-merging task 2.5).</summary>
    public sealed class MergedSlopeMarkerTests
    {
        [Test]
        public void MergedSlopeMarkers_ShowTheRaisedColour_AndFollowChanges()
        {
            // Blue above z = 750, red below: the slope merged at z 770 is raised to red.
            var field = SlopeJunctionColourTests.TwoPitches(750f, 16f, 24f);
            var network = SlopeJunctionTests.Host(field, out var host);
            var merged = SlopeJunctionTests.Merge(network, field, host, new float2(500f, 1000f), 200f);
            var parent = new GameObject("markers test");
            try
            {
                var view = SlopeMarkerView.Create(parent.transform);
                view.Set(merged, null, Mogul.Simulation.Terrain.MapProfile.Base);
                Assert.That(view.ColourShown(merged.Id), Is.EqualTo(PisteColour.Red));

                // A slope outside the network keeps its steepness colour; Recolour follows it.
                var loose = new Mogul.Simulation.Slopes.Slope(merged.Id, merged.StartZoneId, merged.EndZoneId, merged.ControlPoints, merged.Width, field);
                view.Recolour(loose);
                Assert.That(view.ColourShown(merged.Id), Is.EqualTo(PisteColour.Blue));
            }
            finally
            {
                Object.DestroyImmediate(parent);
            }
        }
    }
}
