using System.Collections;
using System.Linq;
using Mogul.Presentation.Buildings.Lodging;
using Mogul.Presentation.Session;
using Mogul.Simulation.Accommodation.Lodging;
using Mogul.Simulation.Accommodation.Options;
using Mogul.Simulation.Session;
using Mogul.Simulation.Structures;
using Mogul.UI.Details;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>A built chalet's details panel, touch only (game-play-chalets-guesthouses-hostels task 5.4).</summary>
    public sealed class LodgingDetailsTests : HudFixture
    {
        private InputTestFixture _input;

        private static GameSession Session => SimulationRunner.Current.Session;

        private static DetailsPanel Details => GameUi.Details;

        [TearDown]
        public void ResetInput()
        {
            _input?.TearDown();
            _input = null;
        }

        [UnityTest]
        public IEnumerator TouchOnly_OpensAChalet_ReadsIt_AndSwitchesOnTheSauna()
        {
            yield return NewGame();
            _input = new InputTestFixture();
            _input.Setup();
            var touch = InputSystem.AddDevice<Touchscreen>();

            var design = LodgingCatalogue.Get("chalet.medium");
            var spot = LodgingPresenterTests.SpotNearFocus(Session, design, 0f, r => r.IsValid);
            var result = new BuildLodgingCommand(design.Id, spot, 0f).Execute(Session);
            Assert.IsTrue(result.Built, result.Placement.Issue + " " + result.Affordability.Kind);
            yield return Frames(2);

            var view = Object.FindAnyObjectByType<LodgingPresenter>().ViewOf(result.Lodging.Id);
            var picks = view.transform.Find("Picks/Footprint").GetComponent<Collider>();
            var screen = (Vector2)Camera.main.WorldToScreenPoint(picks.bounds.center);
            if (screen.x < 0f || screen.y < 0f || screen.x > Screen.width || screen.y > Screen.height)
            {
                Assert.Inconclusive("the chalet is not on screen");
            }

            _input.BeginTouch(1, screen, queueEventOnly: true, screen: touch);
            yield return null;
            _input.EndTouch(1, screen, queueEventOnly: true, screen: touch);
            yield return Frames(2);
            Assert.IsTrue(Details.IsOpen, "a tap opens the panel");
            var content = Details.Content as AccommodationDetailsContent;
            Assert.IsNotNull(content, "the accommodation panel");
            Assert.AreEqual(new StructureRef(StructureKind.Lodging, result.Lodging.Id), content.Building);
            Assert.AreEqual(4, content.OptionCount);
            Assert.AreEqual("premium, luxury", content.SuitsLabel.text);
            foreach (var label in content.Root.Query<Label>().ToList().Where(Shown)) // the closed demolition confirmation is filled when it opens
            {
                Assert.IsFalse(string.IsNullOrEmpty(label.text), "every value is shown without hovering: " + label.name);
            }

            var sauna = content.SwitchOf(AccommodationOption.Sauna);
            // 44 px by the USS rule; layout snaps to physical pixels at the panel scale, which can shave a fraction off.
            Assert.GreaterOrEqual(sauna.resolvedStyle.height, 43.5f, "a 44 px hit target");
            var balance = Session.BalanceTaler;
            Click(sauna, touch: true);
            yield return Frames(2);
            Assert.IsTrue(Details.Confirm.IsOpen, "a tap on the switch asks first");
            Click(Details.Confirm.ConfirmButton, touch: true);
            yield return null;
            Assert.AreEqual(balance - 60_000, Session.BalanceTaler);
            Assert.AreEqual("On", content.SwitchOf(AccommodationOption.Sauna).text);
            Assert.AreEqual(2, Session.StarsOf(content.Building).Stars, "1 of 4 options keeps a chalet at 2 stars");
            Click(Details.CloseButton, touch: true);
            yield return null;
            Assert.IsFalse(Details.IsOpen);
        }

        /// <summary>Whether <paramref name="element"/> and every parent are displayed.</summary>
        private static bool Shown(VisualElement element)
        {
            for (var e = element; e != null; e = e.parent)
            {
                if (e.style.display == DisplayStyle.None)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
