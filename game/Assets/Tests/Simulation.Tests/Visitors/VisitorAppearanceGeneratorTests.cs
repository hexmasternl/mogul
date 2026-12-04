using System.Linq;
using Mogul.Simulation.Visitors.Appearance;
using NUnit.Framework;

namespace Mogul.Tests.Visitors
{
    /// <summary>The visitor look generator (assets-visitor-characters task 1.3).</summary>
    public sealed class VisitorAppearanceGeneratorTests
    {
        private static readonly VisitorSex[] Sexes = { VisitorSex.Female, VisitorSex.Male };
        private static readonly VisitorSport[] Sports = { VisitorSport.Ski, VisitorSport.Snowboard };

        [Test]
        public void Create_SameInputsGiveTheSameLook()
        {
            for (ulong seed = 0; seed < 200; seed++)
            {
                foreach (var sex in Sexes)
                {
                    foreach (var sport in Sports)
                    {
                        var a = VisitorAppearanceGenerator.Create(sex, sport, seed % 3 == 0, seed * 7919);
                        var b = VisitorAppearanceGenerator.Create(sex, sport, seed % 3 == 0, seed * 7919);
                        Assert.AreEqual(a, b);
                        Assert.AreEqual(a.PackedColours, b.PackedColours);
                        Assert.AreEqual(a.HeightScale, b.HeightScale);
                    }
                }
            }
        }

        [Test]
        public void SplitMix64_MatchesTheReferenceSequence()
        {
            // Reference outputs of SplitMix64 for seed 0; a change here would change every saved visitor's look.
            var rng = new VisitorAppearanceGenerator.SplitMix64(0UL);
            Assert.AreEqual(0xE220A8397B1DCDAFUL, rng.NextULong());
            Assert.AreEqual(0x6E789E6AA1B965F4UL, rng.NextULong());
            Assert.AreEqual(0x06C45D188009454FUL, rng.NextULong());
        }

        [Test]
        public void Create_DifferentSeedsGiveDifferentLooks()
        {
            var a = VisitorAppearanceGenerator.Create(VisitorSex.Female, VisitorSport.Snowboard, false, 42UL);
            Assert.AreNotEqual(a, VisitorAppearanceGenerator.Create(VisitorSex.Female, VisitorSport.Snowboard, false, 43UL));
        }

        [Test]
        public void Create_CharacterMatchesSexAndSport()
        {
            foreach (var sex in Sexes)
            {
                foreach (var sport in Sports)
                {
                    for (ulong seed = 0; seed < 100; seed++)
                    {
                        var look = VisitorAppearanceGenerator.Create(sex, sport, false, seed);
                        var character = VisitorCharacterCatalogue.Get(look.CharacterId);
                        Assert.AreEqual(sex, character.Sex);
                        Assert.AreEqual(sport, character.Sport);
                    }
                }
            }
        }

        [Test]
        public void Create_RentalGivesRentalJacketAndTrousers()
        {
            for (ulong seed = 0; seed < 200; seed++)
            {
                var look = VisitorAppearanceGenerator.Create(VisitorSex.Male, VisitorSport.Ski, true, seed);
                Assert.AreEqual(ClothingPalette.Rental, look.Palette);
                CollectionAssert.Contains(VisitorPalettes.Rental, look.Jacket);
                CollectionAssert.Contains(VisitorPalettes.Rental, look.Trousers);
            }
        }

        [Test]
        public void Create_SnowboardersMostlyEarthOrBright()
        {
            var count = 0;
            for (ulong seed = 0; seed < 1000; seed++)
            {
                var sex = seed % 2 == 0 ? VisitorSex.Female : VisitorSex.Male;
                var palette = VisitorAppearanceGenerator.Create(sex, VisitorSport.Snowboard, false, seed).Palette;
                if (palette == ClothingPalette.Earth || palette == ClothingPalette.Bright)
                {
                    count++;
                }
            }

            Assert.GreaterOrEqual(count, 700);
        }

        [Test]
        public void Create_SkiersMostlyClassicOrBright()
        {
            var count = Enumerable.Range(0, 1000)
                .Select(i => VisitorAppearanceGenerator.Create(VisitorSex.Female, VisitorSport.Ski, false, (ulong)i).Palette)
                .Count(p => p == ClothingPalette.Classic || p == ClothingPalette.Bright);
            Assert.GreaterOrEqual(count, 700);
        }

        [Test]
        public void Create_JacketIsNeverWhiteNorTheTrousersColour()
        {
            for (ulong seed = 0; seed < 2000; seed++)
            {
                var sex = Sexes[seed % 2];
                var sport = Sports[(seed / 2) % 2];
                var look = VisitorAppearanceGenerator.Create(sex, sport, seed % 5 == 0, seed);
                Assert.AreNotEqual(VisitorPalettes.Snow, look.Jacket, look.ToString());
                Assert.AreNotEqual(look.Trousers, look.Jacket, look.ToString());
                CollectionAssert.Contains(VisitorPalettes.Jackets(look.Palette).ToArray(), look.Jacket);
                CollectionAssert.Contains(VisitorPalettes.Clothing(look.Palette).ToArray(), look.Trousers);
                CollectionAssert.Contains(VisitorPalettes.Equipment, look.Equipment);
                CollectionAssert.Contains(VisitorPalettes.SkinTones, look.Skin);
                CollectionAssert.Contains(VisitorPalettes.HairColours, look.Hair);
                Assert.IsTrue(VisitorPalettes.Clothing(look.Palette).Contains(look.Headwear) ||
                              VisitorPalettes.Neutrals.Contains(look.Headwear));
                Assert.IsTrue(VisitorPalettes.Clothing(look.Palette).Contains(look.Accent) ||
                              VisitorPalettes.Neutrals.Contains(look.Accent));
            }
        }

        [Test]
        public void Create_HeightScaleWithinRange()
        {
            for (ulong seed = 0; seed < 2000; seed++)
            {
                var h = VisitorAppearanceGenerator.Create(VisitorSex.Female, VisitorSport.Ski, false, seed).HeightScale;
                Assert.GreaterOrEqual(h, 0.94f);
                Assert.LessOrEqual(h, 1.06f);
            }
        }

        [Test]
        public void Create_HundredMaleSkiersUseAllCharactersWithVariedColours()
        {
            var looks = Enumerable.Range(0, 100)
                .Select(i => VisitorAppearanceGenerator.Create(VisitorSex.Male, VisitorSport.Ski, false, (ulong)i * 104729UL + 1UL))
                .ToArray();
            Assert.AreEqual(7, looks.Select(l => l.CharacterId).Distinct().Count());
            Assert.LessOrEqual(looks.GroupBy(l => l.PackedColours).Max(g => g.Count()), 2);
        }

        [Test]
        public void Appearance_IndexerMatchesRegions()
        {
            var look = VisitorAppearanceGenerator.Create(VisitorSex.Male, VisitorSport.Snowboard, false, 7UL);
            Assert.AreEqual(look.Jacket, look[ColourRegion.Jacket]);
            Assert.AreEqual(look.Trousers, look[ColourRegion.Trousers]);
            Assert.AreEqual(look.Headwear, look[ColourRegion.Headwear]);
            Assert.AreEqual(look.Accent, look[ColourRegion.Accent]);
            Assert.AreEqual(look.Equipment, look[ColourRegion.Equipment]);
            Assert.AreEqual(look.Skin, look[ColourRegion.Skin]);
            Assert.AreEqual(look.Hair, look[ColourRegion.Hair]);
        }

        [TestCase(0, ClothingPalette.Classic)]
        [TestCase(44, ClothingPalette.Classic)]
        [TestCase(45, ClothingPalette.Bright)]
        [TestCase(84, ClothingPalette.Bright)]
        [TestCase(85, ClothingPalette.Earth)]
        [TestCase(99, ClothingPalette.Earth)]
        public void PickPalette_SkiWeights(int roll, ClothingPalette expected)
        {
            Assert.AreEqual(expected, VisitorAppearanceGenerator.PickPalette(VisitorSport.Ski, roll));
        }

        [TestCase(0, ClothingPalette.Classic)]
        [TestCase(19, ClothingPalette.Classic)]
        [TestCase(20, ClothingPalette.Bright)]
        [TestCase(54, ClothingPalette.Bright)]
        [TestCase(55, ClothingPalette.Earth)]
        [TestCase(99, ClothingPalette.Earth)]
        public void PickPalette_SnowboardWeights(int roll, ClothingPalette expected)
        {
            Assert.AreEqual(expected, VisitorAppearanceGenerator.PickPalette(VisitorSport.Snowboard, roll));
        }
    }
}
