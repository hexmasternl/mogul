using System.Collections;
using System.Collections.Generic;
using System.Text;
using Mogul.Presentation.Session;
using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Viewing;
using Mogul.UI.Details;
using Mogul.UI.Hud;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>
    /// Every text input shares one look: 44 px tall, text left-aligned and vertically centred, a 3 px brand border on
    /// focus without moving the text (text-input-style spec; game-ui-text-input-alignment tasks 3.1, 3.2).
    /// </summary>
    public sealed class TextInputStyleTests : HudFixture
    {
        private static ResortMenuController Menu => GameUi.ResortMenu;

        private static IEnumerator Settle() { yield return new WaitForSecondsRealtime(0.3f); }

        private static VisualElement Input(TextField field) =>
            field.Q(className: "unity-base-text-field__input") ?? field.Q(className: "unity-text-field__input");

        /// <summary>The element that draws the typed text and the placeholder.</summary>
        private static TextElement Text(TextField field)
        {
            var input = Input(field);
            return input.Q<TextElement>(className: "unity-text-element--inner-input-field-component") ?? input.Q<TextElement>();
        }

        private static string Hierarchy(VisualElement element, int depth = 0, StringBuilder text = null)
        {
            text ??= new StringBuilder();
            text.Append(' ', depth * 2).Append(element.GetType().Name).Append(" .").Append(string.Join(" .", element.GetClasses()))
                .Append("  ").Append(element.worldBound).Append(" dir=").Append(element.resolvedStyle.flexDirection).Append('\n');
            foreach (var child in element.hierarchy.Children())
            {
                Hierarchy(child, depth + 1, text);
            }

            return text.ToString();
        }

        private static void AssertCentred(TextField field, string what)
        {
            var input = Input(field);
            var text = Text(field);
            Assert.IsNotNull(input, what + ": the input part");
            Assert.IsNotNull(text, what + ": the inner text element\n" + Hierarchy(field));
            var box = input.worldBound;
            var inner = text.worldBound;
            var dump = "\n" + Hierarchy(field);
            Assert.That(box.height, Is.GreaterThanOrEqualTo(44f - 0.01f), what + ": input height" + dump);
            Assert.That(inner.center.y, Is.EqualTo(box.center.y).Within(1f), what + ": text centred vertically" + dump);
            var left = box.xMin + input.resolvedStyle.borderLeftWidth + input.resolvedStyle.paddingLeft;
            Assert.That(inner.xMin, Is.EqualTo(left).Within(1f), what + ": text starts at the left padding" + dump);
            Assert.AreEqual(TextAnchor.MiddleLeft, text.resolvedStyle.unityTextAlign, what + ": left-aligned, middle" + dump);
        }

        private IEnumerator AssertFocusKeepsTheText(TextField field, string what)
        {
            var input = Input(field);
            var text = Text(field);
            var before = input.worldBound;
            var textBefore = text.worldBound;
            Assert.AreEqual(1f, input.resolvedStyle.borderTopWidth, 0.01f, what + ": idle border");
            field.Focus();
            yield return Frames(3);
            Assert.IsTrue(field.focusController.focusedElement is VisualElement focused
                          && (focused == field || field.Contains(focused)), what + ": focused");
            var after = input.worldBound;
            Assert.AreEqual(before.width, after.width, 0.01f, what + ": outer width unchanged");
            Assert.AreEqual(before.height, after.height, 0.01f, what + ": outer height unchanged");
            Assert.AreEqual(3f, input.resolvedStyle.borderTopWidth, 0.01f, what + ": 3 px focus border");
            Assert.AreEqual(3f, input.resolvedStyle.borderLeftWidth, 0.01f, what + ": 3 px focus border");
            Assert.That(Vector2.Distance(textBefore.position, text.worldBound.position), Is.LessThanOrEqualTo(1f), what + ": the text stays put");
            field.Blur();
            yield return Frames(2);
        }

        private IEnumerator OpenFromTheMenu(string entryId)
        {
            Click(Menu.Pill, touch: true);
            yield return Settle();
            Assert.IsTrue(Menu.IsOpen, "the menu opened");
            Click(Menu.EntryButton(entryId), touch: true);
            yield return Settle();
        }

        private IEnumerator StartGame()
        {
            yield return NewGame();
            UseClearedScreenSize(1920, 1080);
            yield return Frames(3);
        }

        [UnityTest]
        public IEnumerator ResortName_IsCentred_AndKeepsItsPlaceOnFocus()
        {
            yield return StartGame();
            yield return OpenFromTheMenu(ResortMenuController.SettingsId);
            var field = GameUi.ResortSettings.NameField;
            Debug.Log("TextField hierarchy (game-ui-text-input-alignment 1.1):\n" + Hierarchy(field));
            field.Blur();
            yield return Frames(3);
            AssertCentred(field, "resort name");
            yield return AssertFocusKeepsTheText(field, "resort name");
        }

        [UnityTest]
        public IEnumerator LiftPassPrices_AreLeftAligned_Centred_AndKeepTheirPlaceOnFocus()
        {
            yield return StartGame();
            yield return OpenFromTheMenu(LiftPassesPanel.EntryId);
            Assert.IsTrue(GameUi.LiftPasses.IsOpen, "the panel opened");
            foreach (var type in Mogul.Simulation.Economy.PassPrices.Types)
            {
                var field = GameUi.LiftPasses.PriceField(type.Id);
                AssertCentred(field, type.Id);
                yield return AssertFocusKeepsTheText(field, type.Id);
            }
        }

        [UnityTest]
        public IEnumerator NightlyPrice_IsCentred_AndKeepsItsPlaceOnFocus()
        {
            yield return StartGame();
            var session = SimulationRunner.Current.Session;
            var hotel = session.AddHotel(HotelCatalogue.IdOf(HotelSize.Small, HotelVariant.Regular), 18);
            Assert.IsTrue(WorldSelectionHub.Select(new SelectionTarget(SelectionKind.Hotel, hotel.Id)));
            yield return Frames(3);
            var content = (AccommodationDetailsContent)GameUi.Details.Content;
            AssertCentred(content.PriceField, "nightly price");
            yield return AssertFocusKeepsTheText(content.PriceField, "nightly price");
        }

        [UnityTest]
        public IEnumerator AnEmptyField_CentresItsPlaceholder()
        {
            yield return StartGame();
            yield return OpenFromTheMenu(ResortMenuController.SettingsId);
            var field = GameUi.ResortSettings.NameField;
            field.Blur();
            field.textEdition.placeholder = "Resort name";
            field.value = string.Empty;
            yield return Frames(3);
            Assert.AreEqual(string.Empty, field.value);
            AssertCentred(field, "placeholder");
        }
    }
}
