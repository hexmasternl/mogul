using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Infrastructure;
using Mogul.Tests.Economy.ResortValue;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Infrastructure
{
    /// <summary>The Lift access item of the Services checklist (game-play-parking-roads-shuttle 5.1).</summary>
    public sealed class LiftAccessTests
    {
        private static readonly float2[] Bases = { new float2(0f, 0f) };

        private static readonly (float2, int)[] Homes = { (new float2(0f, 100f), 100), (new float2(1000f, 0f), 100) };

        private static ServicesProvider Provider(float? liftAccess)
        {
            var provider = new ServicesProvider(new FixedServices(new ServiceChecklist(1, 2, true, liftAccess: liftAccess)));
            provider.Prepare(new FactorContext(ResortValueTuning.CreateDefault(), 100f));
            return provider;
        }

        [Test]
        public void AShuttleLine_RaisesLiftAccessFrom50To100_AndServicesWithIt()
        {
            var without = LiftAccess.Percent(Bases, new List<IReadOnlyList<float2>>(), Homes);
            Assert.AreEqual(50f, without.Value, 1e-3f, "100 beds by the lift, 100 beds 1 km away");
            var line = new List<IReadOnlyList<float2>> { new[] { new float2(1000f, 100f), new float2(0f, 50f) } };
            var with = LiftAccess.Percent(Bases, line, Homes);
            Assert.AreEqual(100f, with.Value, 1e-3f, "a line stops by the far beds and by the lift");

            var expert = new SegmentTable(ResortValueTuning.CreateDefault()).Segments.First(s => s.Skill == SkillProfile.Expert);
            Assert.Greater(Provider(with).Score(expert), Provider(without).Score(expert), "the Services score rises");
            Assert.AreEqual("Homes are far from the lifts", Provider(without).AmenityReason(SkillProfile.Expert));
            Assert.IsNull(Provider(with).AmenityReason(SkillProfile.Expert));
        }

        [Test]
        public void NoBedsAndNoSpaces_LeaveTheItemOut()
        {
            Assert.IsNull(LiftAccess.Percent(Bases, new List<IReadOnlyList<float2>>(), new (float2, int)[0]));
            var list = new ServiceChecklist(1, 2, true);
            Assert.IsFalse(list.LiftAccess.HasValue);
            Assert.AreEqual(Provider(null).Score(new SegmentTable(ResortValueTuning.CreateDefault()).Segments[0]), 100f, 1e-3f,
                "school and first aid only");
        }

        [Test]
        public void ALineThatReachesNoLift_DoesNotCount()
        {
            var line = new List<IReadOnlyList<float2>> { new[] { new float2(1000f, 100f), new float2(600f, 0f) } };
            Assert.AreEqual(50f, LiftAccess.Percent(Bases, line, Homes).Value, 1e-3f);
        }
    }
}
