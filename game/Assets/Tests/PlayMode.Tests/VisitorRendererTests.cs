using System;
using System.Linq;
using Mogul.Presentation.Visitors;
using Mogul.Simulation.Visitors.Appearance;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Mogul.Tests
{
    /// <summary>
    /// <see cref="VisitorRenderer"/> (assets-visitor-characters task 5.2): one material whatever the colours, no gear in
    /// rest clips, out-of-step idle times, 0.2 s pose blends, and the cull/LOD compute pass.
    /// </summary>
    public sealed class VisitorRendererTests
    {
        private const string Folder = "Assets/Mogul/Content/Models/Characters/Visitors/";

        private VisitorRenderer _renderer;
        private Source _source;
        private Camera _camera;

        private static VisitorCharacterSet Set => AssetDatabase.LoadAssetAtPath<VisitorCharacterSet>(Folder + "VisitorCharacterSet.asset");

        [SetUp]
        public void SetUp()
        {
            _renderer = new VisitorRenderer(
                Set,
                AssetDatabase.LoadAssetAtPath<Material>("Assets/Mogul/Content/Materials/Visitor.mat"),
                AssetDatabase.LoadAssetAtPath<ComputeShader>("Assets/Mogul/Presentation/Shaders/VisitorCull.compute"));
            _source = new Source();
            _renderer.Source = _source;
            _camera = new GameObject("Visitor renderer camera").AddComponent<Camera>();
            _camera.enabled = false;
            _camera.fieldOfView = 60f;
            _camera.aspect = 1f;
            _camera.nearClipPlane = 0.3f;
            _camera.farClipPlane = 1000f;
            _camera.transform.SetPositionAndRotation(Vector3.up, Quaternion.identity);
        }

        [TearDown]
        public void TearDown()
        {
            _renderer.Dispose();
            Object.DestroyImmediate(_camera.gameObject);
        }

        private static int Clip(string name) => Set.Bones.IndexOf(name, VisitorSex.Male);

        private static VisitorRenderInstance Visitor(int id, string clip, float z, ulong colours = 0x0007060504030201ul)
            => new()
            {
                Id = id, Position = new Vector3(0f, 0f, z), HeightScale = 1f, Character = 0, Clip = Clip(clip), Colours = colours,
            };

        [Test]
        public void ChangingOneInstancesColours_ChangesNoMaterialCount()
        {
            _source.Items = new[] { Visitor(1, "Rest_Stand", 10f), Visitor(2, "Rest_Stand", 12f) };
            _renderer.Draw(_camera, 1f);
            var materials = Resources.FindObjectsOfTypeAll<Material>().Length;

            _source.Items[0].Colours = 0x0011121314151617ul;
            _renderer.Draw(_camera, 1.1f);

            Assert.AreEqual(materials, Resources.FindObjectsOfTypeAll<Material>().Length, "no material was made");
            var changed = _renderer.InstanceAt(0);
            Assert.AreEqual(0x14151617u, changed.ColoursLo);
            Assert.AreEqual(0x00111213u, changed.ColoursHi);
            Assert.AreEqual(0x00070605u, _renderer.InstanceAt(1).ColoursHi, "the other visitor keeps its colours");
        }

        [Test]
        public void RestClips_DrawNoGear()
        {
            var set = Set;
            _source.Items = new[] { Visitor(1, "Rest_Stand", 10f), Visitor(2, "Rest_Sit", 14f) };
            _renderer.Draw(_camera, 1f);
            var counts = _renderer.ReadListCounts();

            Assert.AreEqual(2u, counts[_renderer.CharacterList(0, 0)], "both drawn at LOD0");
            for (var g = 0; g < set.Gear.Length; g++)
            {
                for (var lod = 0; lod < VisitorCharacterSet.LodCount; lod++)
                {
                    Assert.AreEqual(0u, counts[_renderer.GearList(g, lod)], $"{set.Gear[g].Name} LOD{lod}");
                }
            }

            Assert.AreEqual(VisitorCharacterSet.LodCount + 1, _renderer.DrawCalls, "only the character's own lists and the shared card are drawn");

            // A run clip does draw its skis and poles.
            _source.Items = new[] { Visitor(1, "Run_Straight_Ski", 10f) };
            _renderer.Draw(_camera, 2f);
            counts = _renderer.ReadListCounts();
            Assert.AreEqual(1u, counts[_renderer.GearList(set.GearIndexOf("Skis_OnFeet"), 0)]);
            Assert.AreEqual(1u, counts[_renderer.GearList(set.GearIndexOf("Poles_InHands"), 0)]);
            Assert.AreEqual(0u, counts[_renderer.GearList(set.GearIndexOf("Board_OnFeet"), 0)]);
        }

        [Test]
        public void CullPass_PicksLodsByDistance_AndDropsVisitorsOutOfView()
        {
            _source.Items = new[]
            {
                Visitor(1, "Rest_Stand", 20f), Visitor(2, "Rest_Stand", 80f), Visitor(3, "Rest_Stand", 300f),
                Visitor(4, "Rest_Stand", -20f), Visitor(5, "Rest_Stand", 30f), Visitor(6, "Run_Straight_Ski", 800f),
            };
            _source.Items[4].Position = new Vector3(200f, 0f, 30f);
            _renderer.Draw(_camera, 1f);
            var counts = _renderer.ReadListCounts();

            Assert.AreEqual(1u, counts[_renderer.CardList], $"the card beyond {VisitorRenderer.CardDistance} m");
            Assert.AreEqual(0u, counts[_renderer.GearList(Set.GearIndexOf("Skis_OnFeet"), 2)], "a card draws no gear");

            Assert.AreEqual(1u, counts[_renderer.CharacterList(0, 0)], "LOD0 below 40 m");
            Assert.AreEqual(1u, counts[_renderer.CharacterList(0, 1)], "LOD1 below 120 m");
            Assert.AreEqual(1u, counts[_renderer.CharacterList(0, 2)], "LOD2 beyond; behind and beside the camera culled");
        }

        [Test]
        public void Card_IsTwoTrianglesInTheJacketRegion()
        {
            var card = Set.Card;
            Assert.AreEqual(6u, card.GetIndexCount(0), "two triangles");
            Assert.IsTrue(card.colors.All(c => c.r == 0f && c.b == 0f), "jacket region, matte");
            Assert.AreSame(card, Set.Card, "one shared mesh");
        }

        [Test]
        public void TwoInstancesInTheSameClip_HaveDifferentTimes()
        {
            _source.Items = new[] { Visitor(101, "Rest_Stand", 10f), Visitor(102, "Rest_Stand", 12f) };
            _renderer.Draw(_camera, 5f);
            var a = _renderer.InstanceAt(0);
            var b = _renderer.InstanceAt(1);

            Assert.AreEqual(a.ClipB, b.ClipB);
            var frames = Set.Bones.Clips[a.ClipB].FrameCount;
            var frameA = (int)Math.Floor(a.TimeB * VisitorBones.FramesPerSecond) % frames;
            var frameB = (int)Math.Floor(b.TimeB * VisitorBones.FramesPerSecond) % frames;
            Assert.AreNotEqual(frameA, frameB, $"times {a.TimeB:0.000} and {b.TimeB:0.000}");
            Assert.AreEqual(5f + VisitorRenderer.TimeOffset(101), a.TimeB, 1e-4f, "the offset comes from the id hash");
        }

        [Test]
        public void PoseChange_BlendsOverAFifthOfASecond()
        {
            var sex = Set.Characters[0].Sex;
            var stand = Set.Bones.IndexOf("Stand_Hold_Ski", sex);
            var walk = Set.Bones.IndexOf("Walk_Carry_Ski", sex);
            _source.Items = new[] { Visitor(7, "Stand_Hold_Ski", 10f) };
            _renderer.Draw(_camera, 1f);
            Assert.AreEqual(1f, _renderer.InstanceAt(0).Blend, "a new visitor starts in its clip");

            _source.Items[0].Clip = Clip("Walk_Carry_Ski");
            float[] times = { 1f, 1.05f, 1.1f, 1.15f, 1.2f, 1.3f };
            float[] blends = { 0f, 0.25f, 0.5f, 0.75f, 1f, 1f };
            for (var i = 0; i < times.Length; i++)
            {
                _renderer.Draw(_camera, times[i]);
                var instance = _renderer.InstanceAt(0);
                Assert.AreEqual((uint)stand, instance.ClipA, "blends from the previous clip");
                Assert.AreEqual((uint)walk, instance.ClipB, "to the new clip");
                Assert.AreEqual(blends[i], instance.Blend, 1e-3f, $"at {times[i] - 1f:0.00} s");
            }
        }

        [Test]
        public void FemaleCharacters_UseTheirOwnProportionsClips()
        {
            var set = Set;
            var female = Array.FindIndex(set.Characters, c => c.Sex == VisitorSex.Female);
            _source.Items = new[] { Visitor(1, "Rest_Stand", 10f) };
            _source.Items[0].Character = female;
            _renderer.Draw(_camera, 1f);

            Assert.AreEqual((uint)set.Bones.IndexOf("Rest_Stand", VisitorSex.Female), _renderer.InstanceAt(0).ClipB);
        }

        [Test]
        public void Draw_PutsTheVisitorOnScreen_ThroughItsListSlice()
        {
            _source.Items = new[] { Visitor(1, "Ready_Ski", 4f) };
            _source.Items[0].Character = 3; // a list well past offset 0
            _source.Items[0].Yaw = Mathf.PI;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = Color.magenta;
            const int size = 128;
            var rt = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32);
            _camera.targetTexture = rt;
            _renderer.Draw(_camera, 1f);
            _camera.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = rt;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.ReadPixels(new Rect(0, 0, size, size), 0, 0);
            RenderTexture.active = previous;
            _camera.targetTexture = null;
            var drawn = texture.GetPixels32().Count(p => !(p.r == 255 && p.g == 0 && p.b == 255));
            Object.DestroyImmediate(texture);
            Object.DestroyImmediate(rt);

            Assert.Greater(drawn, 200, "visitor pixels");
            Assert.Greater(_renderer.DrawCalls, VisitorCharacterSet.LodCount, "character and gear lists drawn");
        }

        private sealed class Source : IVisitorRenderSource
        {
            public VisitorRenderInstance[] Items = Array.Empty<VisitorRenderInstance>();

            public int Count => Items.Length;

            public ReadOnlySpan<VisitorRenderInstance> Instances => Items;
        }
    }
}
