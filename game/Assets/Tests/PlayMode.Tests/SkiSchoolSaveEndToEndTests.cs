using System.Collections;
using System.Linq;
using Mogul.Presentation.Buildings.Services;
using Mogul.Presentation.Saving;
using Mogul.Simulation.Services.SkiSchool;
using Mogul.Tools.Services;
using Mogul.UI.Build;
using Mogul.UI.Build.Services;
using Mogul.UI.Game;
using Mogul.UI.Shell;
using NUnit.Framework;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Mogul.Tests
{
    /// <summary>
    /// Build a ski garden and a ski school in the Game scene, save and continue (assets-ski-school task 5.4, spec
    /// ski-school-build-tool "Save and continue"): the garden goes through the Services tool's placement mode, the
    /// school through its command; after Continue both stand in the same places, the school keeps its 5 instructors
    /// with 5 figures in the garden, and the Ski school card is enabled. This stands in for the interactive check.
    /// </summary>
    public sealed class SkiSchoolSaveEndToEndTests : SaveFixture
    {
        private static ServiceBuildTool Tool => Object.FindAnyObjectByType<ServiceBuildTool>();

        private static SkiSchoolBuildMode Mode => Object.FindAnyObjectByType<SkiSchoolBuildMode>();

        private static GameSceneController Hud => Object.FindAnyObjectByType<GameSceneController>();

        [UnityTest]
        public IEnumerator GardenAndSchool_SaveAndContinue_StandWithTheirInstructors()
        {
            Boot(catalog: new FileSaveCatalog());
            yield return LoadMainMenu();
            Click(Q("new-game"));
            yield return WaitForGameScene();
            yield return null;

            // The garden through the build row, the picker and the placement mode.
            Click(Hud.BuildMenu.BuildButton);
            yield return null;
            Click(Hud.BuildMenu.TileOf(BuildCategory.Services));
            yield return null;
            yield return SkiSchoolBuildModeTests.ShowCard(SkiSchoolIssueText.GardenKey);
            Click(Tool.Picker.CardOf(SkiSchoolIssueText.GardenKey));
            yield return null;
            Mode.MoveTo(SkiSchoolBuildModeTests.GardenSpot(Game, Mode.YawDegrees, r => r.IsValid));
            Click(Mode.StepBar.ConfirmButton);
            yield return null;
            Assert.AreEqual(1, Game.SkiGardens.Count);
            var garden = Game.SkiGardens.All[0];

            var school = new BuildSkiSchoolCommand(SkiSchoolBuildModeTests.SchoolSpot(Game, 0f, garden.Centre), 0f).Execute(Game);
            Assert.IsTrue(school.Built, school.Placement.Issue.ToString());
            Assert.IsTrue(new HireInstructorCommand(school.School.Id).Execute(Game));
            Assert.IsTrue(new HireInstructorCommand(school.School.Id).Execute(Game));
            yield return null;
            Assert.AreEqual(5, Object.FindAnyObjectByType<SkiInstructorPresenter>().FiguresOf(school.School.Id).Count);

            var gardens = Game.SkiGardens.All.Select(g => (g.Id, g.Centre, g.YawDegrees)).ToArray();
            var schools = Game.SkiSchools.All.Select(s => (s.Id, s.Centre, s.YawDegrees, s.FloorAltitude, s.Instructors)).ToArray();

            Click(GameUi.MainMenuButton);
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.MainMenuScene && Menu != null, "the main menu", 1200);
            yield return null;
            Click(Q("continue"));
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene, "the Game scene", 1200);
            yield return WaitForGameScene();
            yield return null;

            CollectionAssert.AreEqual(gardens, Game.SkiGardens.All.Select(g => (g.Id, g.Centre, g.YawDegrees)).ToArray());
            CollectionAssert.AreEqual(schools, Game.SkiSchools.All.Select(s => (s.Id, s.Centre, s.YawDegrees, s.FloorAltitude, s.Instructors)).ToArray());
            Assert.AreEqual(5, Game.SkiSchools.All[0].Instructors);

            var presenter = Object.FindAnyObjectByType<SkiSchoolPresenter>();
            Assert.AreEqual(1, presenter.Gardens.Count, "the garden stands again");
            Assert.AreEqual(1, presenter.Schools.Count, "the school stands again");
            Assert.AreEqual(garden.Centre.x, presenter.Gardens[0].transform.position.x, 1e-3f);
            Assert.AreEqual(5, Object.FindAnyObjectByType<SkiInstructorPresenter>().FiguresOf(school.School.Id).Count, "five figures in the garden");

            Click(Hud.BuildMenu.BuildButton);
            yield return null;
            Click(Hud.BuildMenu.TileOf(BuildCategory.Services));
            yield return null;
            Assert.IsTrue(Tool.Picker.CardOf(SkiSchoolIssueText.SchoolKey).enabledSelf, "the Ski school card is enabled after loading a garden");
            Click(Tool.Picker.CancelButton);
            yield return null;
        }
    }
}
