using System.Linq;
using Mogul.Presentation.Staff;
using Mogul.Simulation.Visitors.Appearance;
using NUnit.Framework;

namespace Mogul.Tests.Visitors
{
    /// <summary>
    /// The fixed staff looks (game-art-detail-staff-uniforms 2.1, spec staff-figures "Only skin, hair and height vary"):
    /// the uniform swatches are fixed per kind, skin, hair, height and sex come from the staff id.
    /// </summary>
    public sealed class StaffLookTests
    {
        private static readonly ColourRegion[] Uniform =
            { ColourRegion.Jacket, ColourRegion.Trousers, ColourRegion.Headwear, ColourRegion.Accent, ColourRegion.Equipment };

        [TestCase(StaffKind.Instructor)]
        [TestCase(StaffKind.Worker)]
        [TestCase(StaffKind.Medic)]
        public void TwoIdsOfOneKind_DifferOnlyInSkinHairHeightOrSex(StaffKind kind)
        {
            var looks = Enumerable.Range(1, 40).Select(id => StaffLook.For(kind, id)).ToArray();
            foreach (var look in looks)
            {
                foreach (var region in Uniform)
                {
                    Assert.AreEqual(looks[0][region], look[region], $"{kind} {region}");
                }

                Assert.That(VisitorPalettes.SkinTones, Does.Contain(look.Skin));
                Assert.That(VisitorPalettes.HairColours, Does.Contain(look.Hair));
                Assert.That(look.HeightScale, Is.InRange(VisitorAppearance.MinHeightScale, VisitorAppearance.MaxHeightScale));
                Assert.That(look.CharacterId, Does.StartWith("staff." + kind.ToString().ToLowerInvariant() + "."));
            }

            Assert.Greater(looks.Select(l => l.Skin).Distinct().Count(), 1, "skin varies");
            Assert.Greater(looks.Select(l => l.Hair).Distinct().Count(), 1, "hair varies");
            Assert.Greater(looks.Select(l => l.HeightScale).Distinct().Count(), 1, "height varies");
            Assert.AreEqual(2, looks.Select(l => l.CharacterId).Distinct().Count(), "both sexes");
        }

        [Test]
        public void SameId_GivesTheSameLook()
        {
            for (var id = 0; id < 20; id++)
            {
                Assert.AreEqual(StaffLook.For(StaffKind.Worker, id), StaffLook.For(StaffKind.Worker, id));
                Assert.AreEqual(StaffLook.For(StaffKind.Instructor, id, VisitorSex.Female), StaffLook.For(StaffKind.Instructor, id, VisitorSex.Female));
            }
        }

        [Test]
        public void Uniforms_FollowTheStaffMarksTable()
        {
            Assert.AreEqual(StaffLook.InstructorOrange, StaffLook.For(StaffKind.Instructor, 1).Jacket);
            Assert.AreEqual(VisitorPalettes.Snow, StaffLook.For(StaffKind.Instructor, 1).Headwear);
            Assert.AreEqual(VisitorPalettes.SignalRed, StaffLook.For(StaffKind.Worker, 1).Jacket);
            Assert.AreEqual(VisitorPalettes.Rubber, StaffLook.For(StaffKind.Worker, 1).Headwear);
            Assert.AreEqual(VisitorPalettes.Snow, StaffLook.For(StaffKind.Medic, 1).Jacket);
            Assert.AreEqual(VisitorPalettes.SignalRed, StaffLook.For(StaffKind.Medic, 1).Headwear);
            Assert.AreEqual("staff.instructor.female", StaffLook.For(StaffKind.Instructor, 7, VisitorSex.Female).CharacterId);
        }
    }
}
