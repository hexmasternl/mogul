using System.Collections.Generic;
using Mogul.Simulation.Progression;
using NUnit.Framework;

namespace Mogul.Tests.Progression
{
    /// <summary>feature-availability "Feature catalogue" (game-visitor-park-evaluation task 1.1).</summary>
    public sealed class FeatureCatalogueTests
    {
        [Test]
        public void Catalogue_contains_every_required_feature_with_a_unique_id_and_a_name()
        {
            var required = new[]
            {
                Features.ButtonLift, Features.TBarLift, Features.FixedChairLift, Features.DetachableChairLift,
                Features.RegularApartment, Features.LuxuriousApartment, Features.RegularHotel, Features.LuxuriousHotel,
                Features.Restaurant, Features.Bar, Features.Dancing, Features.SkiSchool, Features.MaintenanceGarage,
                Features.RescueStation, Features.MedicalCentre, Features.ParkingLot, Features.Slopes,
            };

            foreach (var id in required)
            {
                var feature = FeatureCatalogue.Find(id);
                Assert.That(feature, Is.Not.Null, id);
                Assert.That(feature.Name, Is.Not.Empty, id);
            }

            var ids = new HashSet<string>();
            foreach (var feature in FeatureCatalogue.All)
            {
                Assert.That(ids.Add(feature.Id), Is.True, "duplicate " + feature.Id);
                Assert.That(feature.Name, Is.Not.Null.And.Not.Empty);
            }
        }

        [Test]
        public void Features_cover_their_build_items()
        {
            Assert.That(FeatureCatalogue.Find(Features.LuxuriousApartment).Covers("apartment.small.luxurious"), Is.True);
            Assert.That(FeatureCatalogue.Find(Features.LuxuriousApartment).Covers("apartment.small.regular"), Is.False);
            Assert.That(FeatureCatalogue.Find(Features.DetachableChairLift).Covers("lift.detachable.six"), Is.True);
            Assert.That(FeatureCatalogue.Find(Features.FixedChairLift).Covers("lift.detachable.six"), Is.False);
            Assert.That(FeatureCatalogue.Find(Features.ParkingLot).Covers("parking-lot"), Is.True);
            Assert.That(FeatureCatalogue.Find(Features.Slopes).ItemPatterns, Is.Empty);
        }

        [Test]
        public void Groups_list_their_features()
        {
            Assert.That(FeatureCatalogue.IdsIn(FeatureGroup.Lifts), Does.Contain(Features.DetachableChairLift));
            Assert.That(FeatureCatalogue.IdsIn(FeatureGroup.FoodAndDrink), Is.EquivalentTo(new[] { Features.Restaurant, Features.Bar, Features.Dancing }));
            Assert.That(FeatureCatalogue.IdsIn(FeatureGroup.Terrain), Is.EquivalentTo(new[] { Features.Slopes }));
        }
    }
}
