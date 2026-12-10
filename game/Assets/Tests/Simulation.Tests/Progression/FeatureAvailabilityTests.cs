using System;
using System.Collections.Generic;
using Mogul.Simulation.Progression;
using NUnit.Framework;

namespace Mogul.Tests.Progression
{
    /// <summary>feature-availability state, starting set, unlock and signal (game-visitor-park-evaluation task 1.2).</summary>
    public sealed class FeatureAvailabilityTests
    {
        [Test]
        public void New_game_default_makes_every_catalogue_feature_available()
        {
            var availability = new FeatureAvailability();
            foreach (var feature in FeatureCatalogue.All)
            {
                Assert.That(availability.IsAvailable(feature.Id), Is.True, feature.Id);
            }

            Assert.That(availability.Count, Is.EqualTo(FeatureCatalogue.All.Count));
        }

        [Test]
        public void Restricted_starting_set_makes_only_its_features_available()
        {
            var start = new[] { Features.ButtonLift, Features.TBarLift, Features.RegularApartment, Features.Slopes };
            var availability = new FeatureAvailability(FeatureStartingSet.Of(start));
            foreach (var feature in FeatureCatalogue.All)
            {
                Assert.That(availability.IsAvailable(feature.Id), Is.EqualTo(Array.IndexOf(start, feature.Id) >= 0), feature.Id);
            }

            Assert.That(availability.AnyAvailable(FeatureGroup.Lifts), Is.True);
            Assert.That(availability.AnyAvailable(FeatureGroup.FoodAndDrink), Is.False);
            Assert.That(availability.AnyAvailable(Features.Bar, Features.Slopes), Is.True);
            Assert.That(availability.AnyAvailable(Features.Bar, Features.Dancing), Is.False);
        }

        [Test]
        public void Unlock_makes_a_locked_feature_available_and_signals_once()
        {
            var availability = new FeatureAvailability(FeatureStartingSet.Of(Features.ButtonLift));
            var signals = new List<string>();
            availability.Changed += signals.Add;

            Assert.That(availability.MakeAvailable(Features.DetachableChairLift), Is.True);

            Assert.That(availability.IsAvailable(Features.DetachableChairLift), Is.True);
            Assert.That(signals, Is.EqualTo(new[] { Features.DetachableChairLift }));
        }

        [Test]
        public void Repeat_unlock_changes_nothing_and_signals_nothing()
        {
            var availability = new FeatureAvailability(FeatureStartingSet.Of(Features.TBarLift));
            var signals = 0;
            availability.Changed += _ => signals++;

            Assert.That(availability.MakeAvailable(Features.TBarLift), Is.False);

            Assert.That(availability.IsAvailable(Features.TBarLift), Is.True);
            Assert.That(availability.Count, Is.EqualTo(1));
            Assert.That(signals, Is.Zero);
        }

        [Test]
        public void Unknown_ids_are_rejected_or_locked()
        {
            var availability = new FeatureAvailability();
            Assert.Throws<ArgumentException>(() => availability.MakeAvailable("lift.rocket"));
            Assert.Throws<ArgumentException>(() => FeatureStartingSet.Of("lift.rocket"));
            Assert.That(availability.IsAvailable("lift.rocket"), Is.False);
            Assert.That(availability.IsAvailable(null), Is.False);
        }

        [Test]
        public void Same_history_gives_the_same_state()
        {
            FeatureAvailability Play()
            {
                var a = new FeatureAvailability(FeatureStartingSet.Of(Features.ButtonLift, Features.Slopes));
                a.MakeAvailable(Features.Bar);
                a.MakeAvailable(Features.LuxuriousHotel);
                a.MakeAvailable(Features.Bar);
                return a;
            }

            var first = Play();
            var second = Play();
            foreach (var feature in FeatureCatalogue.All)
            {
                Assert.That(first.IsAvailable(feature.Id), Is.EqualTo(second.IsAvailable(feature.Id)), feature.Id);
            }
        }
    }
}
