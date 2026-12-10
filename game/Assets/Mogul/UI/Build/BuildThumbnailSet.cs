using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mogul.UI.Build
{
    /// <summary>
    /// The rendered build card pictures (game-ui-build-cards design §5): catalogue id → texture. Filled by the editor
    /// command Mogul ▸ Render build thumbnails and loaded from <c>Resources/UI/BuildThumbnails</c>.
    /// </summary>
    [CreateAssetMenu(menuName = "Mogul/Build Thumbnail Set", fileName = "BuildThumbnails")]
    public sealed class BuildThumbnailSet : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public string Id;
            public Texture2D Texture;
        }

        [SerializeField] private List<Entry> _entries = new List<Entry>();

        public IReadOnlyList<Entry> Entries => _entries;

        /// <summary>The texture of <paramref name="id"/>, or null.</summary>
        public Texture2D Find(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return null;
            }

            foreach (var e in _entries)
            {
                if (e.Id == id)
                {
                    return e.Texture;
                }
            }

            return null;
        }

        /// <summary>Sets or replaces the texture of <paramref name="id"/>; a null texture removes it.</summary>
        public void Set(string id, Texture2D texture)
        {
            _entries.RemoveAll(e => e.Id == id);
            if (texture != null)
            {
                _entries.Add(new Entry { Id = id, Texture = texture });
                _entries.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
            }
        }

        public void Remove(string id) => _entries.RemoveAll(e => e.Id == id);
    }
}
