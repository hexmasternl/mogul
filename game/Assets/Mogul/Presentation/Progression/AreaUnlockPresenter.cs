using Mogul.Presentation.Viewing;
using Mogul.Simulation.Progression;
using Mogul.Simulation.Session;
using Mogul.Simulation.Viewing;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Mogul.Presentation.Progression
{
    /// <summary>
    /// The map side of the Expansion panel (game-play-area-unlocks design §8): the offered area's dashed outline while the
    /// panel is open, Show on map (a look at the area that lifts the play-area clamp until the panel closes) and the reveal
    /// fly-over after a purchase (at most <see cref="FlyOverSeconds"/>, skipped by a tap, a click or Escape).
    /// </summary>
    public sealed class AreaUnlockPresenter : MonoBehaviour
    {
        public const float FlyOverSeconds = 3.5f;
        public const float OutlineStepM = 8f;
        public const float OutlineLiftM = 1.5f;

        private LineRenderer _outline;
        private string _outlineArea;
        private bool _lookingAt;
        private float _flyOverLeft;

        /// <summary>The dashed outline of the offered area (active only while the Expansion panel is open).</summary>
        public LineRenderer Outline => _outline;

        public bool IsFlyingOver => _flyOverLeft > 0f;

        public bool IsLookingAt => _lookingAt;

        private static GameSession Session => CurrentGame.Session;

        private void OnEnable()
        {
            ExpansionLinks.PanelOpenChanged += OnPanelOpenChanged;
            ExpansionLinks.ShowOnMap += LookAt;
            ExpansionLinks.Bought += FlyOver;
        }

        private void OnDisable()
        {
            ExpansionLinks.PanelOpenChanged -= OnPanelOpenChanged;
            ExpansionLinks.ShowOnMap -= LookAt;
            ExpansionLinks.Bought -= FlyOver;
            EndScript();
        }

        private void OnPanelOpenChanged(bool open)
        {
            if (open)
            {
                ShowOutline(Session?.Unlocks.OfferedAreaId);
            }
            else
            {
                ShowOutline(null);
                if (_lookingAt)
                {
                    EndScript();
                }
            }
        }

        /// <summary>Show on map: frames the area; the clamp stays lifted until the panel closes.</summary>
        public void LookAt(string areaId)
        {
            if (!TryCentre(areaId, out var centre) || CameraRig.Current == null)
            {
                return;
            }

            _lookingAt = true;
            CameraRig.Current.IgnoreLimits = true;
            CameraRig.Current.FocusOn(centre);
        }

        /// <summary>After a purchase: a short eased move to the new area; input only skips it.</summary>
        public void FlyOver(string areaId)
        {
            ShowOutline(ExpansionLinks.IsPanelOpen != null && ExpansionLinks.IsPanelOpen() ? Session?.Unlocks.OfferedAreaId : null);
            if (!TryCentre(areaId, out var centre) || CameraRig.Current == null)
            {
                return;
            }

            _lookingAt = false;
            _flyOverLeft = FlyOverSeconds;
            CameraRig.Current.IgnoreLimits = true;
            CameraRig.Current.FocusOn(centre);
        }

        /// <summary>Ends the fly-over at once (a tap, click or Escape); the focus is already inside the new area.</summary>
        public void SkipFlyOver()
        {
            if (_flyOverLeft > 0f)
            {
                _flyOverLeft = 0f;
                EndScript();
            }
        }

        private void Update()
        {
            if (_flyOverLeft <= 0f)
            {
                return;
            }

            _flyOverLeft -= Time.unscaledDeltaTime;
            if (_flyOverLeft <= 0f || SkipPressed())
            {
                SkipFlyOver();
            }
        }

        private static bool SkipPressed() =>
            (Pointer.current != null && Pointer.current.press.wasPressedThisFrame)
            || (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame);

        private void EndScript()
        {
            _lookingAt = false;
            _flyOverLeft = 0f;
            if (CameraRig.Current != null)
            {
                CameraRig.Current.IgnoreLimits = false;
                CameraRig.Current.FocusOn(CameraRig.Current.View.Focus); // back inside the play area
            }
        }

        private static bool TryCentre(string areaId, out float2 centre)
        {
            centre = default;
            var area = areaId != null ? Session?.PlayArea?.Definition.Get(areaId) ?? PlayArea.Current?.Definition.Get(areaId) : null;
            if (area == null)
            {
                return false;
            }

            foreach (var p in area.Outline)
            {
                centre += p;
            }

            centre /= area.Outline.Length;
            return true;
        }

        private void ShowOutline(string areaId)
        {
            var area = areaId != null ? Session?.PlayArea?.Definition.Get(areaId) : null;
            if (area == null)
            {
                if (_outline != null)
                {
                    _outline.gameObject.SetActive(false);
                }

                _outlineArea = null;
                return;
            }

            EnsureOutline();
            if (_outlineArea != area.Id)
            {
                var field = Session.Field;
                var points = new System.Collections.Generic.List<Vector3>();
                for (int i = 0, n = area.Outline.Length; i < n; i++)
                {
                    var a = area.Outline[i];
                    var b = area.Outline[(i + 1) % n];
                    var steps = math.max(1, (int)math.ceil(math.distance(a, b) / OutlineStepM));
                    for (var s = 0; s < steps; s++)
                    {
                        var p = math.lerp(a, b, (float)s / steps);
                        var y = field != null ? Mogul.Simulation.Terrain.MapAltitude.ToWorldY(field.AltitudeAt(p.x, p.y)) : 0f;
                        points.Add(new Vector3(p.x, y + OutlineLiftM, p.y));
                    }
                }

                _outline.positionCount = points.Count;
                _outline.SetPositions(points.ToArray());
                _outlineArea = area.Id;
            }

            _outline.gameObject.SetActive(true);
        }

        private void EnsureOutline()
        {
            if (_outline != null)
            {
                return;
            }

            var go = new GameObject("Offered area outline");
            go.transform.SetParent(transform, false);
            _outline = go.AddComponent<LineRenderer>();
            _outline.loop = true;
            _outline.useWorldSpace = true;
            _outline.widthMultiplier = 3f;
            _outline.textureMode = LineTextureMode.Tile;
            _outline.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _outline.receiveShadows = false;
            var dash = new Texture2D(2, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point };
            dash.SetPixels(new[] { Color.white, Color.clear });
            dash.Apply();
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
            var material = new Material(shader) { mainTexture = dash };
            var ember = new Color(0.93f, 0.42f, 0.2f); // design system "ember"
            material.color = ember;
            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", ember);
            }

            if (material.HasProperty("_BaseMap"))
            {
                material.SetTexture("_BaseMap", dash);
            }

            if (material.HasProperty("_Surface"))
            {
                material.SetFloat("_Surface", 1f); // transparent, so the gaps are gaps
                material.SetFloat("_AlphaClip", 1f);
                material.SetFloat("_Cutoff", 0.5f);
                material.EnableKeyword("_ALPHATEST_ON");
            }

            _outline.sharedMaterial = material;
            _outline.textureScale = new Vector2(1f / 12f, 1f); // 12 m dash and gap pairs: one texture repeat per 12 m
            go.SetActive(false);
        }
    }
}
