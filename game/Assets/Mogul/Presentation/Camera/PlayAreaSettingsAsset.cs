using System;
using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Viewing;
using Unity.Mathematics;
using UnityEngine;

namespace Mogul.Presentation.Viewing
{
    /// <summary>
    /// The map's named areas, the start area and the reveal order (navigation design §11). Outlines are map metres
    /// (x east, y = map z north). The values are placeholders until the user draws the real ones
    /// (<c>Content/Settings/PlayAreaSettings.asset</c>).
    /// </summary>
    [CreateAssetMenu(menuName = "Mogul/Play area settings", fileName = "PlayAreaSettings")]
    public sealed class PlayAreaSettingsAsset : ScriptableObject
    {
        public const string AssetPath = "Assets/Mogul/Content/Settings/PlayAreaSettings.asset";

        [Serializable]
        public sealed class Area
        {
            public string Id;
            public string Name;

            [Tooltip("The closed outline in map metres (x, map z); at least 3 points.")]
            public List<Vector2> Outline = new List<Vector2>();
        }

        public List<Area> Areas = new List<Area>();

        public string StartAreaId = "foot";

        [Tooltip("The areas after the start area, in the order they are revealed by default.")]
        public List<string> RevealOrder = new List<string>();

        public PlayAreaDefinition ToDefinition() => new PlayAreaDefinition(
            Areas.Select(a => new AreaDefinition(a.Id, a.Name, a.Outline.Select(p => new float2(p.x, p.y)).ToArray())),
            StartAreaId,
            RevealOrder);

        /// <summary>Fills in the placeholder areas of the navigation design (rectangles x₁–x₂ × z₁–z₂).</summary>
        public void ResetToPlaceholder()
        {
            Area Rect(string id, string name, float x1, float x2, float z1, float z2) => new Area
            {
                Id = id,
                Name = name,
                Outline = new List<Vector2> { new Vector2(x1, z1), new Vector2(x2, z1), new Vector2(x2, z2), new Vector2(x1, z2) },
            };

            Areas = new List<Area>
            {
                Rect("foot", "Foot of the mountain", 1448f, 2648f, 150f, 1350f),
                Rect("lower-slopes", "Lower slopes", 1248f, 2848f, 1350f, 1800f),
                Rect("west-flank", "West flank", 600f, 1448f, 400f, 2200f),
                Rect("east-flank", "East flank", 2648f, 3500f, 400f, 2200f),
                Rect("upper-mountain", "Upper mountain", 900f, 3200f, 1800f, 3000f),
                Rect("summit", "Summit", 600f, 3500f, 3000f, 3900f),
            };
            StartAreaId = "foot";
            RevealOrder = new List<string> { "lower-slopes", "west-flank", "east-flank", "upper-mountain", "summit" };
        }

        private void Reset() => ResetToPlaceholder();
    }
}
