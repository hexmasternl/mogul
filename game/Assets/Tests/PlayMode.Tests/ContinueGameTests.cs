using System;
using System.Collections;
using System.IO;
using Mogul.Presentation.Viewing;
using Mogul.Simulation.Resort;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Viewing;
using Mogul.UI.Saving;
using Mogul.UI.Shell;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>Continue from the main menu (game-save-game task 4.2, continue-game spec, design §9).</summary>
    public sealed class ContinueGameTests : SaveFixture
    {
        private static string FixturesFolder =>
            Path.Combine(Application.dataPath, "Tests", "Simulation.Tests", "Saving", "Fixtures", "Refused");

        private IEnumerator MainMenuWithTheSaveFolder()
        {
            Boot(catalog: new FileSaveCatalog());
            yield return LoadMainMenu();
        }

        private IEnumerator NewGameWithTheSaveFolder()
        {
            yield return MainMenuWithTheSaveFolder();
            ClickNewGame();
            yield return WaitForGameScene();
        }

        private static IEnumerator BackToMainMenu()
        {
            yield return ClickMainMenu();
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.MainMenuScene && Menu != null && Menu.Message != null,
                "the main menu", 1200);
            yield return null;
        }

        private static IEnumerator ClickContinue(bool touch = false)
        {
            Assert.IsTrue(Q("continue").enabledSelf, "Continue is enabled");
            Click(Q("continue"), touch);
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene, "the Game scene", 1200);
        }

        /// <summary>After a failed Continue: the main menu with its panel.</summary>
        private static IEnumerator WaitForTheLoadErrorPanel()
        {
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.MainMenuScene && Menu != null
                                       && Menu.Message != null && Menu.Message.IsOpen, "the main menu with the load error", 1200);
        }

        [UnityTest]
        public IEnumerator WithNoSave_ContinueIsDisabled()
        {
            yield return MainMenuWithTheSaveFolder();
            Assert.IsFalse(Q("continue").enabledSelf);
            Assert.AreEqual(Mogul.UI.MainMenu.MainMenuController.ContinueCaptionNoSave, Menu.Root.Q<Label>("continue-caption").text);
        }

        [UnityTest]
        public IEnumerator SaveAndContinue_RestoresTheResort_TheGround_TheClockAndTheCamera([Values(false, true)] bool touch)
        {
            yield return NewGameWithTheSaveFolder();
            Assert.AreEqual(ResortRenameResult.Renamed, Game.Rename("Alpenrose", Array.Empty<string>()));
            yield return WaitForSaves();
            Game.InPlayArea = _ => true;
            var spot = FindFlattenSpot(24f);
            Assert.IsTrue(Game.Flatten(Game.PlanFlatten(spot, 24f)).Applied);
            PlayOn(30.0);
            CameraRig.Current.SetView(new CameraView(spot + new float2(40f, -30f), 35f, 30f, 420f));
            var view = CameraRig.Current.TargetView; // after the play-area limits
            var steps = Game.Clock.Steps;
            var heights = (float[])Game.Field.Heights.Clone();

            yield return BackToMainMenu();
            Assert.IsTrue(Q("continue").enabledSelf, "the main menu sees the save");
            yield return ClickContinue(touch);
            yield return WaitForGameScene();

            Assert.AreEqual("Alpenrose", Game.Resort.Name);
            Assert.AreEqual("alpenrose", Game.Resort.Slug);
            Assert.AreEqual(steps, Game.Clock.Steps, "the clock");
            CollectionAssert.AreEqual(heights, Game.Field.Heights, "the ground");
            Assert.AreEqual(1, Game.Flattens.Count);
            var restored = CameraRig.Current.TargetView;
            Assert.AreEqual(view.Focus.x, restored.Focus.x, 0.5f, "the camera");
            Assert.AreEqual(view.Focus.y, restored.Focus.y, 0.5f);
            Assert.AreEqual(view.Heading, restored.Heading, 0.5f);
            Assert.AreEqual(view.Distance, restored.Distance, 1f);
            StringAssert.EndsWith("alpenrose.mgl", Service.LoadedFrom);
        }

        [UnityTest]
        public IEnumerator SavingWithTheRoadsOverlayOn_ContinuesWithNoOverlayOn()
        {
            // game-ui-roads-overlay 4.3: the active overlay is a view setting and never saved.
            yield return NewGameWithTheSaveFolder();
            yield return WaitForSaves();
            Assert.IsTrue(MapOverlayService.Current.SetActive(MapOverlayIds.Roads), "the roads overlay turns on");
            Assert.AreEqual(MapOverlayIds.Roads, MapOverlayService.Current.ActiveId);
            yield return SaveAndWait();

            yield return BackToMainMenu();
            yield return ClickContinue();
            yield return WaitForGameScene();
            yield return null;
            Assert.IsNull(MapOverlayService.Current.Active, "the continued game starts with no overlay on");
            Assert.IsNotNull(MapOverlayService.Current.Find(MapOverlayIds.Roads), "the roads overlay is there to turn on");
        }

        [UnityTest]
        public IEnumerator ADamagedSave_LoadsTheBackup()
        {
            yield return NewGameWithTheSaveFolder();
            yield return SaveAndWait();
            PlayOn();
            yield return SaveAndWait();
            var slug = Game.Resort.Slug;
            yield return BackToMainMenu(); // saves once more: the main file and a good backup
            Assert.IsTrue(File.Exists(SavePaths.BackupFor(SavesDirectory, slug)));
            var again = File.ReadAllBytes(SavePaths.FileFor(SavesDirectory, slug));
            again[again.Length - 5] ^= 0x33;
            File.WriteAllBytes(SavePaths.FileFor(SavesDirectory, slug), again);

            yield return ClickContinue();
            yield return WaitForGameScene();
            StringAssert.EndsWith(".mgl.bak", Service.LoadedFrom, "the backup was loaded");
            Assert.AreEqual(slug, Game.Resort.Slug);
            CollectionAssert.AreEqual(again, File.ReadAllBytes(SavePaths.FileFor(SavesDirectory, slug)), "the damaged file is left as it was");
        }

        [UnityTest]
        public IEnumerator ADamagedSaveWithoutBackup_ReturnsToTheMainMenu_WithTheReason()
        {
            Directory.CreateDirectory(SavesDirectory);
            var file = Path.Combine(SavesDirectory, "damaged.mgl");
            File.Copy(Path.Combine(FixturesFolder, "damaged.mgl"), file);
            var before = File.ReadAllBytes(file);
            yield return MainMenuWithTheSaveFolder();
            yield return ClickContinue();
            yield return WaitForTheLoadErrorPanel();

            Assert.AreEqual(SavedTexts.LoadFailedTitle, Menu.Message.Title.text);
            StringAssert.Contains("damaged", Menu.Message.Text.text);
            CollectionAssert.AreEqual(before, File.ReadAllBytes(file), "the file is not changed");
            Assert.IsNull(SaveHub.LastLoadError, "the reason is shown once");

            yield return null;
            Click(Menu.Message.PrimaryButton);
            Assert.IsFalse(Menu.Message.IsOpen, "OK closes the message");
        }

        [UnityTest]
        public IEnumerator ASaveFromANewerVersion_IsRefused_NamingThatVersion()
        {
            Directory.CreateDirectory(SavesDirectory);
            File.Copy(Path.Combine(FixturesFolder, "newer-v99.mgl"), Path.Combine(SavesDirectory, "future.mgl"));
            yield return MainMenuWithTheSaveFolder();
            yield return ClickContinue();
            yield return WaitForTheLoadErrorPanel();
            Assert.AreEqual(SavedTexts.LoadFailedTitle, Menu.Message.Title.text);
            StringAssert.Contains("newer version", Menu.Message.Text.text);
            StringAssert.Contains("9.9.0", Menu.Message.Text.text);
        }

        /// <summary>Heights CRC of the base map before game-terrain-gentler-mountain-foot regenerated it (generator version 1).</summary>
        private const uint BaseMapBeforeTheGentlerFootCrc = 0x9faa12b7u;

        [UnityTest]
        public IEnumerator ASaveMadeOnTheMapBeforeTheGentlerFoot_IsRefused_WhileANewGameSavesAndContinues()
        {
            // game-terrain-gentler-mountain-foot 4.1: a new game saves and continues on the regenerated map ...
            yield return NewGameWithTheSaveFolder();
            yield return SaveAndWait();
            var slug = Game.Resort.Slug;
            yield return BackToMainMenu();
            yield return ClickContinue();
            yield return WaitForGameScene();
            Assert.AreEqual(slug, Game.Resort.Slug, "the new game continues");
            yield return BackToMainMenu();

            // ... and the same save, pointing at the old map's heights, is refused.
            var file = SavePaths.FileFor(SavesDirectory, slug);
            var (header, snapshot) = SaveFormat.Decode(File.ReadAllBytes(file));
            Assert.AreNotEqual(BaseMapBeforeTheGentlerFootCrc, snapshot.Map.HeightsCrc, "the shipped map is the regenerated one");
            snapshot.Map.HeightsCrc = BaseMapBeforeTheGentlerFootCrc;
            File.WriteAllBytes(file, SaveFormat.Encode(header, snapshot));
            var backup = SavePaths.BackupFor(SavesDirectory, slug);
            if (File.Exists(backup))
            {
                File.Delete(backup);
            }

            yield return ClickContinue();
            yield return WaitForTheLoadErrorPanel();
            StringAssert.Contains("made for a different map", Menu.Message.Text.text);
            Assert.IsTrue(File.Exists(file), "the file stays");
        }

        // ---- game-play-map-selection 5.1: the save's header picks the map ----

        private static Mogul.Presentation.Terrain.BaseMapLoader Loader => UnityEngine.Object.FindAnyObjectByType<Mogul.Presentation.Terrain.BaseMapLoader>();

        private IEnumerator NewGameOn(string mapId)
        {
            yield return MainMenuWithTheSaveFolder();
            ClickNewGame(mapId: mapId);
            yield return WaitForGameScene();
            Assert.AreEqual(mapId, Loader.MapId);
        }

        /// <summary>Rewrites the save of <paramref name="slug"/> with <paramref name="change"/> and drops its backup.</summary>
        private byte[] Rewrite(string slug, System.Action<SaveHeader, SaveSnapshot> change)
        {
            var file = SavePaths.FileFor(SavesDirectory, slug);
            var (header, snapshot) = SaveFormat.Decode(File.ReadAllBytes(file));
            change(header, snapshot);
            var bytes = SaveFormat.Encode(header, snapshot);
            File.WriteAllBytes(file, bytes);
            var backup = SavePaths.BackupFor(SavesDirectory, slug);
            if (File.Exists(backup))
            {
                File.Delete(backup);
            }

            return bytes;
        }

        [UnityTest]
        public IEnumerator ASaveOnTheLowRange_ContinuesOnTheLowRange()
        {
            yield return NewGameOn("low-range");
            Assert.AreEqual(ResortRenameResult.Renamed, Game.Rename("Kiefernhang", Array.Empty<string>()));
            yield return WaitForSaves();
            PlayOn(30.0);
            var steps = Game.Clock.Steps;
            yield return BackToMainMenu();

            using (var stream = File.OpenRead(SavePaths.FileFor(SavesDirectory, "kiefernhang")))
            {
                Assert.AreEqual("low-range", SaveFormat.ReadHeader(stream).MapId, "the header names the low range");
            }

            yield return ClickContinue();
            yield return WaitForGameScene();
            Assert.AreEqual("low-range", Loader.MapId, "Continue loads the low range");
            Assert.AreEqual(800f, Game.Profile.ValleyFloor, 1f, "on the low range's profile");
            Assert.AreEqual("Kiefernhang", Game.Resort.Name, "the resort is restored on it");
            Assert.AreEqual(steps, Game.Clock.Steps);
        }

        [UnityTest]
        public IEnumerator ASaveNamingAnUnknownMap_IsRefused_AsNotAvailable_AndTheFileIsUnchanged()
        {
            yield return NewGameWithTheSaveFolder();
            yield return SaveAndWait();
            var slug = Game.Resort.Slug;
            yield return BackToMainMenu();
            var before = Rewrite(slug, (header, snapshot) =>
            {
                header.MapId = "atlantis";
                snapshot.Map.Id = "atlantis";
            });

            yield return ClickContinue();
            yield return WaitForTheLoadErrorPanel();
            Assert.AreEqual(SavedTexts.LoadFailedTitle, Menu.Message.Title.text);
            StringAssert.Contains("This save's map is not available", Menu.Message.Text.text);
            CollectionAssert.AreEqual(before, File.ReadAllBytes(SavePaths.FileFor(SavesDirectory, slug)), "the file is unchanged");
        }

        [UnityTest]
        public IEnumerator ALowRangeSaveWithAnotherChecksum_IsRefused_AsMadeForADifferentMap()
        {
            yield return NewGameOn("low-range");
            yield return SaveAndWait();
            var slug = Game.Resort.Slug;
            yield return BackToMainMenu();
            var before = Rewrite(slug, (_, snapshot) => snapshot.Map.HeightsCrc ^= 0x5a5a5a5au);

            yield return ClickContinue();
            yield return WaitForTheLoadErrorPanel();
            StringAssert.Contains("made for a different map", Menu.Message.Text.text);
            CollectionAssert.AreEqual(before, File.ReadAllBytes(SavePaths.FileFor(SavesDirectory, slug)), "the file is unchanged");
        }

        [UnityTest]
        public IEnumerator ASaveFromBeforeTheCatalogue_NamingBaseMap_StillLoadsOnTheBaseMap()
        {
            // Saves made before game-play-map-selection named the base map by its asset name.
            yield return NewGameWithTheSaveFolder();
            yield return SaveAndWait();
            var slug = Game.Resort.Slug;
            yield return BackToMainMenu();
            Rewrite(slug, (header, snapshot) =>
            {
                header.MapId = Mogul.Presentation.Terrain.MapCatalogue.LegacyBaseId;
                snapshot.Map.Id = Mogul.Presentation.Terrain.MapCatalogue.LegacyBaseId;
            });

            yield return ClickContinue();
            yield return WaitForGameScene();
            Assert.AreEqual(Mogul.Presentation.Terrain.MapCatalogue.BaseId, Loader.MapId);
            Assert.AreEqual(slug, Game.Resort.Slug, "the old save loads on the base map");
        }

        [UnityTest]
        public IEnumerator ASaveOfAnotherMap_IsRefused()
        {
            Directory.CreateDirectory(SavesDirectory);
            File.Copy(Path.Combine(FixturesFolder, "wrong-map.mgl"), Path.Combine(SavesDirectory, "elsewhere.mgl"));
            yield return MainMenuWithTheSaveFolder();
            yield return ClickContinue();
            yield return WaitForTheLoadErrorPanel();
            StringAssert.Contains("map is not available", Menu.Message.Text.text, "its map id is not in the map catalogue (game-play-map-selection 5.1)");
            Assert.IsTrue(File.Exists(Path.Combine(SavesDirectory, "elsewhere.mgl")), "the file stays");
        }
    }
}
