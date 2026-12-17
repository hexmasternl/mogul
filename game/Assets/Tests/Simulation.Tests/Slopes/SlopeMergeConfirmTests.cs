using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Slopes;
using Mogul.Tools.Terrain;
using Mogul.UI.Build.Terrain;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Slopes
{
    /// <summary>
    /// The Merge button, its confirmation and the step-bar texts in Draw slope (game-play-slope-merging task 2.4), on the
    /// option the step bar drives; the PlayMode tests tap the same buttons in the Game scene.
    /// </summary>
    public sealed class SlopeMergeConfirmTests
    {
        private static StepAction Action(DrawSlopeOption option, string id)
        {
            foreach (var a in option.Actions)
            {
                if (a.Id == id)
                {
                    return a;
                }
            }

            return null;
        }

        /// <summary>A host down x = 600 and a slope from (450, 1000) bent into it around z 715, on a hill that changes pitch at <paramref name="breakZ"/>.</summary>
        private static DrawSlopeOption Drawn(float breakZ, float above, float below, out Slope host)
        {
            var session = SlopeMergeTests.WithHost(out host, SlopeJunctionColourTests.TwoPitches(breakZ, above, below));
            return SlopeMergeEditTests.Drawn(session, new float2(450f, 1000f), new float2(600f, 700f));
        }

        [Test]
        public void ButtonAppears_WithTheHostsNumber()
        {
            var option = Drawn(650f, 16f, 24f, out var host);
            var merge = Action(option, DrawSlopeOption.MergeActionId);

            Assert.That(merge.IsVisible, Is.True);
            Assert.That(merge.Enabled(), Is.True);
            Assert.That(merge.CurrentLabel, Is.EqualTo("Merge into Slope " + host.Id));
            Assert.That(Action(option, DrawSlopeOption.MergeConfirmActionId).IsVisible, Is.False);
        }

        [Test]
        public void NoCandidate_NoButton()
        {
            var session = SlopeMergeTests.WithHost(out _);
            var option = new DrawSlopeOption(() => session, null, null, null, null);
            option.Tap(new float2(300f, 1000f), 4f);
            option.Tap(new float2(300f, 400f), 4f);
            Assert.That(option.Step, Is.EqualTo(3));

            Assert.That(option.MergeCandidate, Is.Null);
            Assert.That(Action(option, DrawSlopeOption.MergeActionId).IsVisible, Is.False);
        }

        [Test]
        public void BlueIntoRed_Confirmed_IsMergedAndShowsTheRaisedColour()
        {
            var option = Drawn(650f, 16f, 24f, out var host);
            Assert.That(option.MergeCandidate.WayOnColour, Is.EqualTo(PisteColour.Red));

            Action(option, DrawSlopeOption.MergeActionId).Invoke();

            Assert.That(option.MergeConfirmOpen, Is.True, "Above the junction the slope is blue on its own.");
            Assert.That(option.Reason, Is.EqualTo("This slope will become red, because the slope it joins is red below the junction."));
            Assert.That(Action(option, DrawSlopeOption.MergeConfirmActionId).IsVisible, Is.True);
            Assert.That(Action(option, DrawSlopeOption.MergeCancelActionId).IsVisible, Is.True);
            Assert.That(Action(option, DrawSlopeOption.MergeActionId).IsVisible, Is.False);
            Assert.That(option.CanConfirm, Is.False, "The slope cannot be built while the question is open.");
            Assert.That(option.JoinsSlopeId, Is.EqualTo(0), "Not merged yet.");

            Action(option, DrawSlopeOption.MergeConfirmActionId).Invoke();

            Assert.That(option.MergeConfirmOpen, Is.False);
            Assert.That(option.JoinsSlopeId, Is.EqualTo(host.Id));
            Assert.That(option.Plan.Profile.Colour, Is.EqualTo(PisteColour.Blue));
            Assert.That(option.Colour, Is.EqualTo(PisteColour.Red));
            Assert.That(option.DifficultyText, Is.EqualTo("◆ Red (joins Slope " + host.Id + ")"));
            StringAssert.StartsWith("Joins Slope " + host.Id, option.Figures);
            StringAssert.Contains(": blue", option.Figures, "Its own steepness stays on show.");
        }

        [Test]
        public void BlueIntoRed_Cancelled_StaysUnmergedAtItsOldPrice()
        {
            var option = Drawn(650f, 16f, 24f, out _);
            var price = option.Estimate.Quote.TotalTaler;
            var end = option.EndZone;

            Action(option, DrawSlopeOption.MergeActionId).Invoke();
            Action(option, DrawSlopeOption.MergeCancelActionId).Invoke();

            Assert.That(option.MergeConfirmOpen, Is.False);
            Assert.That(option.JoinsSlopeId, Is.EqualTo(0));
            Assert.That(option.EndZone.ZoneId, Is.EqualTo(end.ZoneId));
            Assert.That(option.Bends.Count, Is.EqualTo(1));
            Assert.That(option.Estimate.Quote.TotalTaler, Is.EqualTo(price));
            Assert.That(option.CanUndo, Is.True);
            Assert.That(Action(option, DrawSlopeOption.MergeActionId).IsVisible, Is.True, "Merge is offered again.");
        }

        [Test]
        public void RedIntoBlue_MergesAtOnce_AndStaysRed()
        {
            var option = Drawn(760f, 24f, 16f, out var host);
            Assert.That(option.Plan.Profile.Colour, Is.EqualTo(PisteColour.Red));
            Assert.That(option.MergeCandidate.WayOnColour, Is.EqualTo(PisteColour.Blue));

            Action(option, DrawSlopeOption.MergeActionId).Invoke();

            Assert.That(option.MergeConfirmOpen, Is.False, "No confirmation.");
            Assert.That(option.JoinsSlopeId, Is.EqualTo(host.Id));
            Assert.That(option.Colour, Is.EqualTo(PisteColour.Red));
            Assert.That(option.DifficultyText, Is.EqualTo(SlopeEditText.DifficultyText(PisteColour.Red)));
        }
    }
}
