using System;
using System.Collections.Generic;
using Mogul.Presentation.Visitors;
using Mogul.Simulation.Visitors.Appearance;
using UnityEngine;

namespace Mogul.Presentation.Staff
{
    /// <summary>
    /// Feeds every enabled <see cref="StaffFigure"/> to the visitor renderer (game-art-detail-staff-uniforms design §4):
    /// the figure's anchor position and facing, its staff character, clip and fixed look. No scene renderer or
    /// material per staff member; the game's <see cref="VisitorRenderSource"/> appends these instances after the
    /// visitors so staff and visitors share one draw path. Staff instance ids are negative, so they never collide with
    /// visitor ids and are never picked as visitors.
    /// </summary>
    public sealed class StaffRenderSource : IVisitorRenderSource
    {
        private readonly Dictionary<string, int> _characters = new Dictionary<string, int>();
        private readonly Dictionary<string, int> _clips = new Dictionary<string, int>();
        private VisitorRenderInstance[] _items = new VisitorRenderInstance[16];
        private VisitorCharacterSet _set;

        public int Count { get; private set; }

        public ReadOnlySpan<VisitorRenderInstance> Instances => new ReadOnlySpan<VisitorRenderInstance>(_items, 0, Count);

        /// <summary>The draw id of a staff member: negative and unique per kind and id.</summary>
        public static int DrawId(StaffKind kind, int staffId) => -(1 + (int)kind * 1_000_000 + Math.Abs(staffId) % 1_000_000);

        /// <summary>Collects this frame's staff instances on <paramref name="set"/>.</summary>
        public void Fill(VisitorCharacterSet set)
        {
            Count = 0;
            if (set == null || set.Bones == null)
            {
                return;
            }

            if (set != _set)
            {
                _set = set;
                _characters.Clear();
                _clips.Clear();
            }

            var figures = StaffFigure.Active;
            if (_items.Length < figures.Count)
            {
                Array.Resize(ref _items, Mathf.NextPowerOfTwo(figures.Count));
            }

            foreach (var figure in figures)
            {
                if (figure == null)
                {
                    continue;
                }

                var look = figure.Look;
                var character = Character(look.CharacterId);
                if (character < 0)
                {
                    continue;
                }

                var t = figure.transform;
                var forward = t.forward;
                _items[Count++] = new VisitorRenderInstance
                {
                    Id = DrawId(figure.Kind, figure.StaffId),
                    Position = t.position,
                    Yaw = Mathf.Atan2(forward.x, forward.z) + VisitorAttachPoints.RiderYaw, // the character faces −Z in its own space
                    HeightScale = look.HeightScale,
                    Character = character,
                    Clip = ClipIndex(figure.Clip),
                    Colours = look.PackedColours,
                    Turn = figure.Turn,
                };
            }
        }

        /// <summary>Appends this frame's staff instances to <paramref name="items"/> from <paramref name="count"/> on.</summary>
        public void AppendTo(ref VisitorRenderInstance[] items, ref int count)
        {
            if (Count == 0)
            {
                return;
            }

            if (items.Length < count + Count)
            {
                Array.Resize(ref items, Mathf.NextPowerOfTwo(count + Count));
            }

            Array.Copy(_items, 0, items, count, Count);
            count += Count;
        }

        private int Character(string id)
        {
            if (!_characters.TryGetValue(id, out var index))
            {
                index = _set.IndexOf(id);
                _characters[id] = index;
            }

            return index;
        }

        private int ClipIndex(string clip)
        {
            if (string.IsNullOrEmpty(clip))
            {
                clip = "Rest_Stand";
            }

            if (!_clips.TryGetValue(clip, out var index))
            {
                index = Mathf.Max(0, _set.Bones.IndexOf(clip, VisitorSex.Male));
                _clips[clip] = index;
            }

            return index;
        }
    }
}
