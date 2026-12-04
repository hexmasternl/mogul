using Mogul.Simulation.Economy.ResortValue;
using NUnit.Framework;

namespace Mogul.Tests.Economy.ResortValue
{
    /// <summary>
    /// Terrain, Piste quality, Snow conditions, Food &amp; drink, Services and Value for money against test doubles
    /// (resort-value.md §3; game-resort-value task 3.4).
    /// </summary>
    public sealed class PisteAndServiceFactorTests
    {
        private static VisitorSegment S(SkillProfile skill) => Factors.Segment(skill);

        [Test]
        public void Terrain_FollowsTheKmCurveAndVariety_PerSkill()
        {
            // 4 km blue (3 pistes), 6 km red (4), 2 km black (1): the doc's example B.
            var pistes = ExampleB();
            var provider = new TerrainProvider(pistes);
            Assert.AreEqual(0f, Factors.Score(provider, 950f, S(SkillProfile.Beginner)));
            Assert.AreEqual(41f, provider.Score(S(SkillProfile.Novice)), 0.01f);           // 0.8 × 45 + 0.2 × 30
            Assert.AreEqual(59.33f, provider.Score(S(SkillProfile.Intermediate)), 0.01f);
            Assert.AreEqual(63.47f, provider.Score(S(SkillProfile.Expert)), 0.01f);
            Assert.AreEqual(67.73f, provider.Score(S(SkillProfile.Freerider)), 0.01f);     // 4 + 1.5 × 8 = 16 km
        }

        [Test]
        public void Terrain_CountsOnlyOpenPistes_AndSaturatesAtHundred()
        {
            var closed = new FixedPistes(new PisteInfo(5000f, PisteColour.Green, open: false));
            Assert.AreEqual(0f, Factors.Score(new TerrainProvider(closed), 100f, S(SkillProfile.Beginner)));
            var huge = new FixedPistes();
            for (var i = 0; i < 12; i++)
            {
                huge.List.Add(new PisteInfo(20000f, PisteColour.Green));
            }

            Assert.AreEqual(100f, Factors.Score(new TerrainProvider(huge), 100f, S(SkillProfile.Beginner)), 1e-3f);
        }

        [Test]
        public void MogulLevel2_SkisOneColourHarder_BlackStaysBlack()
        {
            Assert.AreEqual(PisteColour.Red, new PisteInfo(100f, PisteColour.Blue, mogulLevel: 2).EffectiveColour);
            Assert.AreEqual(PisteColour.Blue, new PisteInfo(100f, PisteColour.Blue, mogulLevel: 1).EffectiveColour);
            Assert.AreEqual(PisteColour.Black, new PisteInfo(100f, PisteColour.Black, mogulLevel: 3).EffectiveColour);
            var moguls = new FixedPistes(new PisteInfo(2000f, PisteColour.Blue, groomed: false, mogulLevel: 2));
            Assert.AreEqual(0f, Factors.Score(new TerrainProvider(moguls), 100f, S(SkillProfile.Novice)));
            Assert.Greater(Factors.Score(new TerrainProvider(moguls), 100f, S(SkillProfile.Intermediate)), 0f);
        }

        [Test]
        public void PisteQuality_UsesTheStandardTable_LengthWeighted()
        {
            var pistes = new FixedPistes(new PisteInfo(1000f, PisteColour.Green), new PisteInfo(1000f, PisteColour.Green, PisteSurface.Ice));
            var provider = new PisteQualityProvider(pistes);
            Assert.AreEqual(62.5f, Factors.Score(provider, 100f, S(SkillProfile.Beginner)), 1e-3f);
            var powder = new PisteQualityProvider(new FixedPistes(new PisteInfo(1000f, PisteColour.Green, PisteSurface.Powder)));
            Assert.AreEqual(40f, Factors.Score(powder, 100f, S(SkillProfile.Beginner)), 1e-3f);
            Assert.AreEqual(70f, powder.Score(S(SkillProfile.Intermediate)), 1e-3f);
            Assert.AreEqual(0f, Factors.Score(new PisteQualityProvider(new FixedPistes()), 100f, S(SkillProfile.Beginner)));
        }

        [Test]
        public void PisteQuality_Freeriders_PreferMogulsAndPowder()
        {
            var t = Factors.Tuning;
            Assert.AreEqual(95f, PisteQualityProvider.SurfaceScore(t.FreeriderSurfaces, new PisteInfo(1f, PisteColour.Red, mogulLevel: 2), false));
            Assert.AreEqual(75f, PisteQualityProvider.SurfaceScore(t.FreeriderSurfaces, new PisteInfo(1f, PisteColour.Red, mogulLevel: 1), false));
            Assert.AreEqual(100f, PisteQualityProvider.SurfaceScore(t.FreeriderSurfaces, new PisteInfo(1f, PisteColour.Red, PisteSurface.Powder), false));
            Assert.AreEqual(50f, PisteQualityProvider.SurfaceScore(t.FreeriderSurfaces, new PisteInfo(1f, PisteColour.Red), false));
            var groomed = new PisteQualityProvider(new FixedPistes(new PisteInfo(2000f, PisteColour.Red)));
            var moguls = new PisteQualityProvider(new FixedPistes(new PisteInfo(2000f, PisteColour.Red, groomed: false, mogulLevel: 2)));
            Assert.Greater(Factors.Score(moguls, 100f, S(SkillProfile.Freerider)), Factors.Score(groomed, 100f, S(SkillProfile.Freerider)));
            Assert.AreEqual(30f, Factors.Score(moguls, 100f, S(SkillProfile.Expert)), 1e-3f);
        }

        [Test]
        public void SnowConditions_AreTheMeanTimesTheOpenShare()
        {
            var pistes = new FixedPistes(new PisteInfo(1000f, PisteColour.Green, conditions: 80f), new PisteInfo(1000f, PisteColour.Green, conditions: 40f, open: false));
            Assert.AreEqual(30f, Factors.Score(new SnowConditionsProvider(pistes), 100f, S(SkillProfile.Beginner)), 1e-3f); // 60 × 0.5
            Assert.AreEqual(0f, Factors.Score(new SnowConditionsProvider(new FixedPistes()), 100f, S(SkillProfile.Beginner)));
        }

        [Test]
        public void FoodAndDrink_IsTheSeatRatio_PlusTheMountainBonus()
        {
            Assert.AreEqual(80.23f, Factors.Score(new FoodAndDrinkProvider(new FixedSeats(300, 100)), 950f, S(SkillProfile.Novice)), 0.01f);
            Assert.AreEqual(70.23f, Factors.Score(new FoodAndDrinkProvider(new FixedSeats(300, 50)), 950f, S(SkillProfile.Novice)), 0.01f);
            Assert.AreEqual(100f, Factors.Score(new FoodAndDrinkProvider(new FixedSeats(5000, 5000)), 950f, S(SkillProfile.Novice)));
            Assert.AreEqual(0f, Factors.Score(new FoodAndDrinkProvider(new FixedSeats(0, 0)), 950f, S(SkillProfile.Novice)));
        }

        [Test]
        public void Services_AverageTheExistingChecklistItems()
        {
            Assert.AreEqual(0f, Factors.Score(new ServicesProvider(new FixedServices(new ServiceChecklist(0, 0, false))), 300f, S(SkillProfile.Novice)));
            Assert.AreEqual(100f, Factors.Score(new ServicesProvider(new FixedServices(new ServiceChecklist(1, 2, true))), 300f, S(SkillProfile.Novice)));
            Assert.AreEqual(25f, Factors.Score(new ServicesProvider(new FixedServices(new ServiceChecklist(1, 0, false))), 300f, S(SkillProfile.Novice)));
            // Rental and parking join the mean once their systems exist: 100, 100, 0, ratio 1.0 → 80.
            var all = new ServiceChecklist(1, 1, true, rentalExists: true, rental: false, parkingExists: true, parkingSpaces: 300);
            Assert.AreEqual(70f, Factors.Score(new ServicesProvider(new FixedServices(all)), 300f, S(SkillProfile.Novice)), 1e-3f);
        }

        [Test]
        public void ValueForMoney_IsThePriceOverTheValueCurve()
        {
            var provider = new ValueForMoneyProvider(ExampleB(), new FixedLifts(4800f, 0.9f), new FixedPrice(30));
            Assert.IsTrue(provider.IsAvailable);
            Assert.AreEqual(0f, Factors.Score(provider, 950f, S(SkillProfile.Beginner)));
            Assert.AreEqual(54.23f, provider.Score(S(SkillProfile.Novice)), 0.05f);
            Assert.AreEqual(96.58f, provider.Score(S(SkillProfile.Expert)), 0.05f);
            Assert.IsFalse(new ValueForMoneyProvider(ExampleB(), new FixedLifts(1f, 1f), null).IsAvailable);
            var cheap = new ValueForMoneyProvider(ExampleB(), new FixedLifts(4800f, 0.9f), new FixedPrice(5));
            Assert.AreEqual(100f, Factors.Score(cheap, 950f, S(SkillProfile.Novice)));
        }

        [Test]
        public void EveryFactor_StaysWithinZeroToHundred_ForEmptyAndHugeResorts()
        {
            var huge = new FixedPistes();
            for (var i = 0; i < 200; i++)
            {
                huge.List.Add(new PisteInfo(5000f, (PisteColour)(i % 4), (PisteSurface)(i % 5), i % 4, i % 3 != 0, true, 100f));
            }

            var providers = new IResortFactorProvider[]
            {
                new TerrainProvider(huge), new PisteQualityProvider(huge), new SnowConditionsProvider(huge),
                new ValueForMoneyProvider(huge, new FixedLifts(1e6f, 1f), new FixedPrice(999)),
                new FoodAndDrinkProvider(new FixedSeats(100000, 100000)), new ServicesProvider(new FixedServices(new ServiceChecklist(9, 99, true))),
                new LiftServiceProvider(new FixedLifts(1e6f, 1f)), new AccommodationProvider(new FixedBeds(100000, 100000)),
                new TerrainProvider(new FixedPistes()), new LiftServiceProvider(new FixedLifts(0f, 0f)), new AccommodationProvider(new FixedBeds(0, 0)),
            };
            foreach (var p in providers)
            {
                p.Prepare(new FactorContext(Factors.Tuning, 950f));
                foreach (var s in Factors.Table.Segments)
                {
                    var x = p.Score(s);
                    Assert.That(x, Is.InRange(0f, 100f), p.Factor + " " + s);
                }

                Assert.IsNotEmpty(p.Describe());
            }
        }

        internal static FixedPistes ExampleB() => new FixedPistes(
            new PisteInfo(1500f, PisteColour.Blue), new PisteInfo(1500f, PisteColour.Blue), new PisteInfo(1000f, PisteColour.Blue),
            new PisteInfo(1500f, PisteColour.Red), new PisteInfo(1500f, PisteColour.Red), new PisteInfo(1500f, PisteColour.Red), new PisteInfo(1500f, PisteColour.Red),
            new PisteInfo(2000f, PisteColour.Black));
    }
}
