using System.Collections.Generic;
using Mogul.Presentation.Terrain;
using Mogul.UI.MainMenu;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Mogul.Editor.Maps
{
    /// <summary>
    /// Mogul ▸ Refresh main menu map cards (game-play-map-selection 4.1): writes the New game screen's cards in the
    /// MainMenu scene (<see cref="MapCardSource"/>) from the map catalogue. The menu keeps this copy so it never loads
    /// the maps' terrain; run it after changing a catalogue entry's name, description, preview, difficulty or profile
    /// (<c>MainMenuMapCardsTests</c> fails while the copy is stale). Batch mode:
    /// <c>-executeMethod Mogul.Editor.Maps.MainMenuMapCards.Refresh</c>.
    /// </summary>
    public static class MainMenuMapCards
    {
        public const string MainMenuScenePath = "Assets/Mogul/Content/Scenes/MainMenu.unity";

        /// <summary>One card per catalogue map, in catalogue order: its texts, preview, profile altitudes and climate.</summary>
        public static List<MapCard> CardsOf(MapCatalogue catalogue)
        {
            var cards = new List<MapCard>();
            if (catalogue == null)
            {
                return cards;
            }

            foreach (var entry in catalogue.Maps)
            {
                if (entry == null || string.IsNullOrEmpty(entry.Id))
                {
                    continue;
                }

                var profile = entry.Profile;
                cards.Add(new MapCard
                {
                    Id = entry.Id,
                    Name = entry.Name,
                    Description = entry.Description,
                    Preview = entry.Preview,
                    Difficulty = entry.Difficulty.ToString(),
                    ValleyFloor = profile.ValleyFloor,
                    Summit = profile.Summit,
                    TemperatureOffset = profile.Climate.TemperatureOffset,
                    PrecipitationFactor = profile.Climate.PrecipitationFactor,
                });
            }

            return cards;
        }

        /// <summary>The id the New game screen selects on open: the catalogue's default (the base map).</summary>
        public static string DefaultIdOf(MapCatalogue catalogue) =>
            catalogue != null && catalogue.Default != null ? catalogue.Default.Id : MapCatalogue.BaseId;

        [MenuItem("Mogul/Refresh main menu map cards")]
        public static void Refresh()
        {
            var catalogue = AssetDatabase.LoadAssetAtPath<MapCatalogue>(MapCatalogue.AssetPath);
            if (catalogue == null)
            {
                Debug.LogError("No map catalogue at " + MapCatalogue.AssetPath);
                return;
            }

            var open = SceneManager.GetSceneByPath(MainMenuScenePath);
            var scene = open.IsValid() && open.isLoaded ? open : EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Additive);
            try
            {
                var source = FindIn(scene);
                if (source == null)
                {
                    Debug.LogError("The MainMenu scene has no MapCardSource next to its MainMenuController.");
                    return;
                }

                source.SetCards(CardsOf(catalogue), DefaultIdOf(catalogue));
                EditorUtility.SetDirty(source);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log($"Main menu map cards: {source.Cards.Count} written from {MapCatalogue.AssetPath}.");
            }
            finally
            {
                if (!(open.IsValid() && open.isLoaded) && SceneManager.sceneCount > 1)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }

        /// <summary>The scene's <see cref="MapCardSource"/>, or null.</summary>
        public static MapCardSource FindIn(Scene scene)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                var source = root.GetComponentInChildren<MapCardSource>(true);
                if (source != null)
                {
                    return source;
                }
            }

            return null;
        }
    }
}
