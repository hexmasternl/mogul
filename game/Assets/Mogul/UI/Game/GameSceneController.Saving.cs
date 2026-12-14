using Mogul.Simulation.Saving;
using Mogul.Simulation.Views;
using Mogul.UI.Hud;
using Mogul.UI.Saving;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.UI.Game
{
    /// <summary>
    /// Saving from the HUD (game-save-game design §6–7): the result notifications, Main menu (save, then leave), quitting
    /// (save first; "Quit without saving?" when that fails) and telling the autosave when a build tool is open.
    /// </summary>
    public sealed partial class GameSceneController
    {
        /// <summary>The Resort menu entry that saves straight away (after Settings).</summary>
        public const string SaveEntryId = "save";

        private bool _leaving;
        private bool _quitConfirmed;
        private string _mainMenuText;

        /// <summary>The modal for "Quit without saving?" and "Leave without saving?".</summary>
        public MessagePanel Message { get; private set; }

        public Button MainMenuButton => _document != null ? _document.rootVisualElement.Q<Button>("main-menu") : null;

        /// <summary>The round Home button top left (game-ui-hud-updates design §3): asks before leaving for the main menu.</summary>
        public Button HomeButton => _document != null ? _document.rootVisualElement.Q<Button>("home") : null;

        /// <summary>True while Main menu waits for its save.</summary>
        public bool IsLeaving => _leaving;

        /// <summary>True while the Home button's "Return to the main menu?" dialog (or its save) is open.</summary>
        public bool IsAskingToLeave => _speedBeforeHome.HasValue;

        /// <summary>The speed the game ran at when the Home button was tapped; restored on Cancel or Stay.</summary>
        private Mogul.Simulation.Session.GameSpeed? _speedBeforeHome;

        private void SetUpSaving()
        {
            Message = new MessagePanel(_document.rootVisualElement.Q("message-panel-instance"));
            HomeButton.clicked += AskToLeave;
            _mainMenuText = MainMenuButton.text;
            ResortMenu.AddEntry(new ResortMenuEntry(SaveEntryId, SavedTexts.SaveEntry, "hud-icon--save", SaveNow));
            SaveHub.Completed += OnSaved;
            SaveHub.LoadFailed += OnLoadFailed;
            Session.Tools.ActiveToolChanged += OnActiveToolChanged;
            Application.wantsToQuit += WantsToQuit;
            OnActiveToolChanged();
        }

        private void TearDownSaving()
        {
            SaveHub.Completed -= OnSaved;
            SaveHub.LoadFailed -= OnLoadFailed;
            Application.wantsToQuit -= WantsToQuit;
            if (Session != null)
            {
                Session.Tools.ActiveToolChanged -= OnActiveToolChanged;
            }

            SaveHub.PreviewActive = false;
        }

        /// <summary>
        /// Any open build tool counts as a preview: tools show their unconfirmed placement from the moment they start,
        /// so the autosave waits until the tool ends (confirmed or cancelled; design §7).
        /// </summary>
        private void OnActiveToolChanged() => SaveHub.PreviewActive = Session != null && Session.Tools.Active != null;

        /// <summary>Save results as notifications (design §6): "Game saved" for a manual save, a Warning for any failure; other saves are silent.</summary>
        private void OnSaved(SaveResult result)
        {
            if (Session == null)
            {
                return;
            }

            var gameTime = _game != null ? _game.Clock.SimulatedSeconds : 0d;
            if (!result.Succeeded)
            {
                Session.PlaceholderNotifications.Raise(NotificationSeverity.Warning, SavedTexts.FailedTitle, SavedTexts.Failed(result.Error), gameTime);
            }
            else if (result.Reason == SaveReason.Manual)
            {
                Session.PlaceholderNotifications.Raise(NotificationSeverity.Info, SavedTexts.SavedTitle, SavedTexts.Saved(result.Path), gameTime);
            }
        }

        /// <summary>Resort ▸ Save: a manual save; its result shows "Game saved" or a Warning.</summary>
        private void SaveNow() => SaveHub.Handler?.Save(SaveReason.Manual);

        /// <summary>
        /// Home (game-ui-hud-updates design §4): pause, remembering the speed, and ask "Return to the main menu?".
        /// Main menu saves and leaves; Cancel, Escape or a tap outside restore the speed. Ignored while the dialog,
        /// another message or the leave is under way.
        /// </summary>
        private void AskToLeave()
        {
            if (_leaving || Message.IsOpen || _speedBeforeHome.HasValue)
            {
                return;
            }

            var speed = _game?.Speed;
            _speedBeforeHome = speed?.Current ?? Mogul.Simulation.Session.GameSpeed.Paused;
            speed?.Select(Mogul.Simulation.Session.GameSpeed.Paused);
            Message.Show(SavedTexts.HomeTitle, SavedTexts.HomeText, SavedTexts.MainMenu, ConfirmLeave, SavedTexts.Cancel, RestoreSpeedBeforeHome);
        }

        /// <summary>Main menu in the Home dialog: the dialog stays with "Saving…" and both answers disabled while the save runs.</summary>
        private void ConfirmLeave()
        {
            Message.ShowBusy(SavedTexts.Saving);
            ReturnToMainMenu();
        }

        /// <summary>Back to the speed the game had before Home was tapped (Cancel, Escape, a tap outside, or Stay after a failed save).</summary>
        private void RestoreSpeedBeforeHome()
        {
            if (!_speedBeforeHome.HasValue)
            {
                return;
            }

            var speed = _speedBeforeHome.Value;
            _speedBeforeHome = null;
            _game?.Speed.Select(speed);
        }

        /// <summary>Main menu: save, showing "Saving…" with the buttons disabled, then leave (design §7).</summary>
        private void ReturnToMainMenu()
        {
            if (_leaving)
            {
                return;
            }

            _leaving = true;
            var handler = SaveHub.Handler;
            if (handler == null || _game == null)
            {
                Leave();
                return;
            }

            SetSavingState(true);
            handler.Save(SaveReason.LeaveToMenu, result =>
            {
                if (this == null)
                {
                    return;
                }

                if (result.Succeeded)
                {
                    Leave();
                    return;
                }

                SetSavingState(false);
                Message.Show(SavedTexts.LeaveWithoutSavingTitle, SavedTexts.LeaveWithoutSaving(result.Error),
                    SavedTexts.LeaveAnyway, Leave, SavedTexts.Stay, () =>
                    {
                        _leaving = false;
                        RestoreSpeedBeforeHome();
                    });
            });
        }

        /// <summary>Continue could not load the save: back to the main menu, which says why (design §9). Nothing is saved.</summary>
        private void OnLoadFailed(string reason) => Leave();

        private void Leave()
        {
            _leaving = true;
            _app.Navigator.LoadMainMenu();
        }

        private void SetSavingState(bool saving)
        {
            var button = MainMenuButton;
            button.text = saving ? SavedTexts.Saving : _mainMenuText;
            button.SetEnabled(!saving);
            _document.rootVisualElement.Q("hud-bottom")?.SetEnabled(!saving);
        }

        /// <summary>
        /// <see cref="Application.wantsToQuit"/>: the first request starts a save and says no; the save's end quits, or
        /// asks "Quit without saving?" when it failed. Public so tests can stand in for the platform's quit request.
        /// </summary>
        public bool WantsToQuit()
        {
            if (_quitConfirmed)
            {
                return true;
            }

            var handler = SaveHub.Handler;
            if (handler == null || _game == null)
            {
                return true;
            }

            if (Message.IsOpen)
            {
                return false; // the player is answering "Quit without saving?"
            }

            handler.Save(SaveReason.Quit, result =>
            {
                if (this == null)
                {
                    return;
                }

                if (result.Succeeded)
                {
                    QuitNow();
                    return;
                }

                Message.Show(SavedTexts.QuitWithoutSavingTitle, SavedTexts.QuitWithoutSaving(result.Error),
                    SavedTexts.Quit, QuitNow, SavedTexts.Cancel, null);
            });
            return false;
        }

        private void QuitNow()
        {
            _quitConfirmed = true;
            _app.Platform.Quit();
        }
    }
}
