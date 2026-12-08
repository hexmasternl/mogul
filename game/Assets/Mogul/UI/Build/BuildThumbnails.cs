using System.Collections.Generic;
using UnityEngine;

namespace Mogul.UI.Build
{
    /// <summary>
    /// The build card pictures at runtime (game-ui-build-cards design §5, spec build-thumbnails): the rendered texture of a
    /// catalogue id from the <see cref="BuildThumbnailSet"/>, or the category's placeholder (a <c>surface-300</c> square
    /// the card draws the category icon on), never null.
    /// </summary>
    public static class BuildThumbnails
    {
        /// <summary>The Resources path of the thumbnail set.</summary>
        public const string SetResource = "UI/BuildThumbnails";

        /// <summary>The <c>surface-300</c> design token (Day), the placeholder's background.</summary>
        public static readonly Color PlaceholderColour = new Color32(0xd3, 0xe4, 0xf5, 0xff);

        private static readonly Dictionary<BuildCardCategory, Texture2D> Placeholders = new Dictionary<BuildCardCategory, Texture2D>();
        private static BuildThumbnailSet _set;
        private static bool _loaded;

        /// <summary>The set in use: the shipped one unless a test or tool replaced it with <see cref="Use"/>.</summary>
        public static BuildThumbnailSet Set
        {
            get
            {
                if (!_loaded)
                {
                    _set = Resources.Load<BuildThumbnailSet>(SetResource);
                    _loaded = true;
                }

                return _set;
            }
        }

        /// <summary>Replaces the set (null: load the shipped one again on next use).</summary>
        public static void Use(BuildThumbnailSet set)
        {
            _set = set;
            _loaded = set != null;
        }

        /// <summary>Whether a rendered picture exists for <paramref name="id"/>.</summary>
        public static bool Has(string id) => Set != null && Set.Find(id) != null;

        /// <summary>The picture of <paramref name="id"/>, or the placeholder of <paramref name="category"/>; never null.</summary>
        public static Texture2D Get(string id, BuildCardCategory category)
        {
            var texture = Set != null ? Set.Find(id) : null;
            return texture != null ? texture : Placeholder(category);
        }

        /// <summary>The placeholder texture of <paramref name="category"/> (one per category, made once).</summary>
        public static Texture2D Placeholder(BuildCardCategory category)
        {
            if (Placeholders.TryGetValue(category, out var texture) && texture != null)
            {
                return texture;
            }

            texture = new Texture2D(8, 8, TextureFormat.RGBA32, false)
            {
                name = "BuildThumbnailPlaceholder_" + category,
                hideFlags = HideFlags.DontSave,
                wrapMode = TextureWrapMode.Clamp,
            };
            var pixels = new Color[64];
            for (var i = 0; i < pixels.Length; i++)
            {
                pixels[i] = PlaceholderColour;
            }

            texture.SetPixels(pixels);
            texture.Apply();
            Placeholders[category] = texture;
            return texture;
        }

        /// <summary>Whether <paramref name="texture"/> is one of the placeholders.</summary>
        public static bool IsPlaceholder(Texture2D texture)
        {
            foreach (var p in Placeholders.Values)
            {
                if (p == texture)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
