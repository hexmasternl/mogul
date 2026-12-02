using Mogul.Simulation.Snow;
using NUnit.Framework;

namespace Mogul.Tests.Snow
{
    /// <summary>Snow level thresholds on buildings (apartment design §5).</summary>
    public sealed class BuildingSnowTests
    {
        [TestCase(0f, BuildingSnowLevel.None)]
        [TestCase(0.99f, BuildingSnowLevel.None)]
        [TestCase(1f, BuildingSnowLevel.Light)]
        [TestCase(9.99f, BuildingSnowLevel.Light)]
        [TestCase(10f, BuildingSnowLevel.Moderate)]
        [TestCase(29.99f, BuildingSnowLevel.Moderate)]
        [TestCase(30f, BuildingSnowLevel.Heavy)]
        [TestCase(45f, BuildingSnowLevel.Heavy)]
        public void Classify_Thresholds(float depthCm, BuildingSnowLevel expected)
        {
            Assert.AreEqual(expected, BuildingSnow.Classify(depthCm));
        }

        [Test]
        public void NewGame_IsModerate_FifteenCentimetresMoreIsHeavy()
        {
            Assert.AreEqual(BuildingSnowLevel.Moderate, BuildingSnow.Classify(BuildingSnow.DepthCm(0f)));
            Assert.AreEqual(BuildingSnowLevel.Heavy, BuildingSnow.Classify(BuildingSnow.DepthCm(15f)));
        }
    }
}
