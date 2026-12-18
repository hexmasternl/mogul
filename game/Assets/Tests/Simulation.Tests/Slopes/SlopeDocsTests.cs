using System.IO;
using NUnit.Framework;

namespace Mogul.Tests.Slopes
{
    /// <summary>docs/slopes.md describes zones as piste, sections and clearance (game-play-piste-lift-connections task 4.3).</summary>
    public sealed class SlopeDocsTests
    {
        private static string Doc() => File.ReadAllText(Path.Combine(ProjectPaths.Repository, "docs", "slopes.md"));

        [Test]
        public void TheOutlineIsNoLongerSaidToAvoidLiftStationsTowersAndTowTracks()
        {
            var doc = Doc();
            StringAssert.DoesNotContain("may not cross a building, a lift station or tower, a tow track", doc);
            StringAssert.Contains("The slope comes too close to a tow lift.", doc);
            StringAssert.Contains("The slope comes too close to a lift station or tower.", doc);
        }

        [Test]
        public void ZonesSectionsAndZoneEditingAreDescribed()
        {
            var doc = Doc();
            StringAssert.Contains("### Zones are piste", doc);
            StringAssert.Contains("**official start point**", doc);
            StringAssert.Contains("**end sections**", doc);
            StringAssert.Contains("**10 m**", doc);
            StringAssert.Contains("**5 m**", doc);
            StringAssert.Contains("A slope is in the way.", doc);
            StringAssert.Contains("**Editing placed zones.**", doc);
            StringAssert.Contains("Lift crossing allowed", doc);
        }

        /// <summary>game-play-slope-snow-markers task 1.4.</summary>
        [Test]
        public void BuiltSlopesAreDescribedAsTerrainSnow_NotWhite()
        {
            var doc = Doc();
            StringAssert.Contains("### How a built slope looks", doc);
            StringAssert.Contains("**terrain's snow**", doc);
            StringAssert.Contains("**darken with the time of day**", doc);
            StringAssert.Contains("**full snow cover**", doc);
            StringAssert.DoesNotContain("white", doc.ToLowerInvariant(), "slopes are no longer drawn white");
        }

        /// <summary>game-play-slope-snow-markers task 3.4.</summary>
        [Test]
        public void MarkerPolesAreDescribed()
        {
            var doc = Doc();
            StringAssert.Contains("### Marker poles", doc);
            StringAssert.Contains("**50 m**", doc);
            StringAssert.Contains("**number**", doc);
            StringAssert.Contains("**difficulty colour**", doc);
            StringAssert.Contains("**No poles stand in zones**", doc);
        }

        /// <summary>game-play-slope-merging task 3.5.</summary>
        [Test]
        public void MergingIsDescribedAsBuilt()
        {
            var doc = Doc();
            StringAssert.Contains("**Merge into Slope 3**", doc);
            StringAssert.Contains("**junction zone**", doc);
            StringAssert.Contains("**Way-on colour.**", doc);
            StringAssert.Contains("Slope 5 will become a dead end", doc);
            StringAssert.Contains("Merging a slope into a built slope that ends in the same zone", doc);
            StringAssert.DoesNotContain("junctions in the middle of slopes", doc, "merging is no longer later");
            var simulator = File.ReadAllText(Path.Combine(ProjectPaths.Repository, "docs", "simulator.md"));
            StringAssert.Contains("Where a merged piste joins its host piste partway down", simulator);
        }
    }
}
