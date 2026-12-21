using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Mogul.UI.MainMenu
{
    /// <summary>
    /// What the New game screen shows about one catalogue map (spec map-selection "One card per map"). The UI cannot see
    /// the map catalogue (Presentation), so the main menu keeps a copy of these facts (<see cref="MapCardSource"/>),
    /// written from the catalogue by Mogul ▸ Refresh main menu map cards; loading the catalogue itself would load
    /// every map's terrain into the menu.
    /// </summary>
    [Serializable]
    public sealed class MapCard
    {
        public string Id;

        public string Name;

        public string Description;

        /// <summary>The card picture, rendered from the map's start view; null shows the plain picture well.</summary>
        public Texture2D Preview;

        /// <summary>The difficulty hint: "Easy", "Normal" or "Hard".</summary>
        public string Difficulty;

        /// <summary>Valley floor altitude in metres.</summary>
        public float ValleyFloor;

        /// <summary>Summit altitude in metres.</summary>
        public float Summit;

        /// <summary>The climate preset: degrees added to every temperature.</summary>
        public float TemperatureOffset;

        /// <summary>The climate preset: factor on precipitation.</summary>
        public float PrecipitationFactor = 1f;

        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        /// <summary>"Valley 800 m · Summit 1,950 m".</summary>
        public static string AltitudeText(float valleyFloor, float summit) =>
            "Valley " + Metres(valleyFloor) + " · Summit " + Metres(summit);

        /// <summary>
        /// The climate in words, with the temperature offset when there is one: "Alpine" (neutral), "Mild, wet · +1.5 °C",
        /// "Cold, snowy · −2 °C". Mild or cold from ±1 °C; wet (when mild) or snowy from 10 % more precipitation, dry from 10 % less.
        /// </summary>
        public static string ClimateText(float temperatureOffset, float precipitationFactor)
        {
            var words = temperatureOffset >= 1f ? "Mild" : temperatureOffset <= -1f ? "Cold" : "Alpine";
            if (precipitationFactor >= 1.1f)
            {
                words += temperatureOffset > 0f ? ", wet" : ", snowy";
            }
            else if (precipitationFactor <= 0.9f)
            {
                words += ", dry";
            }

            if (Mathf.Abs(temperatureOffset) < 0.05f)
            {
                return words;
            }

            var magnitude = Mathf.Abs(temperatureOffset).ToString("0.#", Invariant);
            return words + " · " + (temperatureOffset > 0f ? "+" : "\u2212") + magnitude + " °C";
        }

        /// <summary>"Difficulty: Easy".</summary>
        public static string DifficultyText(string difficulty) => "Difficulty: " + (string.IsNullOrEmpty(difficulty) ? "Normal" : difficulty);

        private static string Metres(float altitude) => Mathf.RoundToInt(altitude).ToString("N0", Invariant) + " m";

        public override string ToString() => $"{Id} ({Name})";
    }

    /// <summary>Gives the New game screen its map cards (the main menu's bridge to the map catalogue).</summary>
    public interface IMapCardSource
    {
        /// <summary>One card per catalogue map, in catalogue order.</summary>
        IReadOnlyList<MapCard> Cards { get; }

        /// <summary>The id of the map selected when the screen opens (the base map).</summary>
        string DefaultId { get; }
    }

    /// <summary>What Start begins a new game with: the map, the mode and difficulty (and scenario), and the resort name.</summary>
    public sealed class NewGameSetup
    {
        public NewGameSetup(string mapId, Mogul.Simulation.Setup.GameSetup game = null, string resortName = null)
        {
            MapId = mapId;
            Game = game;
            ResortName = resortName;
        }

        /// <summary>The resort's name, normalised (resort-identity rules); null for the default "New Resort".</summary>
        public string ResortName { get; }

        /// <summary>The chosen map's catalogue id; null for the default map.</summary>
        public string MapId { get; }

        /// <summary>The chosen mode and difficulty (game-play-new-game-setup design §1); null for Career, Normal.</summary>
        public Mogul.Simulation.Setup.GameSetup Game { get; }
    }

    /// <summary>A source with fixed cards (tests, and a menu without a catalogue).</summary>
    public sealed class FixedMapCardSource : IMapCardSource
    {
        public FixedMapCardSource(IReadOnlyList<MapCard> cards, string defaultId)
        {
            Cards = cards ?? Array.Empty<MapCard>();
            DefaultId = defaultId;
        }

        public IReadOnlyList<MapCard> Cards { get; }

        public string DefaultId { get; }
    }
}
