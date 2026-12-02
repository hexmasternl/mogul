using System.IO;
using System.Linq;
using Mogul.Editor.Import;
using NUnit.Framework;
using Unity.VectorGraphics;
using Unity.VectorGraphics.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>The background layers import as aligned vector images within the vertex budget.</summary>
    public sealed class BackgroundImportTests
    {
        /// <summary>Vertices per layer after tessellation; keeps the whole scene well inside the 1 ms UI budget.</summary>
        public const int VertexBudgetPerLayer = 12000;

        private static string[] LayerPaths =>
            Directory.GetFiles(Path.Combine(ProjectPaths.MogulAssets, "Content", "UI", "MainMenu", "Background"), "*.svg", SearchOption.AllDirectories)
                .Select(p => "Assets" + p.Substring(Application.dataPath.Length).Replace('\\', '/'))
                .OrderBy(p => p)
                .ToArray();

        [Test]
        public void EveryLayerIsAVectorImageOnTheFullArtboard()
        {
            Assert.AreEqual(16, LayerPaths.Length);
            foreach (var path in LayerPaths)
            {
                var importer = AssetImporter.GetAtPath(path) as SVGImporter;
                Assert.IsNotNull(importer, path);
                Assert.AreEqual(SVGType.VectorImage, importer.SvgType, path);
                Assert.AreEqual(ViewportOptions.PreserveViewport, importer.ViewportOptions, path);

                var image = AssetDatabase.LoadAssetAtPath<VectorImage>(path);
                Assert.IsNotNull(image, path);
                Assert.AreEqual(2f, image.width / image.height, 0.01f, $"{path} keeps the 2:1 artboard");
            }
        }

        [Test]
        public void EveryLayerStaysWithinTheVertexBudget()
        {
            var report = new System.Text.StringBuilder();
            var over = new System.Collections.Generic.List<string>();
            var total = 0;
            foreach (var path in LayerPaths)
            {
                using var reader = new StreamReader(Path.Combine(ProjectPaths.Project, path));
                var scene = SVGParser.ImportSVG(reader, ViewportOptions.PreserveViewport);
                var geometry = VectorUtils.TessellateScene(scene.Scene, MainMenuBackgroundImport.Tessellation);
                var vertices = geometry.Sum(g => g.Vertices.Length);
                total += vertices;
                report.AppendLine($"{path}: {vertices}");
                if (vertices > VertexBudgetPerLayer)
                {
                    over.Add($"{path}: {vertices}");
                }
            }

            Debug.Log($"Main menu background vertices (total {total}):\n{report}");
            Assert.IsEmpty(over, $"Over the {VertexBudgetPerLayer}-vertex budget:\n{string.Join("\n", over)}\nAll layers:\n{report}");
        }
    }
}
