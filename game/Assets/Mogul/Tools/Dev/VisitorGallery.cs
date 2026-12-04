using System;
using Mogul.Presentation.Visitors;
using Mogul.Simulation.Visitors.Appearance;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.Tools.Dev
{
    /// <summary>
    /// The visitor gallery (assets-visitor-characters task 6.1): the 20 characters in 11 poses in a grid, four riders on a
    /// Quad chair and two on a T-bar carrier placed by <see cref="VisitorAttachPoints"/>, and a skier and a snowboarder
    /// side by side for the game-distance check, all drawn by one <see cref="VisitorRenderer"/>. A dev panel has a
    /// "Randomise colours" button (48 px, a UI Toolkit button: click or tap) that gives every visitor new colours.
    /// Built by Mogul ▸ Visitors ▸ Build gallery (Mogul.Editor.Scenes.VisitorGalleryBuilder).
    /// </summary>
    public sealed class VisitorGallery : MonoBehaviour, IVisitorRenderSource
    {
        public const string PanelName = "visitor-gallery-panel";
        public const string RandomiseName = "visitor-gallery-randomise";

        /// <summary>Grid spacing across (characters) and along (poses).</summary>
        public const float ColumnSpacing = 1.6f;
        public const float RowSpacing = 3f;

        /// <summary>The 11 poses, in grid rows; the sport suffix is added where the clip has one.</summary>
        public static readonly string[] Poses =
        {
            "Stand_Hold", "Walk_Carry", "Rest_Stand", "Rest_Sit", "Ready", "Ride_Button", "Ride_TBar", "Ride_Chair",
            "Run_Straight", "Run_Left", "Run_Right",
        };

        public static readonly string[] ChairRiders = { "visitor.female.ski.01", "visitor.male.snowboard.02", "visitor.female.snowboard.03", "visitor.male.ski.06" };

        [SerializeField] private VisitorCharacterSet _set;
        [SerializeField] private Material _material;
        [SerializeField] private ComputeShader _cull;
        [SerializeField] private Transform _chair;
        [SerializeField] private Transform _tBar;
        [SerializeField] private Transform _pair;

        private VisitorRenderInstance[] _items = Array.Empty<VisitorRenderInstance>();
        private VisitorRenderer _renderer;

        public VisitorCharacterSet Set { get => _set; set => _set = value; }
        public Material Material { get => _material; set => _material = value; }
        public ComputeShader Cull { get => _cull; set => _cull = value; }
        public Transform Chair { get => _chair; set => _chair = value; }
        public Transform TBar { get => _tBar; set => _tBar = value; }
        public Transform Pair { get => _pair; set => _pair = value; }

        /// <summary>Colour seed; <see cref="Randomise"/> moves it on.</summary>
        public ulong Seed { get; private set; } = 1;

        public VisualElement Panel { get; private set; }

        public int Count => _items.Length;

        public ReadOnlySpan<VisitorRenderInstance> Instances => _items;

        /// <summary>The visitors as placed by the last <see cref="Rebuild"/>.</summary>
        public VisitorRenderInstance[] Items => _items;

        /// <summary>New colours (and heights) for every visitor.</summary>
        public void Randomise()
        {
            Seed = Seed * 6364136223846793005ul + 1442695040888963407ul;
            Rebuild();
        }

        /// <summary>Places every visitor: the grid, the chair and T-bar riders, and the skier/boarder pair.</summary>
        public void Rebuild()
        {
            if (_set == null)
            {
                return;
            }

            var bones = _set.Bones;
            var characters = _set.Characters;
            var count = characters.Length * Poses.Length + ChairRiders.Length + 2 + 2;
            if (_items.Length != count)
            {
                _items = new VisitorRenderInstance[count];
            }

            var n = 0;
            var origin = transform.position;
            for (var c = 0; c < characters.Length; c++)
            {
                for (var p = 0; p < Poses.Length; p++)
                {
                    _items[n] = Visitor(n, c, Clip(bones, Poses[p], characters[c].Sport), out _);
                    _items[n].Position = origin + new Vector3(c * ColumnSpacing, 0f, p * RowSpacing);
                    n++;
                }
            }

            for (var place = 0; place < ChairRiders.Length; place++)
            {
                var c = _set.IndexOf(ChairRiders[place]);
                var sport = characters[c].Sport;
                _items[n] = Visitor(n, c, Clip(bones, "Ride_Chair", sport), out var appearance);
                var scale = VisitorAttachPoints.ChairRideScale(sport, appearance.HeightScale);
                Place(ref _items[n], VisitorAttachPoints.Chair(ChairRiders.Length, place), _chair, scale);
                n++;
            }

            foreach (var (id, right) in new[] { ("visitor.male.ski.04", false), ("visitor.female.snowboard.01", true) })
            {
                var c = _set.IndexOf(id);
                var sport = characters[c].Sport;
                _items[n] = Visitor(n, c, Clip(bones, "Ride_TBar", sport), out var appearance);
                Place(ref _items[n], VisitorAttachPoints.TBar(sport, right, appearance.HeightScale), _tBar, appearance.HeightScale);
                n++;
            }

            var pairOrigin = _pair != null ? _pair.position : origin + new Vector3(0f, 0f, -200f);
            foreach (var (id, dx) in new[] { ("visitor.male.ski.03", -1.5f), ("visitor.male.snowboard.03", 1.5f) })
            {
                var c = _set.IndexOf(id);
                _items[n] = Visitor(n, c, Clip(bones, "Run_Straight", characters[c].Sport), out _);
                _items[n].Position = pairOrigin + new Vector3(dx, 0f, 0f);
                n++;
            }
        }

        /// <summary>Uploads and draws the visitors for <paramref name="camera"/> (also used by the batch capture).</summary>
        public void DrawFor(Camera camera, float time)
        {
            if (_set == null || _material == null || _cull == null || camera == null)
            {
                return;
            }

            if (_items.Length == 0)
            {
                Rebuild();
            }

            _renderer ??= new VisitorRenderer(_set, _material, _cull) { Source = this };
            _renderer.Draw(camera, time);
        }

        private void OnEnable() => Rebuild();

        private void OnDisable()
        {
            _renderer?.Dispose();
            _renderer = null;
        }

        private void Update()
        {
            if (Panel == null)
            {
                TryAttachPanel();
            }
        }

        private void LateUpdate() => DrawFor(Camera.main, Time.time);

        private void TryAttachPanel()
        {
            var document = GetComponent<UIDocument>();
            var root = document != null ? document.rootVisualElement : null;
            if (root == null)
            {
                return;
            }

            Panel = new VisualElement { name = PanelName };
            Panel.AddToClassList("panel");
            Panel.style.position = Position.Absolute;
            Panel.style.left = 24;
            Panel.style.bottom = 24;

            var title = new VisualElement();
            title.AddToClassList("panel__title-bar");
            var titleLabel = new Label("Visitors (dev)");
            titleLabel.AddToClassList("label");
            titleLabel.AddToClassList("panel__title");
            title.Add(titleLabel);
            Panel.Add(title);

            var body = new VisualElement();
            body.AddToClassList("panel__body");
            var button = new Button(Randomise) { name = RandomiseName, text = "Randomise colours" };
            button.AddToClassList("mogul-button");
            // 48, not 44: layout snaps to physical pixels at the panel scale, which can shave a fraction off.
            button.style.minWidth = 48;
            button.style.minHeight = 48;
            body.Add(button);
            Panel.Add(body);
            root.Add(Panel);
        }

        private VisitorRenderInstance Visitor(int id, int character, int clip, out VisitorAppearance appearance)
        {
            var meshes = _set.Characters[character];
            appearance = Appearance(meshes, Seed * 1000003ul + (ulong)id * 7919ul);
            return new VisitorRenderInstance
            {
                Id = id,
                Character = character,
                Clip = clip,
                HeightScale = appearance.HeightScale,
                Colours = appearance.PackedColours,
            };
        }

        /// <summary>A generated look for this exact character: the generator picks the character, so try seeds until it matches.</summary>
        private static VisitorAppearance Appearance(VisitorCharacterMeshes character, ulong seed)
        {
            var look = VisitorAppearanceGenerator.Create(character.Sex, character.Sport, false, seed);
            for (ulong attempt = 1; look.CharacterId != character.Id && attempt < 512; attempt++)
            {
                look = VisitorAppearanceGenerator.Create(character.Sex, character.Sport, false, seed + attempt * 0x9E3779B97F4A7C15ul);
            }

            return look;
        }

        private static int Clip(VisitorBones bones, string pose, VisitorSport sport)
        {
            var suffixed = bones.IndexOf(pose + (sport == VisitorSport.Snowboard ? "_Board" : "_Ski"), VisitorSex.Male);
            return suffixed >= 0 ? suffixed : bones.IndexOf(pose, VisitorSex.Male);
        }

        private static void Place(ref VisitorRenderInstance item, VisitorAttachment attachment, Transform part, float scale)
        {
            var (position, yaw) = attachment.ToWorld(part != null ? part.localToWorldMatrix : Matrix4x4.identity);
            item.Position = position;
            item.Yaw = yaw;
            item.Mirror = attachment.Mirror;
            item.HeightScale = scale;
        }
    }
}
