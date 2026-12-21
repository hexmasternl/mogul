using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Maintenance;
using Mogul.Simulation.Visitors;
using NUnit.Framework;

namespace Mogul.Tests.Economy
{
    /// <summary>
    /// No economic value is left as a constant in the simulation (balance-parameters "One balance file holds every
    /// economic value"; game-economy-balance-parameters task 3.7). Save snapshot defaults under <c>Saving/</c> are the
    /// values an old save without the field loads with, part of the save format, and are not scanned.
    /// </summary>
    public sealed class MoneyConstantSweepTests
    {
        private static readonly Regex MoneyConstant = new Regex(
            @"(const\s+(int|long|double|float)\s+\w*(Taler|Price|Wage|Fee)\w*\s*=\s*[0-9])|" +
            @"(public\s+(int|long)\s+\w*(Taler|Price|Wage|Fee|LessonValue)\w*\s*=\s*[0-9][0-9_]*\s*;)|" +
            @"(new\s+(LiftPrice|BuildingPrice|AccommodationOptionPrice)\s*\(\s*[A-Za-z.]*\s*,?\s*""?[^)]*[0-9]{3})");

        [Test]
        public void TheSimulation_HasNoMoneyConstants()
        {
            var root = Path.Combine(ProjectPaths.MogulAssets, "Simulation");
            var hits = Directory.GetFiles(root, "*.cs", SearchOption.AllDirectories)
                .Where(f => !f.Replace('\\', '/').Contains("/Saving/") && !f.Replace('\\', '/').Contains("/Economy/Balance/"))
                .SelectMany(f => File.ReadAllLines(f).Select((line, i) => (f, i, line)))
                .Where(x => MoneyConstant.IsMatch(x.line))
                .Select(x => $"{Path.GetFileName(x.f)}:{x.i + 1}: {x.line.Trim()}")
                .ToList();
            Assert.IsEmpty(hits, "money constants outside the balance file:\n" + string.Join("\n", hits));
        }

        [Test]
        public void TheSweptValues_ComeFromTheShippedFile()
        {
            var b = BalanceCatalogue.Shipped;
            Assert.AreEqual(190L, b.Staff.InstructorWagePerDayTaler);
            Assert.AreEqual(200L, b.Rescue.PatrollerWagePerDayTaler);
            Assert.AreEqual(400L, b.Rescue.ModerateTreatmentFeeTaler);
            Assert.AreEqual(80L, b.Rescue.MinorTreatmentFeeTaler);
            Assert.AreEqual(1_500L, InspectionTable.Fee(LiftKind.ButtonLift));
            Assert.AreEqual(2_500L, InspectionTable.Fee(LiftKind.TBar));
            Assert.AreEqual(5_000L, InspectionTable.Fee(LiftKind.FixedGripChair));
            Assert.AreEqual(8_000L, InspectionTable.Fee(LiftKind.Detachable));
            Assert.AreEqual(10_000L, InspectionTable.Fee(LiftKind.Gondola));
            Assert.AreEqual(12_000L, InspectionTable.Fee(LiftKind.CableCar));
            Assert.AreEqual(8, AmenityTuning.LockerExpectedPrice);
            Assert.AreEqual(5, AmenityTuning.LockerDefaultPrice);
            Assert.AreEqual(99, AmenityTuning.LockerMaxPrice);
            Assert.AreEqual(45, LessonPrices.DefaultKidsGroup);
            Assert.AreEqual(55, LessonPrices.DefaultAdultGroup);
            Assert.AreEqual(160, LessonPrices.DefaultPrivate);
            Assert.AreEqual(999, LessonPrices.MaxPrice);
            Assert.AreEqual(50, b.Visitors.LessonValueTaler(LessonType.KidsGroup));
            Assert.AreEqual(60, b.Visitors.LessonValueTaler(LessonType.AdultGroup));
            Assert.AreEqual(180, b.Visitors.LessonValueTaler(LessonType.Private));
        }
    }
}
