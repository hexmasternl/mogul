using Mogul.Simulation.Progression;
using Mogul.Tests.Economy.ResortValue;
using NUnit.Framework;

namespace Mogul.Tests.Progression
{
    /// <summary>The feature availability on the session (game-visitor-park-evaluation task 1.3).</summary>
    public sealed class SessionFeatureTests
    {
        [Test]
        public void A_new_game_has_what_research_lets_the_player_build()
        {
            var features = ResortValueServiceTests.NewSession().Features;

            Assert.That(features.IsAvailable(Features.ButtonLift), Is.True);
            Assert.That(features.IsAvailable(Features.TBarLift), Is.True);
            Assert.That(features.IsAvailable(Features.FixedChairLift), Is.True);
            Assert.That(features.IsAvailable(Features.RegularApartment), Is.True);
            Assert.That(features.IsAvailable(Features.Restaurant), Is.True);
            Assert.That(features.IsAvailable(Features.SkiSchool), Is.True);
            Assert.That(features.IsAvailable(Features.MedicalCentre), Is.True);
            Assert.That(features.IsAvailable(Features.ParkingLot), Is.True);
            Assert.That(features.IsAvailable(Features.Slopes), Is.True, "no research locks slopes");
            Assert.That(features.IsAvailable(Features.Chalet), Is.True, "no research locks lodging");

            Assert.That(features.IsAvailable(Features.DetachableChairLift), Is.False);
            Assert.That(features.IsAvailable(Features.LuxuriousApartment), Is.False);
            Assert.That(features.IsAvailable(Features.RegularHotel), Is.False);
            Assert.That(features.IsAvailable(Features.Bar), Is.True, "the Village Pub and the Schnapps Hütte are in the start set");
            Assert.That(features.IsAvailable(Features.Dancing), Is.False);
        }

        [Test]
        public void Inventing_a_project_makes_its_feature_available()
        {
            var session = ResortValueServiceTests.NewSession();
            var signals = 0;
            session.Features.Changed += _ => signals++;

            Assert.That(session.DebugInvent("research.lifts.detachable-quad"), Is.True);

            Assert.That(session.Features.IsAvailable(Features.DetachableChairLift), Is.True);
            Assert.That(signals, Is.EqualTo(1));
        }

        [Test]
        public void Unlocking_a_feature_recomputes_the_resort_value_on_the_next_step()
        {
            var session = ResortValueServiceTests.NewSession();
            session.Step();
            var changes = 0;
            session.ResortValueView.Changed += () => changes++;
            session.Step();
            Assert.That(changes, Is.Zero, "nothing changed yet");

            session.Features.MakeAvailable(Features.DetachableChairLift);
            session.Step();

            Assert.That(changes, Is.EqualTo(1));
        }
    }
}
