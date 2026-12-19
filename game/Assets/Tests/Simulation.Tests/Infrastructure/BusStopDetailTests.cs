using Mogul.Presentation.Infrastructure;
using NUnit.Framework;

namespace Mogul.Tests.Infrastructure
{
    /// <summary>
    /// The detailed bus stops (game-art-detail-infrastructure task 5.3, design D6): the shelter design comes from the
    /// stop id (stable over loads, about half each), and the line plate shows the serving lines' ids, lowest first, up
    /// to three, or stays blank.
    /// </summary>
    public sealed class BusStopDetailTests
    {
        [Test]
        public void TheDesign_ComesFromTheStopId_AboutHalfEach()
        {
            var glass = 0;
            for (var id = 1; id <= 200; id++)
            {
                var d = InfrastructurePresenter.StopDesign(id);
                Assert.That(d, Is.InRange(0, 1));
                Assert.AreEqual(d, InfrastructurePresenter.StopDesign(id), "the same design every time (and after a load)");
                glass += d;
            }

            Assert.That(glass, Is.InRange(70, 130), "roughly half the stops show each design");
        }

        [Test]
        public void ThePlate_ShowsTheLineIds_LowestFirst_UpToThree_OrIsBlank()
        {
            Assert.AreEqual(-1, InfrastructurePresenter.PlateNumber(new int[0]), "blank on no line");
            Assert.AreEqual(2, InfrastructurePresenter.PlateNumber(new[] { 2 }), "line 2 shows 2");
            Assert.AreEqual(13, InfrastructurePresenter.PlateNumber(new[] { 3, 1 }), "lowest first");
            Assert.AreEqual(123, InfrastructurePresenter.PlateNumber(new[] { 4, 3, 2, 1 }), "at most three");
            Assert.AreEqual(12, InfrastructurePresenter.PlateNumber(new[] { 14, 12 }), "two-digit ids: the lowest");
        }
    }
}
