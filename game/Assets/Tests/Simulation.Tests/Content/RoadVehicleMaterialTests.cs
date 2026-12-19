using Mogul.Editor.Import;
using Mogul.Presentation.Lighting;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mogul.Tests.Content
{
    /// <summary>
    /// The paint tint and the vehicle-lamp switch of the shared detail material (game-art-detail-cars-buses 2.1, 2.2):
    /// the tint multiplies only faces with the paint mask (vertex colour B = 1), so every other converted model renders
    /// unchanged, and lamp lenses glow only on a lit draw. Rendered off-screen with a command buffer; needs a graphics device.
    /// </summary>
    public sealed class RoadVehicleMaterialTests
    {
        private static readonly int PaintTint = Shader.PropertyToID("_PaintTint");
        private static readonly int LampLit = Shader.PropertyToID("_LampLit");

        private static Material Detail()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(ModelImport.DetailMaterialPath);
            Assert.IsNotNull(material, "the shared detail material");
            return material;
        }

        [Test]
        public void TheSharedMaterial_DefaultsToAWhiteTint_AndUnlitLamps()
        {
            var material = Detail();
            Assert.IsTrue(material.HasProperty(PaintTint), "_PaintTint");
            Assert.IsTrue(material.HasProperty(LampLit), "_LampLit");
            Assert.AreEqual(Color.white, material.GetColor(PaintTint), "white: no model changes without a tint");
            Assert.AreEqual(0f, material.GetFloat(LampLit), "lamps unlit unless a draw lights them");
        }

        /// <summary>A camera-facing quad (both windings) whose corner colours carry AO 1, kind 0 and the given paint mask.</summary>
        private static Mesh Quad(float mask)
        {
            var mesh = new Mesh();
            mesh.SetVertices(new[] { new Vector3(-1f, -1f, -2f), new Vector3(1f, -1f, -2f), new Vector3(1f, 1f, -2f), new Vector3(-1f, 1f, -2f) });
            mesh.SetNormals(new[] { Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward });
            var uv = new Vector2(0.5f, 0.5f);
            mesh.SetUVs(0, new[] { uv, uv, uv, uv });
            mesh.SetUVs(1, new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up });
            var c = new Color(1f, 0f, mask, 1f);
            mesh.SetColors(new[] { c, c, c, c });
            mesh.SetTriangles(new[] { 0, 1, 2, 0, 2, 3, 0, 2, 1, 0, 3, 2 }, 0);
            return mesh;
        }

        private static Color Render(float mask, Color tint, float lit)
        {
            var rt = RenderTexture.GetTemporary(8, 8, 24, RenderTextureFormat.ARGB32);
            var mesh = Quad(mask);
            var block = new MaterialPropertyBlock();
            block.SetColor(PaintTint, tint);
            block.SetFloat(LampLit, lit);
            var cmd = new CommandBuffer();
            cmd.SetRenderTarget(rt);
            cmd.ClearRenderTarget(true, true, Color.black);
            cmd.SetViewProjectionMatrices(Matrix4x4.identity, Matrix4x4.Ortho(-1f, 1f, -1f, 1f, 0.1f, 10f));
            var material = Detail();
            cmd.DrawMesh(mesh, Matrix4x4.identity, material, 0, material.FindPass("ForwardLit"), block);
            Graphics.ExecuteCommandBuffer(cmd);
            var previous = RenderTexture.active;
            RenderTexture.active = rt;
            var read = new Texture2D(8, 8, TextureFormat.RGBA32, false);
            read.ReadPixels(new Rect(0, 0, 8, 8), 0, 0);
            RenderTexture.active = previous;
            var pixel = read.GetPixel(4, 4);
            Object.DestroyImmediate(read);
            Object.DestroyImmediate(mesh);
            cmd.Release();
            RenderTexture.ReleaseTemporary(rt);
            return pixel;
        }

        private static void RequireGraphics()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                Assert.Inconclusive("No graphics device: nothing is rendered.");
            }
        }

        [Test]
        public void ATint_LeavesFacesWithoutThePaintMask_Unchanged()
        {
            RequireGraphics();
            var white = Render(0f, Color.white, 1f);
            var red = Render(0f, Color.red, 1f);
            Assert.Greater(white.r + white.g + white.b, 0.05f, "the quad is drawn");
            Assert.AreEqual(white.r, red.r, 1f / 255f);
            Assert.AreEqual(white.g, red.g, 1f / 255f);
            Assert.AreEqual(white.b, red.b, 1f / 255f);
        }

        [Test]
        public void ATint_PaintsMaskedFaces()
        {
            RequireGraphics();
            var white = Render(1f, Color.white, 1f);
            var red = Render(1f, Color.red, 1f);
            Assert.Less(red.g + red.b, white.g + white.b - 0.05f, "green and blue taken out by a red tint");
        }

        [Test]
        public void ALitDraw_MakesTheLensGlow_AnUnlitDrawDoesNot()
        {
            RequireGraphics();
            var unlit = Render(0f, Color.white, 0f);
            var lit = Render(0f, Color.white, 1f);
            Assert.Greater(lit.r + lit.g + lit.b, unlit.r + unlit.g + unlit.b + 0.1f);
        }

        [Test]
        public void TheVehicleLightSignal_IsOffByDay_AndOnAtNight()
        {
            var go = new GameObject("night lights");
            try
            {
                var presenter = go.AddComponent<NightLightPresenter>();
                presenter.Apply(20f, 0f);
                Assert.AreEqual(0f, presenter.VehicleLightLevel, "noon");
                presenter.Apply(-20f, 9f);
                Assert.AreEqual(1f, presenter.VehicleLightLevel, "21:00");
                presenter.Override = Mogul.Simulation.Lighting.NightLightOverride.Off;
                presenter.Apply(-20f, 9f);
                Assert.AreEqual(0f, presenter.VehicleLightLevel, "forced off");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
