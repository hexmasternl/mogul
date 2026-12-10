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

        // ---- 2.2 relative comfort ----

        private static readonly string[] DragOnly = { Features.ButtonLift, Features.TBarLift, Features.Slopes };

        [Test]
        public void Only_drag_lifts_available_gives_full_comfort_marks_in_lift_service()
        {
            var t = Factors.Tuning;
            var provider = new LiftServiceProvider(new FixedLifts(1000f, t.ComfortDrag), null, Factors.Only(DragOnly));
            var score = Factors.Score(provider, 500f, Factors.Segment(SkillProfile.Intermediate));
            var ratio = 1000f / (500f * t.OnSlopesShare * t.RidesPerHour);

            Assert.That(provider.RelativeComfort, Is.EqualTo(1f));
            Assert.That(score, Is.EqualTo(PiecewiseLinear.Score(t.RatioCurve, ratio)).Within(1e-3f));
        }

        [Test]
        public void Detachable_chairs_available_keep_drag_lifts_below_full_comfort_in_lift_service()
        {
            var t = Factors.Tuning;
            var provider = new LiftServiceProvider(new FixedLifts(1000f, t.ComfortDrag), null,
                Factors.Only(Features.ButtonLift, Features.TBarLift, Features.DetachableChairLift));
            var score = Factors.Score(provider, 500f, Factors.Segment(SkillProfile.Intermediate));
            var ratio = 1000f / (500f * t.OnSlopesShare * t.RidesPerHour);

            Assert.That(provider.RelativeComfort, Is.EqualTo(t.ComfortDrag).Within(1e-5f));
            Assert.That(score, Is.EqualTo(PiecewiseLinear.Score(t.RatioCurve, ratio) * (t.LiftComfortBase + (1f - t.LiftComfortBase) * t.ComfortDrag)).Within(1e-3f));
            Assert.That(score, Is.LessThan(PiecewiseLinear.Score(t.RatioCurve, ratio)));
        }

        [Test]
        public void Relative_comfort_applies_to_value_for_money_too()
        {
            var pistes = new FixedPistes(new PisteInfo(5000f, PisteColour.Blue));
            var lifts = new FixedLifts(1000f, Factors.Tuning.ComfortDrag);
            var segment = Factors.Segment(SkillProfile.Intermediate);
            var dragOnly = Factors.Score(new ValueForMoneyProvider(pistes, lifts, new FixedPrice(36), Factors.Only(DragOnly)), 500f, segment);
            var detachable = Factors.Score(new ValueForMoneyProvider(pistes, lifts, new FixedPrice(36),
                Factors.Only(Features.ButtonLift, Features.TBarLift, Features.DetachableChairLift, Features.Slopes)), 500f, segment);

            // value 30 (5 km) × 1.0 → price ÷ value 1.2 → 50; × 0.92 → 1.304 → about 41.
            Assert.That(dragOnly, Is.EqualTo(50f).Within(0.01f));
            Assert.That(detachable, Is.LessThan(dragOnly));
        }

        // ---- 2.3 budget match ----

        [Test]
        public void No_luxurious_accommodation_available_lets_every_bed_fit_every_budget()
        {
            var provider = new AccommodationProvider(new FixedBeds(300, 0), Factors.Only(Features.RegularApartment, Features.RegularHotel, Features.Hostel));
            var standard = Factors.Score(provider, 500f, Factors.Segment(SkillProfile.Intermediate, VisitorBudget.Standard));

            Assert.That(provider.LuxuriousAvailable, Is.False);
            Assert.That(provider.Score(Factors.Segment(SkillProfile.Intermediate, VisitorBudget.Premium)), Is.EqualTo(standard));
            Assert.That(provider.Score(Factors.Segment(SkillProfile.Intermediate, VisitorBudget.Luxury)), Is.EqualTo(standard));
            Assert.That(standard, Is.EqualTo(100f).Within(1e-3f), "300 beds for a stay demand of 250");
        }

        [Test]
        public void Luxurious_accommodation_available_but_not_built_scores_premium_guests_lower()
        {
            var provider = new AccommodationProvider(new FixedBeds(300, 0), Factors.Only(Features.RegularApartment, Features.LuxuriousApartment));
            var standard = Factors.Score(provider, 500f, Factors.Segment(SkillProfile.Intermediate, VisitorBudget.Standard));

            Assert.That(provider.LuxuriousAvailable, Is.True);
            Assert.That(provider.Score(Factors.Segment(SkillProfile.Intermediate, VisitorBudget.Premium)), Is.LessThan(standard));
            Assert.That(provider.Score(Factors.Segment(SkillProfile.Intermediate, VisitorBudget.Luxury)), Is.LessThan(standard));
        }

        // ---- 2.4 services checklist and mountain bonus ----

        [Test]
        public void First_aid_locked_leaves_it_off_the_checklist()
        {
            var provider = new ServicesProvider(new FixedServices(new ServiceChecklist(1, 2, false)),
                Factors.AllExcept(Features.RescueStation, Features.MedicalCentre));

            Assert.That(provider.IsAvailable, Is.True);
            Assert.That(Factors.Score(provider, 500f, Factors.Segment(SkillProfile.Intermediate)), Is.EqualTo(100f));
            Assert.That(provider.Checklist.FirstAidExists, Is.False);
        }

        [Test]
        public void First_aid_available_but_not_built_scores_below_hundred()
        {
            var provider = new ServicesProvider(new FixedServices(new ServiceChecklist(1, 2, false)),
                Factors.Only(Features.SkiSchool, Features.MedicalCentre));

            Assert.That(Factors.Score(provider, 500f, Factors.Segment(SkillProfile.Intermediate)), Is.EqualTo(50f));
        }

        [Test]
        public void A_checklist_without_items_makes_services_unavailable()
        {
            var list = new ServiceChecklist(1, 2, true, rentalExists: true, rental: true, parkingExists: true, parkingSpaces: 100);
            Assert.That(new ServicesProvider(new FixedServices(list), Factors.Only(Features.MaintenanceGarage, Features.Slopes)).IsAvailable, Is.False);
            Assert.That(new ServicesProvider(new FixedServices(list), Factors.Only(Features.ParkingLot)).IsAvailable, Is.True);
            Assert.That(new ServicesProvider(new FixedServices(new ServiceChecklist(0, 0, false, skiSchoolExists: false, firstAidExists: false)),
                Factors.AllAvailable).IsAvailable, Is.False, "no item's system exists");
        }

        [Test]
        public void Only_valley_venues_available_grant_the_mountain_bonus()
        {
            var segment = Factors.Segment(SkillProfile.Intermediate);
            var valleyOnly = new FoodAndDrinkProvider(new FixedSeats(100, 0), Factors.Only(Features.Bar));
            var withMountain = new FoodAndDrinkProvider(new FixedSeats(100, 0), Factors.Only(Features.Bar, Features.Restaurant));

            var bonus = Factors.Score(valleyOnly, 500f, segment);
            var without = Factors.Score(withMountain, 500f, segment);

            Assert.That(valleyOnly.MountainVenueAvailable, Is.False);
            Assert.That(withMountain.MountainVenueAvailable, Is.True);
            Assert.That(bonus, Is.EqualTo(without + Factors.Tuning.MountainSeatBonus).Within(1e-3f));
        }

        [Test]
        public void A_locked_mountain_design_does_not_require_mountain_seats()
        {
            var provider = new FoodAndDrinkProvider(new FixedSeats(100, 0), Factors.AllAvailable,
                id => id == "venue.restaurant.regular" || id.StartsWith("venue.bar."));
            Assert.That(provider.MountainVenueAvailable, Is.False);
        }

        // ---- 2.5 reasons and explanations ----

        [Test]
        public void Locked_first_aid_is_not_named_in_the_services_reason_or_explanation()
        {
            var features = Factors.AllExcept(Features.RescueStation, Features.MedicalCentre, Features.Rental);
            var services = new ServicesProvider(new FixedServices(new ServiceChecklist(0, 0, false)), features);
            var result = Calculator(new LiftServiceProvider(new FixedLifts(4800f, 0.8f), null, features), services).Compute(400f);

            var reason = System.Linq.Enumerable.First(result.Reasons, r => r.Factor == ResortFactor.Services);
            StringAssert.Contains("ski school", reason.Text);
            StringAssert.DoesNotContain("first aid", reason.Text);
            StringAssert.DoesNotContain("first aid", services.Describe().ToLowerInvariant());
            StringAssert.DoesNotContain("medical", services.Describe());
            StringAssert.DoesNotContain("rescue", services.Describe());
        }

        [Test]
        public void Available_first_aid_is_named_when_missing()
        {
            var services = new ServicesProvider(new FixedServices(new ServiceChecklist(1, 1, false)), Factors.Only(Features.SkiSchool, Features.MedicalCentre));
            Calculator(new LiftServiceProvider(new FixedLifts(4800f, 0.8f)), services).Compute(400f);

            Assert.That(services.MissingItemsText(SkillProfile.Intermediate), Is.EqualTo("first aid"));
            StringAssert.Contains("a medical centre", services.Describe());
            StringAssert.DoesNotContain("rescue", services.Describe());
        }

        [Test]
        public void Lift_service_does_not_suggest_more_comfortable_lifts_when_only_drag_lifts_are_available()
        {
            var t = Factors.Tuning;
            var dragOnly = new LiftServiceProvider(new FixedLifts(300f, t.ComfortDrag), null, Factors.Only(DragOnly));
            Factors.Score(dragOnly, 400f, Factors.Segment(SkillProfile.Intermediate));
            StringAssert.DoesNotContain("comfortable lifts", dragOnly.Describe());
            StringAssert.DoesNotContain("chairlift", dragOnly.Describe());
            StringAssert.Contains("More capacity raises the score.", dragOnly.Describe());

            var withChairs = new LiftServiceProvider(new FixedLifts(300f, t.ComfortDrag), null, Factors.AllAvailable);
            Factors.Score(withChairs, 400f, Factors.Segment(SkillProfile.Intermediate));
            StringAssert.Contains("more comfortable lifts", withChairs.Describe());

            var c = Calculator(dragOnly, new AccommodationProvider(new FixedBeds(400, 100)));
            var reason = System.Linq.Enumerable.First(c.Compute(400f).Reasons, r => r.Factor == ResortFactor.LiftService);
            StringAssert.StartsWith("Not enough lift capacity for", reason.Text);
        }

        [Test]
        public void Accommodation_and_food_explanations_name_only_available_features()
        {
            var beds = new AccommodationProvider(new FixedBeds(0, 0), Factors.Only(Features.RegularApartment, Features.Hostel));
            Factors.Score(beds, 400f, Factors.Segment(SkillProfile.Intermediate));
            Assert.That(beds.Describe(), Does.Contain("Build apartments or hostels"));

            var food = new FoodAndDrinkProvider(new FixedSeats(50, 0), Factors.Only(Features.Bar));
            Factors.Score(food, 400f, Factors.Segment(SkillProfile.Intermediate));
            StringAssert.DoesNotContain("mountain, raise", food.Describe());
        }

        [Test]
        public void Best_comfort_is_the_most_comfortable_available_lift_type()
        {
            var t = Factors.Tuning;
            Assert.That(LiftComfort.Best(t, Factors.Only(Features.TBarLift)), Is.EqualTo(t.ComfortDrag));
            Assert.That(LiftComfort.Best(t, Factors.Only(Features.TBarLift, Features.FixedChairLift)), Is.EqualTo(t.ComfortFixedChair));
            Assert.That(LiftComfort.Best(t, Factors.Only(Features.Gondola)), Is.EqualTo(t.ComfortGondola));
            Assert.That(LiftComfort.Best(t, null), Is.EqualTo(t.ComfortDetachable));
        }
    }
}
