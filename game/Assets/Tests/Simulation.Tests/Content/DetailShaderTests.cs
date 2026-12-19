using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Mogul.Editor.Buildings;
using Mogul.Editor.Import;
using Mogul.Simulation.Snow;
using Mogul.Presentation.Detail;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mogul.Tests.Content
{
    /// <summary>
    /// The detail shaders and their shared material (game-art-detail-foundation 3.1-3.3): no errors, every pass
    /// compiles for the desktop graphics APIs, the material is SRP batcher compatible and instanced, and the kind
    /// table in MogulDetail.hlsl matches DetailKinds.asset.
    /// </summary>
    public sealed class DetailShaderTests
    {
        public const string DetailHlslPath = "Assets/Mogul/Presentation/Shaders/MogulDetail.hlsl";

        private static readonly string[] Shaders = { ModelImport.DetailShaderName, BuildingContent.RoofDetailShader };

        private static Shader Find(string name)
        {
            var shader = Shader.Find(name);
            Assert.IsNotNull(shader, name);
            return shader;
        }

        [TestCaseSource(nameof(Shaders))]
        public void Shader_HasNoErrors(string name)
        {
            var shader = Find(name);
            var errors = ShaderUtil.GetShaderMessages(shader).Where(m => m.severity == ShaderCompilerMessageSeverity.Error)
                .Select(m => $"{m.platform}: {m.message} ({m.file}:{m.line})").ToArray();
            Assert.IsEmpty(errors, string.Join("\n", errors));
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader), $"{name} has errors");
            Assert.IsTrue(shader.isSupported, $"{name} is supported on this device");
        }

        [Test]
        public void ForwardPass_CompilesForDx11MetalAndVulkan(
            [ValueSource(nameof(Shaders))] string name,
            [Values(ShaderCompilerPlatform.D3D, ShaderCompilerPlatform.Metal, ShaderCompilerPlatform.Vulkan)] ShaderCompilerPlatform platform,
            [Values(false, true)] bool low)
        {
            var target = platform switch
            {
                ShaderCompilerPlatform.Metal => BuildTarget.StandaloneOSX,
                ShaderCompilerPlatform.Vulkan => BuildTarget.StandaloneLinux64,
                _ => BuildTarget.StandaloneWindows64,
            };
            var data = ShaderUtil.GetShaderData(Find(name));
            var sub = data.GetSerializedSubshader(0);
            var keywords = low ? new[] { "_MOGUL_DETAIL_LOW" } : new string[0];
            for (var p = 0; p < sub.PassCount; p++)
            {
                var pass = sub.GetPass(p);
                foreach (var stage in new[] { ShaderType.Vertex, ShaderType.Fragment })
                {
                    var result = pass.CompileVariant(stage, keywords, platform, target);
                    var errors = result.Messages.Where(m => m.severity == ShaderCompilerMessageSeverity.Error)
                        .Select(m => $"{pass.Name} {stage}: {m.message} ({m.file}:{m.line})").ToArray();
                    Assert.IsTrue(result.Success, $"{name} {pass.Name} {stage} on {platform}:\n" + string.Join("\n", errors));
                }
            }
        }

        [Test]
        public void DetailMaterial_IsInstancedOverTheAtlasArrays()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(ModelImport.DetailMaterialPath);
            Assert.IsNotNull(material, ModelImport.DetailMaterialPath);
            Assert.AreEqual(ModelImport.DetailShaderName, material.shader.name);
            Assert.IsTrue(material.enableInstancing, "instanced");
            Assert.AreEqual(AssetDatabase.LoadAssetAtPath<Texture2D>(ModelImport.PaletteTexturePath), material.GetTexture("_BaseMap"));
            Assert.AreEqual(AssetDatabase.LoadAssetAtPath<Texture2DArray>(DetailAtlasImport.TintPath), material.GetTexture("_DetailMap"));
            Assert.AreEqual(AssetDatabase.LoadAssetAtPath<Texture2DArray>(DetailAtlasImport.NormalPath), material.GetTexture("_DetailNormalMap"));
            Assert.IsEmpty(material.shaderKeywords, "no material keywords: the quality tier switches a global keyword");
        }

        [Test]
        public void RoofDetailMaterials_OnePerSnowLevel_FixedMode([Values] BuildingSnowLevel level)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(BuildingContent.RoofDetailMaterialPath(level));
            Assert.IsNotNull(material, BuildingContent.RoofDetailMaterialPath(level));
            Assert.AreEqual(BuildingContent.RoofDetailShader, material.shader.name);
            Assert.IsTrue(material.IsKeywordEnabled(BuildingContent.FixedKeyword), "fixed snow mode");
            Assert.AreEqual(BuildingContent.Coverage(level), material.GetFloat("_FixedCoverage"), 1e-5f);
            Assert.IsTrue(material.enableInstancing, "instanced");
            Assert.AreEqual(AssetDatabase.LoadAssetAtPath<Texture2DArray>(DetailAtlasImport.TintPath), material.GetTexture("_DetailMap"));
            Assert.AreEqual(AssetDatabase.LoadAssetAtPath<Texture2DArray>(DetailAtlasImport.NormalPath), material.GetTexture("_DetailNormalMap"));
            Assert.AreSame(material, BuildingContent.LoadRoofMaterialsFor(material)[(int)level], "the views swap within the detail set");
            var plain = AssetDatabase.LoadAssetAtPath<Material>(BuildingContent.RoofMaterialPath(level));
            Assert.AreSame(plain, BuildingContent.LoadRoofMaterialsFor(plain)[(int)level], "unconverted roofs keep the plain set");
        }

        [TestCaseSource(nameof(Shaders))]
        public void Shader_IsSrpBatcherCompatible(string name)
        {
            // Every pass declares the same UnityPerMaterial buffer and no material property outside it.
            var source = File.ReadAllText(AssetDatabase.GetAssetPath(Find(name)));
            Assert.AreEqual(1, Regex.Matches(source, @"CBUFFER_START\(UnityPerMaterial\)").Count,
                "one UnityPerMaterial buffer, shared by every pass through HLSLINCLUDE");
            Assert.That(source, Does.Contain("multi_compile_instancing"));
        }

        [Test]
        public void KindConstants_MatchTheKindTable()
        {
            var kinds = AssetDatabase.LoadAssetAtPath<DetailKinds>(DetailAtlasImport.KindsAssetPath);
            Assert.IsNotNull(kinds);
            var rows = Regex.Matches(File.ReadAllText(DetailHlslPath),
                @"float4\(1\.0 / ([0-9.]+),\s*1\.0 / ([0-9.]+),\s*([0-9.]+),\s*([0-9.]+)\), // (\d+)");
            Assert.AreEqual(DetailKinds.SliceCount, rows.Count, "16 rows in MogulDetailKinds");
            foreach (Match row in rows)
            {
                var index = int.Parse(row.Groups[5].Value, CultureInfo.InvariantCulture);
                var e = kinds.Get(index);
                float F(int g) => float.Parse(row.Groups[g].Value, CultureInfo.InvariantCulture);
                Assert.AreEqual(e.TileU, F(1), 1e-4f, $"kind {index} tile u");
                Assert.AreEqual(e.TileV, F(2), 1e-4f, $"kind {index} tile v");
                Assert.AreEqual(e.Smoothness, F(3), 1e-4f, $"kind {index} smoothness");
                Assert.AreEqual(e.Metallic, F(4), 1e-4f, $"kind {index} metallic");
            }
        }
    }
}
