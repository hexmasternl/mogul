using Mogul.Simulation.Grooming;
using Mogul.UI.Details;
using Mogul.UI.Hud;
using NUnit.Framework;
using UnityEngine.UIElements;
using static Mogul.Tests.Grooming.GroomingTestWorld;

namespace Mogul.Tests.Grooming
{
    /// <summary>object-details-panel "Groomers in the garage panel" and "Make winch groomer" (task 4.3).</summary>
    public sealed class GarageGroomerRowsTests
    {
        private static ConfirmDialog Dialog()
        {
            var root = new VisualElement();
            root.Add(new Label { name = "details-confirm-message" });
            root.Add(new Button { name = "details-confirm-ok" });
            root.Add(new Button { name = "details-confirm-cancel" });
            return new ConfirmDialog(root);
        }

        private static int GarageId(Mogul.Simulation.Session.GameSession session) => session.ServiceBuildings.All[0].Id;

        [Test]
        public void AtNight_OneGroomerGroomsASlope_TheOtherIsAtTheGarage()
        {
            var session = NightRunStepTests.Resort(1, out var slopes);
            session.Grooming.Step(At(12, 3, 18, 59), At(12, 3, 19));
            var leg = session.Grooming.CurrentRun.RouteOf(GarageId(session), 0).Legs[0];
            session.Calendar.Set((long)((leg.ArriveSeconds + leg.GroomEndSeconds) * 0.5));

            var panel = new GarageDetailsContent(() => session, GarageId(session), Dialog());
            panel.Refresh();

            Assert.That(panel.GroomerCount, Is.EqualTo(2));
            Assert.That(panel.GroomerText(0), Is.EqualTo("Standard groomer: Grooming Slope " + slopes[0].Id));
            Assert.That(panel.GroomerText(1), Is.EqualTo("Standard groomer: At the garage"));

            session.Calendar.Set((long)leg.ArriveSeconds - 10);
            panel.Refresh();
            Assert.That(panel.GroomerText(0), Is.EqualTo("Standard groomer: Driving to Slope " + slopes[0].Id), "the rows update while open");
        }

        [Test]
        public void BeforeTheInvention_NoMakeWinchGroomerButton()
        {
            var session = NightRunStepTests.Resort(0, out _);
            var panel = new GarageDetailsContent(() => session, GarageId(session), Dialog());
            panel.Refresh();

            Assert.That(panel.WinchButtonOf(0).resolvedStyle.display == DisplayStyle.None || panel.WinchButtonOf(0).style.display == DisplayStyle.None, Is.True);
            Assert.That(panel.WinchButtonOf(1).style.display.value, Is.EqualTo(DisplayStyle.None));
        }

        [Test]
        public void AfterTheInvention_EachStandardGroomerOffersTheConversion_WithConfirmAndCancel()
        {
            var session = NightRunStepTests.Resort(0, out _);
            session.Research.Invent(GroomingRules.GroomingBasicsResearchId);
            session.Research.Invent(GroomingRules.WinchResearchId);
            var dialog = Dialog();
            var panel = new GarageDetailsContent(() => session, GarageId(session), dialog);
            panel.Refresh();

            for (var i = 0; i < 2; i++)
            {
                Assert.That(panel.WinchButtonOf(i).style.display.value, Is.EqualTo(DisplayStyle.Flex));
                StringAssert.Contains(HudFormat.Taler(40_000), panel.WinchButtonOf(i).text);
                Assert.That(panel.WinchButtonOf(i).ClassListContains("details-panel__button"), Is.True, "a 44 px hit target");
            }

            var balance = session.BalanceTaler;

            panel.AskWinchFor(0);
            Assert.That(dialog.IsOpen, Is.True, "Confirm or Cancel is asked");
            StringAssert.Contains(HudFormat.Taler(40_000), dialog.Message.text);

            dialog.Cancel();
            Assert.That(session.Grooming.KindOf(GarageId(session), 0), Is.EqualTo(GroomerKind.Standard), "Cancel changes nothing");
            Assert.That(session.BalanceTaler, Is.EqualTo(balance));
        }

        [Test]
        public void Confirm_ConvertsTheGroomer()
        {
            var session = NightRunStepTests.Resort(0, out _);
            session.Research.Invent(GroomingRules.GroomingBasicsResearchId);
            session.Research.Invent(GroomingRules.WinchResearchId);
            var dialog = Dialog();
            var panel = new GarageDetailsContent(() => session, GarageId(session), dialog);
            panel.Refresh();
            var balance = session.BalanceTaler;

            panel.AskWinchFor(1);
            Assert.That(dialog.IsOpen, Is.True);
            dialog.Cancel();
            Assert.That(session.Grooming.KindOf(GarageId(session), 1), Is.EqualTo(GroomerKind.Standard));
            panel.AskWinchFor(1);
            dialog.Confirm();

            Assert.That(session.Grooming.KindOf(GarageId(session), 1), Is.EqualTo(GroomerKind.Winch));
            Assert.That(session.BalanceTaler, Is.EqualTo(balance - 40_000));
            Assert.That(panel.GroomerText(1), Is.EqualTo("Winch groomer: At the garage"));
            Assert.That(panel.WinchButtonOf(1).style.display.value, Is.EqualTo(DisplayStyle.None));
        }
    }
}
