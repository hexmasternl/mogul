#if UNITY_EDITOR
using System;
using System.Collections;
using Mogul.Presentation.Terrain;
using Mogul.Presentation.Viewing;
using Mogul.Simulation.Viewing;
using Unity.Cinemachine;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Mogul.Tests
{
    /// <summary>
    /// The game camera on the base map without the rest of the Game scene (navigation tasks 3.2–3.5): the map loader,
    /// a Brain on the main camera, the "Game Camera" with <see cref="CameraRig"/> and <see cref="CameraInput"/>, a copy
    /// of the camera settings and the placeholder play area.
    /// </summary>
    public sealed class CameraRigHarness : IDisposable
    {
        public const string BaseMapPath = "Assets/Mogul/Content/Maps/Base/BaseMap.asset";

        private CameraRigHarness()
        {
        }

        public BaseMapLoader Loader { get; private set; }
        public CameraRig Rig { get; private set; }
        public CameraInput Input { get; private set; }
        public Camera Output { get; private set; }
        public CameraSettingsAsset Settings { get; private set; }
        public PlayArea PlayArea { get; private set; }

        private GameObject _map;
        private GameObject _main;
        private GameObject _game;

        /// <summary>Builds the rig; with <paramref name="withInput"/> false there is no input component.</summary>
        public static CameraRigHarness Create(bool withInput = true)
        {
            var h = new CameraRigHarness();
            h.Settings = Object.Instantiate(AssetDatabase.LoadAssetAtPath<CameraSettingsAsset>(CameraSettingsAsset.AssetPath));
            var areas = AssetDatabase.LoadAssetAtPath<PlayAreaSettingsAsset>(PlayAreaSettingsAsset.AssetPath);
            h.PlayArea = new PlayArea(areas.ToDefinition());
            PlayArea.Current = h.PlayArea;

            h._map = new GameObject("Base map");
            h._map.SetActive(false);
            h.Loader = h._map.AddComponent<BaseMapLoader>();
            h.Loader.Map = AssetDatabase.LoadAssetAtPath<BaseMapDefinition>(BaseMapPath);
            h._map.SetActive(true);

            h._main = new GameObject("Main Camera", typeof(Camera), typeof(CinemachineBrain)) { tag = "MainCamera" };
            h.Output = h._main.GetComponent<Camera>();

            h._game = new GameObject("Game Camera");
            h._game.SetActive(false);
            var virtualCamera = h._game.AddComponent<CinemachineCamera>();
            var lens = virtualCamera.Lens;
            lens.FieldOfView = 50f;
            lens.NearClipPlane = 0.5f;
            lens.FarClipPlane = 12000f;
            virtualCamera.Lens = lens;
            h.Rig = h._game.AddComponent<CameraRig>();
            h.Rig.Settings = h.Settings;
            h.Rig.Loader = h.Loader;
            h.Rig.VirtualCamera = virtualCamera;
            h.Rig.Bounds = CameraBounds.Unbounded; // the rig tests move and turn freely; CameraBoundsTests put the start bounds back
            if (withInput)
            {
                h.Input = h._game.AddComponent<CameraInput>();
            }

            h._game.SetActive(true);
            return h;
        }

        public ScreenFrame Frame => Rig.Frame;

        public float2 ScreenSize => Frame.Size;

        /// <summary>The ground point under a screen position in the current view.</summary>
        public float3 GroundUnder(float2 screen)
        {
            CameraRigMath.ScreenRay(Rig.View, Rig.FocusY, screen, Frame, out var origin, out var direction);
            Assert(CameraRigMath.RaycastGround(origin, direction, Rig.GroundY, out var hit), $"ground under {screen}");
            return hit;
        }

        /// <summary>Where a world point is on screen in the current view.</summary>
        public float2 ScreenOf(float3 world)
        {
            Assert(CameraRigMath.WorldToScreen(Rig.View, Rig.FocusY, world, Frame, out var screen), $"{world} in front of the camera");
            return screen;
        }

        /// <summary>Waits until the view has reached its target and the focus sits on the ground (at most 3 s).</summary>
        public IEnumerator Settle()
        {
            var seconds = 0f;
            while (seconds < 3f)
            {
                yield return null;
                seconds += Time.unscaledDeltaTime;
                var now = Rig.View;
                var target = Rig.TargetView;
                if (math.distance(now.Focus, target.Focus) < 0.01f && math.abs(now.Distance - target.Distance) < 0.01f
                    && math.abs(CameraRigMath.DeltaHeading(now.Heading, target.Heading)) < 0.01f
                    && math.abs(now.Pitch - Rig.ClearanceRaise - target.Pitch) < 0.01f
                    && math.abs(Rig.FocusY - Rig.GroundY(now.Focus)) < 0.01f)
                {
                    yield break;
                }
            }
        }

        public void Dispose()
        {
            if (PlayArea.Current == PlayArea)
            {
                PlayArea.Current = null;
            }

            Object.DestroyImmediate(_game);
            Object.DestroyImmediate(_main);
            Object.DestroyImmediate(_map);
            Object.DestroyImmediate(Settings);
        }

        private static void Assert(bool condition, string what)
        {
            if (!condition)
            {
                throw new InvalidOperationException("Expected " + what);
            }
        }
    }
}
#endif
