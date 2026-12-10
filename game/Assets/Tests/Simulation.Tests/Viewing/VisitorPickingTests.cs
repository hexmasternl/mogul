using System.Collections.Generic;
using Mogul.Simulation.Viewing;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Viewing
{
    /// <summary>visitor-inspection "Selecting a visitor" (game-play-visitor-inspect 3.1): the picking rule.</summary>
    public sealed class VisitorPickingTests
    {
        private static List<PickCandidate> At(params (int Id, float X, float Y, float Depth)[] items)
        {
            var list = new List<PickCandidate>();
            foreach (var i in items)
            {
                list.Add(new PickCandidate(i.Id, new float2(i.X, i.Y), i.Depth));
            }

            return list;
        }

        [Test]
        public void ATapFifteenPixelsBesideASkier_PicksThem()
        {
            var skier = At((7, 500f, 300f, 80f));
            Assert.AreEqual(7, VisitorPicking.Pick(skier, new float2(515f, 300f), VisitorPicking.HalfTargetPx));
            Assert.AreEqual(7, VisitorPicking.Pick(skier, new float2(500f, 285f), VisitorPicking.HalfTargetPx));
        }

        [Test]
        public void ATapOutsideTheFortyFourPixelSquare_PicksNothing()
        {
            var skier = At((7, 500f, 300f, 80f));
            Assert.AreEqual(0, VisitorPicking.Pick(skier, new float2(523f, 300f), VisitorPicking.HalfTargetPx));
            Assert.AreEqual(0, VisitorPicking.Pick(skier, new float2(500f, 277f), VisitorPicking.HalfTargetPx));
            Assert.AreEqual(0, VisitorPicking.Pick(new List<PickCandidate>(), float2.zero, VisitorPicking.HalfTargetPx));
        }

        [Test]
        public void TheNearestToTheTapWins_ThenTheNearerToTheCamera_ThenTheLowerId()
        {
            var tap = new float2(100f, 100f);
            Assert.AreEqual(2, VisitorPicking.Pick(At((1, 110f, 100f, 50f), (2, 104f, 100f, 90f)), tap, 22f));
            Assert.AreEqual(5, VisitorPicking.Pick(At((4, 110f, 100f, 70f), (5, 90f, 100f, 40f)), tap, 22f), "same distance: nearer to the camera");
            Assert.AreEqual(3, VisitorPicking.Pick(At((9, 110f, 100f, 40f), (3, 90f, 100f, 40f)), tap, 22f), "same distance and depth: the lower id");
        }

        [Test]
        public void TheTargetScalesWithTheScreenHeight_AndNeverShrinksBelowTheReference()
        {
            Assert.AreEqual(22f, VisitorPicking.HalfTarget(600f));
            Assert.AreEqual(22f, VisitorPicking.HalfTarget(720f));
            Assert.AreEqual(44f, VisitorPicking.HalfTarget(1440f));
        }
    }
}
