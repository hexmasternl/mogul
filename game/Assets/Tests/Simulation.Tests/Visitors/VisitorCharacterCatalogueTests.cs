using System.Linq;
using Mogul.Simulation.Visitors.Appearance;
using NUnit.Framework;

namespace Mogul.Tests.Visitors
{
    /// <summary>The 20 visitor characters (assets-visitor-characters task 1.1).</summary>
    public sealed class VisitorCharacterCatalogueTests
    {
        /// <summary>Saved ids: changing this list breaks saves.</summary>
        private static readonly string[] PinnedIds =
        {
            "visitor.female.ski.01", "visitor.female.ski.02", "visitor.female.ski.03", "visitor.female.ski.04",
            "visitor.female.ski.05", "visitor.female.ski.06", "visitor.female.ski.07",
            "visitor.female.snowboard.01", "visitor.female.snowboard.02", "visitor.female.snowboard.03",
            "visitor.male.ski.01", "visitor.male.ski.02", "visitor.male.ski.03", "visitor.male.ski.04",
            "visitor.male.ski.05", "visitor.male.ski.06", "visitor.male.ski.07",
            "visitor.male.snowboard.01", "visitor.male.snowboard.02", "visitor.male.snowboard.03",
        };

        [Test]
        public void Catalogue_HasSevenSkiersAndThreeSnowboardersPerSex()
        {
            var all = VisitorCharacterCatalogue.All;
            Assert.AreEqual(20, all.Count);
            Assert.AreEqual(7, all.Count(c => c.Sex == VisitorSex.Male && c.Sport == VisitorSport.Ski));
            Assert.AreEqual(3, all.Count(c => c.Sex == VisitorSex.Male && c.Sport == VisitorSport.Snowboard));
            Assert.AreEqual(7, all.Count(c => c.Sex == VisitorSex.Female && c.Sport == VisitorSport.Ski));
            Assert.AreEqual(3, all.Count(c => c.Sex == VisitorSex.Female && c.Sport == VisitorSport.Snowboard));
        }

        [Test]
        public void Catalogue_IdsAreUniqueAndPinned()
        {
            var ids = VisitorCharacterCatalogue.All.Select(c => c.Id).ToArray();
            Assert.AreEqual(ids.Length, ids.Distinct().Count());
            CollectionAssert.AreEqual(PinnedIds, ids);
        }

        [Test]
        public void Catalogue_IdsFollowSexAndSport()
        {
            foreach (var c in VisitorCharacterCatalogue.All)
            {
                StringAssert.StartsWith(VisitorCharacterCatalogue.MakeId(c.Sex, c.Sport, 0).Substring(0, c.Id.Length - 2), c.Id);
                Assert.AreEqual(c.Id, VisitorCharacterCatalogue.Get(c.Id).Id);
            }
        }

        [Test]
        public void Catalogue_MostSnowboardersAreBaggy()
        {
            var boarders = VisitorCharacterCatalogue.All.Where(c => c.Sport == VisitorSport.Snowboard).ToArray();
            Assert.Greater(boarders.Count(c => c.Style == OutfitStyle.Baggy) * 2, boarders.Length);
        }

        [TestCase(VisitorSex.Female)]
        [TestCase(VisitorSex.Male)]
        public void Catalogue_EachSexHasAOnePiece(VisitorSex sex)
        {
            Assert.IsTrue(VisitorCharacterCatalogue.All.Any(c => c.Sex == sex && c.Style == OutfitStyle.OnePiece));
        }

        [TestCase(VisitorSex.Female)]
        [TestCase(VisitorSex.Male)]
        public void Catalogue_NoTwoCharactersOfOneSexShareStyleAndHeadwear(VisitorSex sex)
        {
            var looks = VisitorCharacterCatalogue.All.Where(c => c.Sex == sex).Select(c => (c.Style, c.Headwear)).ToArray();
            Assert.AreEqual(looks.Length, looks.Distinct().Count());
        }

        [Test]
        public void Catalogue_UnknownIdThrows()
        {
            Assert.IsFalse(VisitorCharacterCatalogue.Contains("visitor.child.ski.01"));
            Assert.Throws<System.ArgumentException>(() => VisitorCharacterCatalogue.Get("visitor.child.ski.01"));
        }
    }
}
