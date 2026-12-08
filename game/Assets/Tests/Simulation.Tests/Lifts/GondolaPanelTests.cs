using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Lifts.Gondola;
using Mogul.Tests.Maintenance;
using Mogul.UI.Details;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine.UIElements;

namespace Mogul.Tests.Lifts
{
    /// <summary>The gondola rows and cabin colour swatches in the lift panel (gondola task 5.4, specs/object-details-panel).</summary>
    public sealed class GondolaPanelTests
    {
        private static Mogul.Simulation.Session.GameSession Session()
        {
            var session = MaintenanceTestWorld.Session();
            session.Maintenance.BreakdownScale = 0;
            return session;
        }

        [Test]
        public void Swatches_AreBigEnoughNamedAndOneIsChecked()
        {
            var session = Session();
            var gondola = GondolaMaintenanceTests.Gondola(session, new float2(800f, 400f));
            var panel = new LiftDetailsContent(() => session, gondola.Id);
            panel.Refresh();

            var block = panel.Gondola;
            Assert.IsNotNull(block);
            Assert.AreEqual(6, block.Swatches.Length);
            for (var i = 0; i < 6; i++)
            {
                var swatch = block.Swatches[i];
                Assert.GreaterOrEqual(swatch.style.minWidth.value.value, 44f);
                Assert.GreaterOrEqual(swatch.style.minHeight.value.value, 44f);
                Assert.AreEqual(GondolaCabinColours.Names[i], swatch.Q<Label>("name").text, "each swatch has its name");
            }

            Assert.AreEqual(0, block.Current);
            Assert.AreEqual(GondolaDetailsBlock.CheckMark, block.Checks[0].text, "the current colour has a check mark");
            Assert.AreEqual(string.Empty, block.Checks[1].text);
        }

        [Test]
        public void TappingTheThirdSwatch_RecoloursEveryCabinAndMovesTheCheck()
        {
            var session = Session();
            var gondola = GondolaMaintenanceTests.Gondola(session, new float2(800f, 400f));
            var panel = new LiftDetailsContent(() => session, gondola.Id);
            panel.Refresh();

            panel.Gondola.Tap(2);

            Assert.AreEqual(2, gondola.CabinColour, "one colour for the lift: every cabin shows it");
            Assert.AreEqual(2, panel.Gondola.Current);
            Assert.AreEqual(GondolaDetailsBlock.CheckMark, panel.Gondola.Checks[2].text);
            Assert.AreEqual(string.Empty, panel.Gondola.Checks[0].text);
            Assert.IsTrue(panel.Gondola.Swatches[2].ClassListContains(GondolaDetailsBlock.CurrentClass));
            Assert.IsFalse(panel.Gondola.Swatches[0].ClassListContains(GondolaDetailsBlock.CurrentClass));
        }

        [Test]
        public void MidStationAndBothWays_AreShown()
        {
            var session = Session();
            var line = new GondolaLiftLine(GondolaLiftCatalogue.Gondola8Id, new float2(800f, 400f), new float2(800f, 2400f),
                new[] { new ChairTower(250f, 16), new ChairTower(500f, 16), new ChairTower(750f, 16), new ChairTower(1250f, 16),
                    new ChairTower(1500f, 16), new ChairTower(1750f, 16) }, 1000f);
            var gondola = session.Lifts.AddGondolaLift(GondolaCablePath.Build(line, session.Field));
            var panel = new LiftDetailsContent(() => session, gondola.Id);
            panel.Refresh();

            StringAssert.StartsWith("Yes", panel.Gondola.MidStationLabel.text);
            Assert.AreEqual(GondolaDetailsBlock.BothWaysText, panel.Gondola.DirectionLabel.text);
            Assert.AreEqual("Gondola 8", panel.Facts.TypeLabel.text, "the type is in the common facts");

            var plain = GondolaMaintenanceTests.Gondola(session, new float2(1600f, 400f));
            var other = new LiftDetailsContent(() => session, plain.Id);
            other.Refresh();
            Assert.AreEqual("No", other.Gondola.MidStationLabel.text);
        }

        [Test]
        public void OtherLifts_HaveNoGondolaRows()
        {
            var session = Session();
            var quad = MaintenanceTestWorld.Detachable(session, new float2(800f, 400f));
            Assert.IsNull(new LiftDetailsContent(() => session, quad.Id).Gondola);
        }
    }
}
