using Mogul.Simulation.Snow;
using NUnit.Framework;

namespace Mogul.Tests.Snow
{
    /// <summary>Snow level thresholds on buildings (apartment design §5).</summary>
    public sealed class BuildingSnowTests
    {
        [TestCase(0f, ApartmentSnowLevel.None)]
        [TestCase(0.99f, ApartmentSnowLevel.None)]
        [TestCase(1f, ApartmentSnowLevel.Light)]
        [TestCase(9.99f, ApartmentSnowLevel.Light)]
        [TestCase(10f, ApartmentSnowLevel.Moderate)]
        [TestCase(29.99f, ApartmentSnowLevel.Moderate)]
        [TestCase(30f, ApartmentSnowLevel.Heavy)]
        [TestCase(45f, ApartmentSnowLevel.Heavy)]
        public void Classify_Thresholds(float depthCm, ApartmentSnowLevel expected)
        {
            Assert.AreEqual(expected, BuildingSnow.Classify(depthCm));
        }

        [Test]
        public void NewGame_IsModerate_FifteenCentimetresMoreIsHeavy()
        {
            Assert.AreEqual(ApartmentSnowLevel.Moderate, BuildingSnow.Classify(BuildingSnow.DepthCm(0f)));
            Assert.AreEqual(ApartmentSnowLevel.Heavy, BuildingSnow.Classify(BuildingSnow.DepthCm(15f)));
        }
    }
}
