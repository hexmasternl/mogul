using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Mogul.Tools.Buildings;
using Mogul.Tools.Lifts;
using Mogul.Tools.Services;
using Mogul.UI.Build;
using Mogul.UI.Game;
using Mogul.UI.Settings;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>
    /// The three build pickers at 1280 × 720, at 1440 × 1080 with the largest UI scale and at 21:9, in the Day and Night
    /// themes, on the touch (mobile) platform (game-ui-build-cards task 5.2): every card has the same size, no two cards
    /// overlap, the cards stay inside the picker and the picker and Cancel stay on screen. Each layout is written to
    /// Logs/build-cards-*.png for a person to look at.
    /// </summary>
    public sealed class BuildPickerLayoutReview : HudFixture
    {
        private RenderTexture _texture;

        [UnityTearDown]
        public IEnumerator ReleaseTexture()
        {
            if (_texture != null)
            {
                if (App != null && App.Ui != null && App.Ui.Panel != null)
                {
                    App.Ui.Panel.targetTexture = null;
                }

                Object.Destroy(_texture);
                _texture = null;
            }

            yield return null;
        }

        private static readonly (int Width, int Height, bool LargestScale, string Name)[] Screens =
        {
            (1280, 720, false, "1280x720"),
            (1440, 1080, true, "1440x1080-largest"),
            (2560, 1080, false, "2560x1080"),
        };

        private IEnumerator UseScreen((int Width, int Height, bool LargestScale, string Name) screen, Theme theme)
        {
            var scales = GameSettings.AllowedUiScales;
            var scale = screen.LargestScale ? scales[scales.Count - 1] : 100;
            App.Settings.Set(App.Settings.Current.WithUiScale(scale).WithTheme(theme));
            if (_texture != null)
            {
                App.Ui.Panel.targetTexture = null;
                Object.Destroy(_texture);
            }

            _texture = UseClearedScreenSize(screen.Width, screen.Height);
            yield return Frames(4);
        }

        private static IEnumerator Open(BuildCategory category)
        {
            var menu = GameUi.BuildMenu;
            if (!menu.IsOpen)
            {
                Click(menu.BuildButton);
            }

            yield return null;
            Click(menu.TileOf(category));
            yield return Frames(4);
        }

        private static void CheckLayout(VisualElement root, VisualElement panel, IReadOnlyList<VisualElement> cards, Button cancel, string what)
        {
            var screen = root.panel.visualTree.worldBound;
            Assert.Greater(cards.Count, 0, what);
            var first = cards[0].worldBound.size;
            var scroll = root.Q<ScrollView>();
            var viewport = scroll.contentViewport.worldBound;
            foreach (var card in cards)
            {
                var layout = card.layout.size;
                Assert.AreEqual(BuildCard.Width, layout.x, 1.5f, $"{what}: {card.name} width");
                Assert.AreEqual(BuildCard.Height, layout.y, 1.5f, $"{what}: {card.name} height");
                Assert.AreEqual(first.x, card.worldBound.width, 1.5f, $"{what}: {card.name} same size on screen");
                Assert.AreEqual(first.y, card.worldBound.height, 1.5f, $"{what}: {card.name} same size on screen");
                Assert.GreaterOrEqual(card.worldBound.xMin, viewport.xMin - 0.5f, $"{what}: {card.name} inside the picker");
                Assert.LessOrEqual(card.worldBound.xMax, viewport.xMax + 0.5f, $"{what}: {card.name} inside the picker");
                foreach (var caption in card.Query<Label>(className: "build-card__state-caption").ToList())
                {
                    Assert.LessOrEqual(caption.worldBound.xMax, card.worldBound.xMax + 0.5f, $"{what}: {card.name} caption \"{caption.text}\" stays inside the card");
                }
            }

            for (var i = 0; i < cards.Count; i++)
            {
                for (var j = i + 1; j < cards.Count; j++)
                {
                    AssertNoOverlap(cards[i].worldBound, cards[j].worldBound, $"{what}: {cards[i].name} and {cards[j].name}");
                }
            }

            Assert.LessOrEqual(panel.worldBound.xMax, screen.xMax + 0.5f, what + ": the picker fits the width");
            Assert.LessOrEqual(panel.worldBound.yMax, screen.yMax + 0.5f, what + ": the picker fits the height");
            Assert.GreaterOrEqual(panel.worldBound.yMin, screen.yMin - 0.5f, what + ": the picker fits the height");
            Assert.LessOrEqual(cancel.worldBound.yMax, screen.yMax + 0.5f, what + ": Cancel is on screen");
            Assert.GreaterOrEqual(cancel.layout.height, 44f - 0.5f,
                what + ": Cancel is at least 44 reference pixels");
            AssertNoOverlap(cancel.worldBound, viewport, what + ": Cancel and the cards");
        }

        [UnityTest]
        public IEnumerator EveryPicker_AtEveryScreenAndTheme_HasSameSizeCards_AndNothingOverlaps()
        {
            yield return NewGame(mobile: true);
            var lifts = Object.FindAnyObjectByType<TowLiftBuildTool>();
            var accommodation = Object.FindAnyObjectByType<ApartmentBuildTool>();
            var services = Object.FindAnyObjectByType<ServiceBuildTool>();
            foreach (var screen in Screens)
            {
                foreach (var theme in new[] { Theme.Day, Theme.Night })
                {
                    yield return UseScreen(screen, theme);
                    var name = $"{screen.Name}-{theme.ToString().ToLowerInvariant()}";

                    yield return Open(BuildCategory.Lifts);
                    Assert.IsNotNull(lifts.Picker, name);
                    CheckLayout(lifts.Picker.Root, lifts.Picker.Root.Q("tow-picker"),
                        lifts.Picker.Cards.Select(c => (VisualElement)c.Root).ToList(), lifts.Picker.CancelButton, "lifts " + name);
                    Capture(_texture, "build-cards-lifts-" + name);
                    Click(lifts.Picker.CancelButton);
                    yield return Frames(2);

                    yield return Open(BuildCategory.Accommodation);
                    Assert.IsNotNull(accommodation.Picker, name);
                    CheckLayout(accommodation.Picker.Root, accommodation.Picker.Root.Q("apartment-picker"),
                        accommodation.Picker.AllCards.Cast<VisualElement>().ToList(), accommodation.Picker.CancelButton, "accommodation " + name);
                    Capture(_texture, "build-cards-accommodation-" + name);
                    Click(accommodation.Picker.CancelButton);
                    yield return Frames(2);

                    yield return Open(BuildCategory.Services);
                    Assert.IsNotNull(services.Picker, name);
                    CheckLayout(services.Picker.Root, services.Picker.Root.Q("service-picker"),
                        services.Picker.BuildCards.Select(c => (VisualElement)c.Root).ToList(), services.Picker.CancelButton, "services " + name);
                    Capture(_texture, "build-cards-services-" + name);
                    Click(services.Picker.CancelButton);
                    yield return Frames(2);
                }
            }
        }
    }
}
