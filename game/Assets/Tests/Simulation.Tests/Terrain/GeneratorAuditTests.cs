using Mogul.Simulation.Terrain.Generation;
using NUnit.Framework;

namespace Mogul.Tests.Terrain
{
    /// <summary>The default generator settings, at 8 m, meet every base-terrain and terrain-cover rule.</summary>
    public sealed class GeneratorAuditTests
    {
        [Test]
        public void Generator_DefaultSettings_PassesFullAudit()
        {
            var map = GeneratorFixture.Coarse;
            var report = MapAudit.Run(map);
            CollectionAssert.IsEmpty(map.Warnings, string.Join("\n", map.Warnings));
            Assert.IsTrue(report.Passed, report.ToString());
        }
    }
}
