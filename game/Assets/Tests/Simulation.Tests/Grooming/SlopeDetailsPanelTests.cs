using Mogul.Simulation.Economy.ResortValue;
using Mogul.UI.Details;
using NUnit.Framework;
using static Mogul.Tests.Grooming.GroomingTestWorld;

namespace Mogul.Tests.Grooming
{
    /// <summary>slope-details "Slope details panel" and "Grooming switch in the panel" (task 4.2).</summary>
    public sealed class SlopeDetailsPanelTests
    {
        [Test]
        public void PanelValues_BlueSlopeBuilt1December_GroomingOff_Today7December()
        {
            var session = Session(At(12, 1, 10));
            var slope = BuildSlope(session);
            Assert.That(slope.Colour, Is.EqualTo(PisteColour.Blue), "15° is blue");
            session.SetSlopeGrooming(slope.Id, false);
            session.Calendar.Set(At(12, 7, 11));

            var panel = new SlopeDetailsContent(() => session, slope.Id);
            panel.Refresh();

            Assert.That(panel.Title, Is.EqualTo("Slope " + slope.Id));
            Assert.That(panel.ColourLabel.text, Is.EqualTo("Blue, currently skis as red"));
            Assert.That(panel.ColourIcon.text, Is.Not.Empty, "an icon next to the word");
            Assert.That(panel.MogulLabel.text, Is.EqualTo("Moguls level 1"));
            Assert.That(panel.DaysLabel.text, Is.EqualTo("6 days"));
            Assert.That(panel.BuiltLabel.text, Is.EqualTo("1 December 2026"));
            Assert.That(panel.AgeLabel.text, Is.EqualTo("6 days"));
            Assert.That(panel.LastGroomedLabel.text, Is.EqualTo("Never"));
            Assert.That(panel.GroomingSwitch.text, Is.EqualTo("Grooming off"));
            Assert.That(panel.GroomingSwitch.ClassListContains(SlopeDetailsContent.SwitchOnClass), Is.False);
            StringAssert.EndsWith(" cm", panel.SnowLabel.text);
        }

        [Test]
        public void FreshlyGroomed_ShowsSmooth_AndYesterdaysDate()
        {
            var session = NightRunStepTests.Resort(1, out var slopes);
            session.Grooming.Step(At(12, 3, 18, 59), At(12, 3, 19));
            session.Grooming.Step(At(12, 3, 19), At(12, 4, 8));
            session.Calendar.Set(At(12, 4, 9));

            var panel = new SlopeDetailsContent(() => session, slopes[0].Id);
            panel.Refresh();

            Assert.That(panel.MogulLabel.text, Is.EqualTo("Smooth"));
            Assert.That(panel.LastGroomedLabel.text, Is.EqualTo("3 December 2026"));
            Assert.That(panel.DaysLabel.text, Is.EqualTo("1 day"));
        }

        [Test]
        public void TheSwitch_TogglesAtOnce_ByTextAndPosition_AndUpdatesLive()
        {
            var session = Session(At(12, 3, 11));
            var slope = BuildSlope(session);
            var panel = new SlopeDetailsContent(() => session, slope.Id);
            panel.Refresh();
            Assert.That(panel.GroomingSwitch.text, Is.EqualTo("Grooming on"));
            Assert.That(panel.GroomingSwitch.ClassListContains(SlopeDetailsContent.SwitchOnClass), Is.True);
            Assert.That(panel.GroomingSwitch.ClassListContains("details-panel__wide-button"), Is.True, "a hit target of at least 44 px");

            panel.ToggleGrooming(); // the switch's click / tap handler: no hover, no confirmation

            Assert.That(panel.GroomingSwitch.text, Is.EqualTo("Grooming off"));
            Assert.That(session.Grooming.Of(slope.Id).GroomingOn, Is.False);
            Assert.That(session.Grooming.Candidates(), Is.Empty, "left out of the next run");

            session.Calendar.Set(At(12, 8, 8));
            panel.Refresh();
            Assert.That(panel.MogulLabel.text, Is.EqualTo("Moguls level 1"), "the morning changes the level while open");
        }

        [Test]
        public void NightResult_GroomingOff_Groomed_AndPlannedTonight()
        {
            // game-play-grooming-order task 5.2: "Panel values" and "Freshly groomed".
            var session = NightRunStepTests.Resort(2, out var slopes);
            session.SetSlopeGrooming(slopes[1].Id, false);
            var on = new SlopeDetailsContent(() => session, slopes[0].Id);
            var off = new SlopeDetailsContent(() => session, slopes[1].Id);

            GroomerDriverTests.Step(session, At(12, 3, 19, 1));
            on.Refresh();
            Assert.That(on.NightResultLabel.text, Is.EqualTo("Tonight: Planned"));

            GroomerDriverTests.Step(session, At(12, 4, 9));
            on.Refresh();
            off.Refresh();
            Assert.That(on.NightResultShown, Is.True);
            Assert.That(on.NightResultLabel.text, Is.EqualTo("Last night: Groomed"));
            Assert.That(on.LastGroomedLabel.text, Is.EqualTo("3 December 2026"));
            Assert.That(off.NightResultLabel.text, Is.EqualTo("Last night: Not groomed – grooming off"));
        }

        [Test]
        public void SkippedSlope_ShowsNoGroomerHadTimeLeft()
        {
            var session = NightRunStepTests.Resort(14, out _);
            GroomerDriverTests.Step(session, At(12, 3, 19, 1));
            var skipped = session.Grooming.CurrentRun.SkippedSlopeIds[0];
            GroomerDriverTests.Step(session, At(12, 4, 9));

            var panel = new SlopeDetailsContent(() => session, skipped);
            panel.Refresh();

            Assert.That(panel.NightResultLabel.text, Is.EqualTo("Last night: Skipped – no groomer had time left"));
        }

        [Test]
        public void NewSlope_ShowsNoNightLine()
        {
            var session = Session(At(12, 3, 11));
            var slope = BuildSlope(session);
            var panel = new SlopeDetailsContent(() => session, slope.Id);
            panel.Refresh();

            Assert.That(panel.NightResultShown, Is.False);
            Assert.That(SlopeDetailsContent.NightResultText(Mogul.Simulation.Grooming.GroomingNightResult.None, false), Is.Null);
            Assert.That(SlopeDetailsContent.NightResultText(Mogul.Simulation.Grooming.GroomingNightResult.NoGarage, false),
                Is.EqualTo("Last night: Skipped – no maintenance garage"));
            Assert.That(SlopeDetailsContent.NightResultText(Mogul.Simulation.Grooming.GroomingNightResult.NeedsWinch, false),
                Is.EqualTo("Last night: Skipped – needs a winch groomer"));
            Assert.That(SlopeDetailsContent.NightResultText(Mogul.Simulation.Grooming.GroomingNightResult.NoDriver, false),
                Is.EqualTo("Last night: Skipped – no mechanic to drive"));
        }

        [Test]
        public void UnknownBuildDate_ShowsUnknown()
        {
            Assert.That(SlopeDetailsContent.ColourText(PisteColour.Black, 2), Is.EqualTo("Black, currently skis as black (moguls)"));
            Assert.That(SlopeDetailsContent.ColourText(PisteColour.Green, 0), Is.EqualTo("Green"));
            Assert.That(SlopeDetailsContent.Unknown, Is.EqualTo("Unknown"));
        }
    }
}
