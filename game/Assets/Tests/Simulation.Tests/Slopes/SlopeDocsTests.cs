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
    }
}
