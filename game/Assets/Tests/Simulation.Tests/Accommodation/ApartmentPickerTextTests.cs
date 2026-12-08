using System.Linq;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.UI.Build.Apartment;
using NUnit.Framework;

namespace Mogul.Tests.Accommodation
{
    /// <summary>The apartment design cards and the placement texts (game-play-build-appartments task 4.1).</summary>
    public sealed class ApartmentPickerTextTests
    {
        [Test]
        public void LuxuriousLargeCard_ReadsItsFigures()
        {
            var design = ApartmentCatalogue.Get(ApartmentSize.Large, ApartmentVariant.Luxurious);
            Assert.AreEqual("Luxurious Large", ApartmentDesignPicker.NameOf(design));
            Assert.AreEqual("18 guests", ApartmentDesignPicker.GuestsText(design));
            Assert.AreEqual("4 levels", ApartmentDesignPicker.LevelsText(design));
            Assert.AreEqual("15 × 11 m", ApartmentDesignPicker.FootprintText(design));
            Assert.AreEqual("Sauna, extra bathroom, breakfast, whirlpool, private indoor pool, butler",
                ApartmentDesignPicker.ServicesText(design));
        }

        [Test]
        public void RegularSmallCard_ReadsItsFigures()
        {
            var design = ApartmentCatalogue.Get(ApartmentSize.Small, ApartmentVariant.Regular);
            Assert.AreEqual("Regular Small", ApartmentDesignPicker.NameOf(design));
            Assert.AreEqual("6 guests", ApartmentDesignPicker.GuestsText(design));
            Assert.AreEqual("1 level", ApartmentDesignPicker.LevelsText(design));
            Assert.AreEqual("9 × 8 m", ApartmentDesignPicker.FootprintText(design));
            Assert.AreEqual("Sauna, extra bathroom, breakfast", ApartmentDesignPicker.ServicesText(design));
        }

        [Test]
        public void EveryDesignHasADistinctName_AndKey()
        {
            var all = ApartmentCatalogue.All;
            Assert.AreEqual(8, all.Count);
            Assert.AreEqual(8, all.Select(d => ApartmentDesignPicker.NameOf(d)).Distinct().Count());
            Assert.AreEqual(8, all.Select(d => ApartmentDesignPicker.KeyOf(d)).Distinct().Count());
        }

        [Test]
        public void ReasonTexts_MatchTheSpec()
        {
            Assert.AreEqual("Good spot for the apartment.", ApartmentIssueText.Format(PlacementIssue.None));
            Assert.AreEqual("Ground too steep here.", ApartmentIssueText.Format(PlacementIssue.TooSteep));
            Assert.AreEqual("Ground too uneven here.", ApartmentIssueText.Format(PlacementIssue.TooUneven));
            Assert.AreEqual("Outside the map.", ApartmentIssueText.Format(PlacementIssue.OutsideMap));
            Assert.AreEqual("Space taken by another building.", ApartmentIssueText.Format(PlacementIssue.SpaceTaken));
            Assert.AreEqual("Outside the valley.", ApartmentIssueText.Format(PlacementIssue.OutsideValley));
        }

        [Test]
        public void Figures_NameTheDesign_AndCountTheTrees()
        {
            var design = ApartmentCatalogue.Get(ApartmentSize.Medium, ApartmentVariant.Regular);
            Assert.AreEqual("Regular Medium", ApartmentIssueText.Figures(design, 0));
            Assert.AreEqual("Regular Medium · 1 tree removed", ApartmentIssueText.Figures(design, 1));
            Assert.AreEqual("Regular Medium · 3 trees removed", ApartmentIssueText.Figures(design, 3));
        }
    }
}
