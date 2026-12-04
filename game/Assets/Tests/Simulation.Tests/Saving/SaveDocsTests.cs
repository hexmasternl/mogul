using System.IO;
using Mogul.Simulation.Saving;
using NUnit.Framework;

namespace Mogul.Tests.Saving
{
    /// <summary>The docs describe the save system the code has (game-save-game task 5.2).</summary>
    public sealed class SaveDocsTests
    {
        private static string Engine => File.ReadAllText(Path.Combine(ProjectPaths.Repository, "docs", "engine.md"));

        [Test]
        public void EngineDoc_DescribesTheFormat_TheFolder_AndTheVersion()
        {
            var doc = Engine;
            StringAssert.Contains("`<slug>.mgl`", doc);
            StringAssert.Contains($"`SaveFormat.Current`, {SaveFormat.Current}", doc);
            StringAssert.Contains($"`\"{System.Text.Encoding.ASCII.GetString(new[] { (byte)'M', (byte)'O', (byte)'G', (byte)'L' })}\"`", doc);
            StringAssert.Contains($"{SavePaths.Folder}/{SavePaths.SubFolder}", doc);
            StringAssert.Contains($"{TerrainSnapshot.BlockSize} × {TerrainSnapshot.BlockSize}-sample blocks", doc);
            StringAssert.Contains("`.mgl.bak`", doc);
            StringAssert.Contains("every 5 minutes", doc);
        }

        [Test]
        public void GamePlan_MarksTheSaveSystemDecided_AndCloudSavesOpen()
        {
            var plan = File.ReadAllText(Path.Combine(ProjectPaths.Repository, "docs", "game-plan.md"));
            StringAssert.Contains("~~Save system~~ Decided", plan);
            StringAssert.Contains("Cloud saves", plan);
        }
    }
}
