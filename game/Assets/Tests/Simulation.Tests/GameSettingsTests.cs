using System;
using System.IO;
using Mogul.UI.Settings;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Mogul.Tests
{
    public sealed class GameSettingsTests
    {
        [Test]
        public void DefaultsAreDayFullscreenAndHundredPercent()
        {
            var settings = GameSettings.Default;
            Assert.AreEqual(Theme.Day, settings.Theme);
            Assert.AreEqual(DisplayMode.Fullscreen, settings.DisplayMode);
            Assert.AreEqual(100, settings.UiScale);
        }

        [Test]
        public void AllowedUiScales() =>
            CollectionAssert.AreEqual(new[] { 85, 100, 115, 130 }, GameSettings.AllowedUiScales);

        [Test]
        public void RejectsUiScaleOutsideTheList() =>
            Assert.Throws<ArgumentOutOfRangeException>(() => GameSettings.Default.WithUiScale(120));

        [Test]
        public void JsonRoundTrip()
        {
            var settings = new GameSettings(Theme.Night, DisplayMode.Windowed, 115);
            Assert.AreEqual(settings, GameSettingsJson.Parse(GameSettingsJson.Serialize(settings)));
        }

        [Test]
        public void JsonHasVersionAndLowercaseValues()
        {
            var json = JObject.Parse(GameSettingsJson.Serialize(new GameSettings(Theme.Night, DisplayMode.Windowed, 130)));
            Assert.AreEqual(1, (int)json["version"]);
            Assert.AreEqual("night", (string)json["theme"]);
            Assert.AreEqual("windowed", (string)json["displayMode"]);
            Assert.AreEqual(130, (int)json["uiScale"]);
        }

        [Test]
        public void UnknownUiScaleFallsBackAndKeepsOthers()
        {
            var settings = GameSettingsJson.Parse("{ \"version\": 1, \"theme\": \"night\", \"displayMode\": \"windowed\", \"uiScale\": 120 }");
            Assert.AreEqual(new GameSettings(Theme.Night, DisplayMode.Windowed, 100), settings);
        }

        [Test]
        public void UnknownThemeFallsBackAndKeepsOthers()
        {
            var settings = GameSettingsJson.Parse("{ \"version\": 1, \"theme\": \"sunset\", \"displayMode\": \"windowed\", \"uiScale\": 85 }");
            Assert.AreEqual(new GameSettings(Theme.Day, DisplayMode.Windowed, 85), settings);
        }

        [Test]
        public void UnknownDisplayModeFallsBackAndKeepsOthers()
        {
            var settings = GameSettingsJson.Parse("{ \"version\": 1, \"theme\": \"night\", \"displayMode\": \"borderless\", \"uiScale\": 130 }");
            Assert.AreEqual(new GameSettings(Theme.Night, DisplayMode.Fullscreen, 130), settings);
        }

        [Test]
        public void WrongTypesFallBack()
        {
            var settings = GameSettingsJson.Parse("{ \"theme\": 1, \"displayMode\": null, \"uiScale\": \"115\" }");
            Assert.AreEqual(GameSettings.Default, settings);
        }

        [Test]
        public void MissingFieldsFallBack()
        {
            var settings = GameSettingsJson.Parse("{ \"version\": 1, \"theme\": \"night\" }");
            Assert.AreEqual(new GameSettings(Theme.Night, DisplayMode.Fullscreen, 100), settings);
        }

        [TestCase("")]
        [TestCase("not json at all")]
        [TestCase("{ \"theme\": ")]
        [TestCase("[1, 2, 3]")]
        public void UnreadableJsonGivesDefaults(string text) =>
            Assert.AreEqual(GameSettings.Default, GameSettingsJson.Parse(text));
    }

    public sealed class SettingsStoreTests
    {
        private string _directory;

        [SetUp]
        public void SetUp() => _directory = Path.Combine(Path.GetTempPath(), "mogul-settings-" + Guid.NewGuid().ToString("N"));

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_directory))
            {
                Directory.Delete(_directory, true);
            }
        }

        [Test]
        public void MissingFileGivesDefaults() =>
            Assert.AreEqual(GameSettings.Default, new SettingsStore(_directory).Load());

        [Test]
        public void SaveThenLoadReturnsTheSameValues()
        {
            var settings = new GameSettings(Theme.Night, DisplayMode.Windowed, 115);
            new SettingsStore(_directory).Save(settings);
            Assert.AreEqual(settings, new SettingsStore(_directory).Load());
        }

        [Test]
        public void SavingTwiceReplacesTheFileAndLeavesNoTempFile()
        {
            var store = new SettingsStore(_directory);
            store.Save(GameSettings.Default);
            store.Save(GameSettings.Default.WithTheme(Theme.Night));

            Assert.AreEqual(Theme.Night, store.Load().Theme);
            CollectionAssert.AreEquivalent(new[] { SettingsStore.FileName },
                Array.ConvertAll(Directory.GetFiles(_directory), Path.GetFileName));
        }

        [Test]
        public void ServiceSavesEachChangeAndRaisesChanged()
        {
            var service = new SettingsService(new SettingsStore(_directory));
            GameSettings raised = null;
            service.Changed += s => raised = s;

            service.Set(service.Current.WithUiScale(130));

            Assert.AreEqual(130, raised?.UiScale);
            Assert.AreEqual(130, new SettingsStore(_directory).Load().UiScale);
        }
    }
}
