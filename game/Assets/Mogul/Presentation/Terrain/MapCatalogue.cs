using System;
using System.Collections.Generic;
using Mogul.Presentation.Viewing;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Viewing;
using UnityEngine;

namespace Mogul.Presentation.Terrain
{
    /// <summary>The difficulty hint a map shows on the New game screen (spec map-catalogue).</summary>
    public enum MapDifficulty
    {
        Easy = 0,
        Normal = 1,
        Hard = 2,
    }

    /// <summary>
    /// One shipped map (game-play-map-selection design §3): what the New game screen shows about it, the committed map
    /// with the generator settings that made it (which carry its altitude profile and climate preset), its named play
    /// areas with the start area, and the camera view a new game opens with. Every map lives in its own folder
    /// <c>Content/Maps/&lt;Folder&gt;/</c> with the same files as the base map's.
    /// </summary>
    [Serializable]
    public sealed class MapEntry
    {
        [Tooltip("Stable id, stored in every save's header (the base map's is 'base').")]
        public string Id;

        public string Name;

        [TextArea(2, 4)] public string Description;

        [Tooltip("The card picture, rendered from the start view by Mogul ▸ Generate map….")]
        public Texture2D Preview;

        public MapDifficulty Difficulty = MapDifficulty.Normal;

        [Tooltip("The committed map (BaseMap.asset in the map's folder).")]
        public BaseMapDefinition Map;

        [Tooltip("The seed and generator settings the map is made from; they carry its altitude profile and climate preset.")]
        public BaseMapSettingsAsset Settings;

        [Tooltip("The map's named areas, its start area and the reveal order.")]
        public PlayAreaSettingsAsset PlayAreas;

        [Tooltip("The camera view a new game on this map opens with.")]
        public CameraView StartView = new CameraView(new Unity.Mathematics.float2(1980f, 1000f), 0f, 25f, 450f);

        /// <summary>The map's altitude profile, from its generator settings (the committed map's when no settings are set).</summary>
        public MapProfile Profile =>
            Settings != null && Settings.Settings?.Profile != null ? Settings.Settings.Profile
            : Map != null ? Map.Profile : MapProfile.Base;

        /// <summary>The map's climate preset (part of its profile).</summary>
        public ClimatePreset Climate => Profile.Climate;

        public override string ToString() => $"{Id} ({Name})";
    }

    /// <summary>
    /// The maps the game ships (<c>Content/Maps/MapCatalogue.asset</c>, game-play-map-selection design §3, spec
    /// map-catalogue). A new game picks one by id; the save header stores that id. Adding a map is content work: a
    /// settings asset, a generator run (Mogul ▸ Generate map…) and an entry here.
    /// </summary>
    [CreateAssetMenu(menuName = "Mogul/Map catalogue", fileName = "MapCatalogue")]
    public sealed class MapCatalogue : ScriptableObject
    {
        public const string AssetPath = "Assets/Mogul/Content/Maps/MapCatalogue.asset";

        /// <summary>The base map's id: the map every game used before the catalogue, and the default.</summary>
        public const string BaseId = "base";

        /// <summary>The id saves made before the catalogue carry for the base map (the definition asset's name).</summary>
        public const string LegacyBaseId = "BaseMap";

        public List<MapEntry> Maps = new List<MapEntry>();

        /// <summary>The entry with <paramref name="id"/> (a legacy base-map id counts as <see cref="BaseId"/>), or null.</summary>
        public MapEntry Find(string id)
        {
            id = CanonicalId(id);
            foreach (var entry in Maps)
            {
                if (entry != null && string.Equals(entry.Id, id, StringComparison.Ordinal))
                {
                    return entry;
                }
            }

            return null;
        }

        /// <summary>The entry with <paramref name="id"/>, the base map's when the id is empty, or null for an unknown id.</summary>
        public MapEntry Resolve(string id) => string.IsNullOrEmpty(id) ? Default : Find(id);

        /// <summary>The base map's entry, or the first one when the catalogue has no base map.</summary>
        public MapEntry Default => Find(BaseId) ?? (Maps.Count > 0 ? Maps[0] : null);

        /// <summary>The entry whose committed map is <paramref name="map"/>, or null.</summary>
        public MapEntry EntryFor(BaseMapDefinition map)
        {
            if (map == null)
            {
                return null;
            }

            foreach (var entry in Maps)
            {
                if (entry != null && entry.Map == map)
                {
                    return entry;
                }
            }

            return null;
        }

        /// <summary>
        /// The id as the catalogue knows it: saves from before the catalogue name the base map by its asset name
        /// ("BaseMap"), which is the base map's id <see cref="BaseId"/>.
        /// </summary>
        public static string CanonicalId(string id) => id == LegacyBaseId ? BaseId : id;

        /// <summary>Whether two map ids name the same map (a legacy base-map id equals <see cref="BaseId"/>).</summary>
        public static bool SameId(string a, string b) => string.Equals(CanonicalId(a), CanonicalId(b), StringComparison.Ordinal);
    }
}
