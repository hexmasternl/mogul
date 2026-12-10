using Mogul.Presentation.Slopes;
using Mogul.Simulation.Grooming;
using NUnit.Framework;
using static Mogul.Tests.Grooming.GroomingTestWorld;

namespace Mogul.Tests.Grooming
{
    /// <summary>groomer-visuals "Corduroy after grooming" and "Moguls are visible" (task 5.3).</summary>
    public sealed class SlopeSurfaceTests
    {
        [Test]
        public void Corduroy_FromTheEndOfGrooming_Until1900TheNextDay_OnlyOnGroomedSlopes()
        {
            var session = NightRunStepTests.Resort(1, out var slopes);
            var other = BuildSlope(session, 1100f, 1500f, 600f, 60f);
            session.SetSlopeGrooming(other.Id, false);
            session.Grooming.Step(At(12, 3, 18, 59), At(12, 3, 19));
            var leg = session.Grooming.CurrentRun.RouteOf(session.ServiceBuildings.All[0].Id, 0).Legs[0];
            session.Grooming.Step(At(12, 3, 19), (long)leg.GroomEndSeconds + 1);
            session.Calendar.Set((long)leg.GroomEndSeconds + 1);
            Assert.That(session.Grooming.SurfaceOf(slopes[0].Id), Is.EqualTo(SlopeSurface.Corduroy), "as soon as grooming ends");

            session.Grooming.Step((long)leg.GroomEndSeconds + 1, At(12, 4, 8));
            session.Calendar.Set(At(12, 4, 9));
            Assert.That(session.Grooming.SurfaceOf(slopes[0].Id), Is.EqualTo(SlopeSurface.Corduroy), "the morning after");
            Assert.That(session.Grooming.SurfaceOf(other.Id), Is.EqualTo(SlopeSurface.Packed), "not groomed that night");
            session.Calendar.Set(At(12, 4, 18, 59));
            Assert.That(session.Grooming.SurfaceOf(slopes[0].Id), Is.EqualTo(SlopeSurface.Corduroy));
            session.Calendar.Set(At(12, 4, 19));
            Assert.That(session.Grooming.SurfaceOf(slopes[0].Id), Is.EqualTo(SlopeSurface.Packed), "packed again from 19:00 the next day");
        }

        [Test]
        public void Moguls_ShowByLevel_AndLevel0ShowsNoBumps()
        {
            var session = Session(At(11, 20, 10));
            var slope = BuildSlope(session);
            Assert.That(session.Grooming.SurfaceOf(slope.Id), Is.EqualTo(SlopeSurface.Packed));
            session.Calendar.Set(At(11, 25, 9));
            Assert.That(session.Grooming.SurfaceOf(slope.Id), Is.EqualTo(SlopeSurface.Moguls1));
            session.Calendar.Set(At(11, 28, 9));
            Assert.That(session.Grooming.SurfaceOf(slope.Id), Is.EqualTo(SlopeSurface.Moguls2));
            session.Calendar.Set(At(12, 1, 9));
            Assert.That(session.Grooming.SurfaceOf(slope.Id), Is.EqualTo(SlopeSurface.Moguls3));
        }

        [Test]
        public void HigherLevels_HaveLargerDenserStrongerBumps_AndPackedSnowNoTexture()
        {
            Assert.That(SlopeSurfaceTextures.TextureOf(SlopeSurface.Packed), Is.Null);
            Assert.That(SlopeSurfaceTextures.TextureOf(SlopeSurface.Corduroy), Is.Not.Null);
            Assert.That(SlopeSurfaceTextures.TextureOf(SlopeSurface.Moguls3), Is.Not.SameAs(SlopeSurfaceTextures.TextureOf(SlopeSurface.Moguls1)));
            var l1 = SlopeSurfaceTextures.TilingOf(SlopeSurface.Moguls1, 40f);
            var l3 = SlopeSurfaceTextures.TilingOf(SlopeSurface.Moguls3, 40f);
            Assert.That(l3.y, Is.GreaterThan(l1.y), "denser along the slope");
            Assert.That(SlopeSurfaceTextures.BumpContrast(3), Is.GreaterThan(SlopeSurfaceTextures.BumpContrast(1)));
            Assert.That(SlopeSurfaceTextures.BumpContrast(0), Is.EqualTo(0f));
            Assert.That(SlopeSurfaceTextures.TilingOf(SlopeSurface.Corduroy, 40f).x, Is.EqualTo(40f), "0.5 m stripes across a 40 m strip");
        }
    }
}
