using System.Linq;
using Mogul.Editor.Maps;
using Mogul.Presentation.Terrain;
using Mogul.UI.MainMenu;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.UIElements;

namespace Mogul.Tests.Terrain
{
    /// <summary>
    /// The New game screen built from the main menu's UXML with the catalogue's cards, edit mode (game-play-map-selection
    /// 4.1; spec map-selection "One card per map", "Choosing a map"). The menu, Start and the layout run in play mode
    /// (NewGameMenuTests).
    /// </summary>
    public sealed class NewGamePanelTests
    {
        private static MapCatalogue Catalogue => AssetDatabase.LoadAssetAtPath<MapCatalogue>(MapCatalogue.AssetPath);

        private static (VisualElement Root, NewGamePanel Panel) Open()
        {
            var root = Mogul.Tests.Achievements.AchievementsPanelTests.Menu();
            var catalogue = Catalogue;
            var panel = new NewGamePanel(root, new FixedMapCardSource(MainMenuMapCards.CardsOf(catalogue), MainMenuMapCards.DefaultIdOf(catalogue)));
            panel.Open();
            return (root, panel);
        }

        [Test]
        public void IsHiddenUntilOpened_WithTitleBackAndStart()
        {
            var root = Mogul.Tests.Achievements.AchievementsPanelTests.Menu();
            var panel = new NewGamePanel(root, new FixedMapCardSource(MainMenuMapCards.CardsOf(Catalogue), MapCatalogue.BaseId));
            Assert.IsFalse(panel.IsOpen);
            Assert.AreEqual(DisplayStyle.None, panel.Container.style.display.value);

            panel.Open();

            Assert.IsTrue(panel.IsOpen);
            Assert.AreEqual(DisplayStyle.Flex, panel.Container.style.display.value);
            Assert.AreEqual(NewGamePanel.Title, root.Q<Label>("new-game-title").text);
            Assert.AreEqual("Back", panel.BackButton.text);
            Assert.AreEqual("Start", panel.StartButton.text);
        }

        [Test]
        public void ListsOneCardPerCatalogueMap_InCatalogueOrder()
        {
            var (_, panel) = Open();
            var ids = Catalogue.Maps.Select(m => m.Id).ToArray();
            CollectionAssert.AreEqual(ids, panel.Maps.Cards.Select(c => c.Map.Id).ToArray());
            Assert.AreEqual(ids.Length, panel.Maps.List.contentContainer.childCount, "one card element per map");
            Assert.GreaterOrEqual(ids.Length, 3, "base, low range and glacier range");
        }

        [Test]
        public void EveryCard_ShowsPreviewNameDescriptionClimateDifficultyAndAltitudes_AsText()
        {
            var (_, panel) = Open();
            foreach (var card in panel.Maps.Cards)
            {
                var entry = Catalogue.Find(card.Map.Id);
                Assert.AreSame(entry.Preview, card.Map.Preview, card.Map.Id);
                Assert.IsNotNull(card.Preview.style.backgroundImage.value.texture, card.Map.Id + " preview shown");
                Assert.AreEqual(entry.Name, card.Name.text);
                Assert.AreEqual(entry.Description, card.Description.text);
                Assert.AreEqual(MapCard.ClimateText(entry.Climate.TemperatureOffset, entry.Climate.PrecipitationFactor), card.Climate.text);
                Assert.AreEqual("Difficulty: " + entry.Difficulty, card.Difficulty.text);
                Assert.AreEqual(MapCard.AltitudeText(entry.Profile.ValleyFloor, entry.Profile.Summit), card.Altitudes.text);
                Assert.IsTrue(card.Root.ClassListContains("mogul-button"), "the whole card is a button (tap or click selects)");
            }
        }

        [Test]
        public void Texts_UseUnitsAndWords()
        {
            Assert.AreEqual("Valley 800 m · Summit 1,950 m", MapCard.AltitudeText(800f, 1950f));
            Assert.AreEqual("Valley 1,200 m · Summit 2,800 m", MapCard.AltitudeText(1200f, 2800f));
            Assert.AreEqual("Alpine", MapCard.ClimateText(0f, 1f));
            Assert.AreEqual("Mild, wet · +1.5 °C", MapCard.ClimateText(1.5f, 1.15f));
            Assert.AreEqual("Cold, snowy · \u22122 °C", MapCard.ClimateText(-2f, 1.1f));
            Assert.AreEqual("Difficulty: Easy", MapCard.DifficultyText("Easy"));
        }

        [Test]
        public void OnOpen_TheBaseMapIsSelected_AndNoOtherCard()
        {
            var (_, panel) = Open();
            Assert.AreEqual(MapCatalogue.BaseId, panel.Maps.SelectedId);
            Assert.AreEqual(MapCatalogue.BaseId, panel.Setup.MapId);
            foreach (var card in panel.Maps.Cards)
            {
                var selected = card.Map.Id == MapCatalogue.BaseId;
                Assert.AreEqual(selected, card.IsSelected, card.Map.Id);
                Assert.AreEqual(selected, card.Root.ClassListContains(MapCardList.SelectedClass), card.Map.Id + " ring");
                Assert.AreEqual(selected ? DisplayStyle.Flex : DisplayStyle.None, card.Check.style.display.value, card.Map.Id + " check mark");
            }
        }

        [Test]
        public void SelectingTheGlacierRange_MovesTheRingAndCheck_AndReopeningSelectsBaseAgain()
        {
            var (_, panel) = Open();
            Assert.IsTrue(panel.Maps.Select("glacier-range"));

            var glacier = panel.Maps.CardOf("glacier-range");
            var baseCard = panel.Maps.CardOf(MapCatalogue.BaseId);
            Assert.IsTrue(glacier.IsSelected && glacier.Root.ClassListContains(MapCardList.SelectedClass));
            Assert.AreEqual(DisplayStyle.Flex, glacier.Check.style.display.value, "a check mark, not colour alone");
            Assert.IsFalse(baseCard.IsSelected || baseCard.Root.ClassListContains(MapCardList.SelectedClass));
            Assert.AreEqual("glacier-range", panel.Setup.MapId);

            panel.Close();
            panel.Open();
            Assert.AreEqual(MapCatalogue.BaseId, panel.Maps.SelectedId, "the base map is selected each time the screen opens");
        }

        [Test]
        public void Move_StepsTheSelection_ClampedAtTheEnds()
        {
            var (_, panel) = Open();
            var ids = panel.Maps.Cards.Select(c => c.Map.Id).ToList();
            var start = ids.IndexOf(MapCatalogue.BaseId);
            panel.Maps.Move(1);
            Assert.AreEqual(ids[System.Math.Min(start + 1, ids.Count - 1)], panel.Maps.SelectedId);
            for (var i = 0; i < ids.Count + 2; i++)
            {
                panel.Maps.Move(-1);
            }

            Assert.AreEqual(ids[0], panel.Maps.SelectedId);
            for (var i = 0; i < ids.Count + 2; i++)
            {
                panel.Maps.Move(1);
            }

            Assert.AreEqual(ids[ids.Count - 1], panel.Maps.SelectedId);
        }

        [Test]
        public void StartRaisesTheSetup_AndBackCloses()
        {
            var (_, panel) = Open();
            NewGameSetup started = null;
            var closed = 0;
            panel.StartRequested += s => started = s;
            panel.Closed += () => closed++;
            panel.Next(); // Career: the setup step
            panel.Maps.Select("low-range");

            panel.Confirm();
            Assert.IsNotNull(started);
            Assert.AreEqual("low-range", started.MapId);

            panel.Back(); // to the mode step
            Assert.AreEqual(0, closed);
            panel.Back();
            Assert.AreEqual(1, closed);
            Assert.IsFalse(panel.IsOpen);
        }

        [Test]
        public void WithoutCards_StartBeginsOnTheDefaultMap()
        {
            var root = Mogul.Tests.Achievements.AchievementsPanelTests.Menu();
            var panel = new NewGamePanel(root, null);
            panel.Open();
            Assert.IsEmpty(panel.Maps.Cards);
            Assert.IsNull(panel.Setup.MapId, "null: the Game scene loads the default map");
        }

        // ---- the main menu's copy of the catalogue's card facts ----

        [Test]
        public void TheMainMenuScene_HoldsCardsMatchingTheCatalogue()
        {
            var scene = EditorSceneManager.OpenScene(MainMenuMapCards.MainMenuScenePath, OpenSceneMode.Additive);
            try
            {
                var source = MainMenuMapCards.FindIn(scene);
                Assert.IsNotNull(source, "a MapCardSource next to the MainMenuController");
                var expected = MainMenuMapCards.CardsOf(Catalogue);
                Assert.AreEqual(expected.Count, source.Cards.Count, "run Mogul ▸ Refresh main menu map cards");
                for (var i = 0; i < expected.Count; i++)
                {
                    var e = expected[i];
                    var a = source.Cards[i];
                    var stale = "stale card " + e.Id + ": run Mogul ▸ Refresh main menu map cards";
                    Assert.AreEqual(e.Id, a.Id, stale);
                    Assert.AreEqual(e.Name, a.Name, stale);
                    Assert.AreEqual(e.Description, a.Description, stale);
                    Assert.AreSame(e.Preview, a.Preview, stale);
                    Assert.AreEqual(e.Difficulty, a.Difficulty, stale);
                    Assert.AreEqual(e.ValleyFloor, a.ValleyFloor, 0.01f, stale);
                    Assert.AreEqual(e.Summit, a.Summit, 0.01f, stale);
                    Assert.AreEqual(e.TemperatureOffset, a.TemperatureOffset, 0.001f, stale);
                    Assert.AreEqual(e.PrecipitationFactor, a.PrecipitationFactor, 0.001f, stale);
                }

                Assert.AreEqual(MapCatalogue.BaseId, source.DefaultId);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
