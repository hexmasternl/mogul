using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Progression;
using NUnit.Framework;

namespace Mogul.Tests.Economy.ResortValue
{
    /// <summary>The factor providers follow the available features (game-visitor-park-evaluation tasks 2.1–2.5).</summary>
    public sealed class FeatureAvailabilityFactorTests
    {
        private static ResortValueCalculator Calculator(params IResortFactorProvider[] providers)
        {
            var c = new ResortValueCalculator(Factors.Tuning);
            foreach (var p in providers)
            {
                c.Register(p);
            }

            return c;
        }

        // ---- 2.1 feeding features ----

        [Test]
        public void Every_feeding_feature_locked_leaves_the_factor_out()
        {
            var features = Factors.AllExcept(Features.Restaurant, Features.Bar, Features.Dancing);
            var lifts = new LiftServiceProvider(new FixedLifts(900f, 0.6f), null, features);
            var beds = new AccommodationProvider(new FixedBeds(100, 0), features);
            var withLockedFood = Calculator(lifts, beds, new FoodAndDrinkProvider(new FixedSeats(0, 0), features)).Compute(400f);
            var withoutFood = Calculator(new LiftServiceProvider(new FixedLifts(900f, 0.6f), null, features),
                new AccommodationProvider(new FixedBeds(100, 0), features)).Compute(400f);

            Assert.That(withLockedFood.IsAvailable(ResortFactor.FoodAndDrink), Is.False);
            Assert.That(withLockedFood.Score(ResortFactor.FoodAndDrink), Is.Zero);
            Assert.That(withLockedFood.Value, Is.EqualTo(withoutFood.Value));
        }

        [Test]
        public void One_feeding_feature_available_makes_the_factor_count()
        {
            var features = Factors.AllExcept(Features.Restaurant, Features.Dancing);
            var result = Calculator(new LiftServiceProvider(new FixedLifts(900f, 0.6f), null, features),
                new FoodAndDrinkProvider(new FixedSeats(0, 0), features)).Compute(400f);

            Assert.That(result.IsAvailable(ResortFactor.FoodAndDrink), Is.True);
            Assert.That(result.Score(ResortFactor.FoodAndDrink), Is.Zero);
        }

        [Test]
        public void Each_factor_follows_its_feeding_features()
        {
            var pistes = new FixedPistes(new PisteInfo(2000f, PisteColour.Blue));
            var lifts = new FixedLifts(900f, 0.8f);
            var none = Factors.Only();
            Assert.That(new TerrainProvider(pistes, none).IsAvailable, Is.False);
            Assert.That(new LiftServiceProvider(lifts, null, none).IsAvailable, Is.False);
            Assert.That(new AccommodationProvider(new FixedBeds(1, 0), none).IsAvailable, Is.False);
            Assert.That(new ServicesProvider(new FixedServices(new ServiceChecklist(0, 0, false)), none).IsAvailable, Is.False);
            Assert.That(new ValueForMoneyProvider(pistes, lifts, new FixedPrice(30), none).IsAvailable, Is.False);

            Assert.That(new TerrainProvider(pistes, Factors.Only(Features.Slopes)).IsAvailable, Is.True);
            Assert.That(new LiftServiceProvider(lifts, null, Factors.Only(Features.TBarLift)).IsAvailable, Is.True);
            Assert.That(new AccommodationProvider(new FixedBeds(1, 0), Factors.Only(Features.Hostel)).IsAvailable, Is.True);
            Assert.That(new ServicesProvider(new FixedServices(new ServiceChecklist(0, 0, false)), Factors.Only(Features.SkiSchool)).IsAvailable, Is.True);
            Assert.That(new ServicesProvider(new FixedServices(new ServiceChecklist(0, 0, false)), Factors.Only(Features.MaintenanceGarage)).IsAvailable, Is.False,
                "the maintenance garage is not a checklist item");
            Assert.That(new ValueForMoneyProvider(pistes, lifts, new FixedPrice(30), Factors.Only(Features.Slopes)).IsAvailable, Is.False, "needs a lift type too");
            Assert.That(new ValueForMoneyProvider(pistes, lifts, new FixedPrice(30), Factors.Only(Features.Slopes, Features.ButtonLift)).IsAvailable, Is.True);
            Assert.That(new TerrainProvider(pistes, Factors.AllAvailable).IsAvailable, Is.True);
        }
    }
}
