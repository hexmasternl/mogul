using Mogul.Simulation.Session;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Simulation.Visitors;
using Mogul.UI.Details;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine.UIElements;

namespace Mogul.Tests.Visitors
{
    /// <summary>The ski school details (game-play-ski-school-lessons task 5.1), on the content built without the Game scene.</summary>
    public sealed class SkiSchoolDetailsContentTests
    {
        private static GameSession Session()
        {
            var f = new HeightField(101, 101, 2f);
            for (var z = 0; z < 101; z++)
            {
                for (var x = 0; x < 101; x++)
                {
                    f[x, z] = 1200f;
                }
            }

            var session = GameSession.FromMap(f, new MapCover());
            session.Calendar.Set(VisitorSystem.At(VisitorSim.DayOf(2027, 1, 12), 10.0)); // in the season
            return session;
        }

        private static ConfirmDialog Dialog()
        {
            var root = new VisualElement();
            root.Add(new Label { name = "details-confirm-message" });
            root.Add(new Button { name = "details-confirm-ok" });
            root.Add(new Button { name = "details-confirm-cancel" });
            return new ConfirmDialog(root);
        }

        private static (GameSession, SkiSchoolDetailsContent, ConfirmDialog) Open()
        {
            var session = Session();
            var school = session.SkiSchools.Add(new float2(100f, 100f), 0f, 1200f);
            var dialog = Dialog();
            var content = new SkiSchoolDetailsContent(() => session, school.Id, dialog);
            content.Refresh();
            return (session, content, dialog);
        }

        [Test]
        public void HiringRaisesCapacityAndCost()
        {
            var (session, content, _) = Open();
            Assert.IsTrue(content.IsValid);
            Assert.AreEqual("Ski school", content.Title);
            Assert.AreEqual("3 of 10", content.InstructorsLabel.text);
            StringAssert.Contains("190", content.WageLabel.text);
            var school = new StructureRef(StructureKind.SkiSchool, content.SchoolId);
            var before = session.RunningCostPerHourTaler(school);
            var costBefore = content.Facts.RunningCostLabel.text;

            content.Hire();
            Assert.AreEqual("4 of 10", content.InstructorsLabel.text, "one more group per session");
            Assert.AreEqual(before + 190.0 / 24.0, session.RunningCostPerHourTaler(school), 1e-6, "the wage is in the running cost");
            Assert.AreNotEqual(costBefore, content.Facts.RunningCostLabel.text);

            for (var i = 0; i < 10; i++)
            {
                content.Hire();
            }

            Assert.AreEqual("10 of 10", content.InstructorsLabel.text);
            Assert.IsFalse(content.HireButton.enabledSelf, "Hire instructor is disabled at 10");
        }

        [Test]
        public void PriceByTouch_TwoTapsOnMinus_Take55To45_ForEverySchool()
        {
            var (session, content, _) = Open();
            Assert.AreEqual(45, content.PriceOf(LessonType.KidsGroup));
            Assert.AreEqual(55, content.PriceOf(LessonType.AdultGroup));
            Assert.AreEqual(160, content.PriceOf(LessonType.Private));
            for (var i = 0; i < 2; i++)
            {
                content.SetPrice(LessonType.AdultGroup, content.PriceOf(LessonType.AdultGroup) - LessonPrices.Step); // a tap on −
            }

            Assert.AreEqual(45, content.PriceOf(LessonType.AdultGroup));
            Assert.AreEqual(45, session.Visitors.LessonPrices[LessonType.AdultGroup]);
            Assert.AreEqual("45", content.FieldOf(LessonType.AdultGroup).value);

            var other = session.SkiSchools.Add(new float2(140f, 100f), 0f, 1200f);
            var second = new SkiSchoolDetailsContent(() => session, other.Id, Dialog());
            second.Refresh();
            Assert.AreEqual(45, second.PriceOf(LessonType.AdultGroup), "one price for every ski school");

            content.SetPrice(LessonType.Private, 1500);
            Assert.AreEqual(999, content.PriceOf(LessonType.Private));
        }

        [Test]
        public void DismissAtMinimum_IsDisabled_AndDismissAsksFirst()
        {
            var (session, content, dialog) = Open();
            Assert.IsFalse(content.DismissButton.enabledSelf, "Dismiss is disabled at 3");

            content.Hire();
            Assert.IsTrue(content.DismissButton.enabledSelf);
            content.AskDismiss();
            Assert.IsTrue(dialog.IsOpen, "a confirm step");
            Assert.AreEqual(4, session.SkiSchools.Find(content.SchoolId).Instructors, "nothing changes before Confirm");
            dialog.Confirm();
            Assert.AreEqual(3, session.SkiSchools.Find(content.SchoolId).Instructors);
            Assert.AreEqual("3 of 10", content.InstructorsLabel.text);
            Assert.IsFalse(content.DismissButton.enabledSelf);
        }

        [Test]
        public void TodaysFigures_ShowPupilsRefusalsAndIncome()
        {
            var (session, content, _) = Open();
            Assert.AreEqual("None", content.SessionsLabel.text);
            Assert.AreEqual("0", content.PupilsLabel.text);
            session.Visitors.Income.SkiSchool(new StructureRef(StructureKind.SkiSchool, content.SchoolId), 110);
            content.Refresh();
            StringAssert.Contains("110", content.IncomeTodayLabel.text);
            StringAssert.Contains("110", content.IncomeSeasonLabel.text);
        }

        [Test]
        public void Targets_AreAtLeast44ReferencePixels()
        {
            var (_, content, _) = Open();
            foreach (var type in new[] { LessonType.KidsGroup, LessonType.AdultGroup, LessonType.Private })
            {
                foreach (var button in new[] { content.MinusOf(type), content.PlusOf(type) })
                {
                    Assert.IsTrue(button.ClassListContains("details-panel__control"), "details-panel__control: 48 px");
                }
            }

            Assert.IsTrue(content.HireButton.ClassListContains("details-panel__control"), "details-panel__control: 48 px");
            Assert.IsTrue(content.DismissButton.ClassListContains("details-panel__control"), "details-panel__control: 48 px");
        }
    }
}
