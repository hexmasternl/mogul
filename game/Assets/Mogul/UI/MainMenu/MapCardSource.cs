using System.Collections.Generic;
using UnityEngine;

namespace Mogul.UI.MainMenu
{
    /// <summary>
    /// The New game screen's map cards in the MainMenu scene (game-play-map-selection design §8), next to the
    /// <see cref="MainMenuController"/>. It holds a copy of each catalogue map's card facts and preview, written from
    /// <c>Content/Maps/MapCatalogue.asset</c> by Mogul ▸ Refresh main menu map cards (<c>MainMenuMapCards</c>), so the
    /// menu never loads the maps' terrain; <c>MainMenuMapCardsTests</c> fails when the copy and the catalogue differ.
    /// </summary>
    public sealed class MapCardSource : MonoBehaviour, IMapCardSource
    {
        [SerializeField] private List<MapCard> _cards = new List<MapCard>();

        [Tooltip("The map selected when the New game screen opens (the base map).")]
        [SerializeField] private string _defaultId = "base";

        public IReadOnlyList<MapCard> Cards => _cards;

        public string DefaultId => _defaultId;

        /// <summary>Replaces the cards (the editor refresh writes them from the catalogue).</summary>
        public void SetCards(IEnumerable<MapCard> cards, string defaultId)
        {
            _cards = new List<MapCard>(cards);
            _defaultId = defaultId;
        }
    }
}
