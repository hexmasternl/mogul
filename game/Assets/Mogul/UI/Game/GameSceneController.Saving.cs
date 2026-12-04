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

        /// <summary>True while Main menu waits for its save.</summary>
        public bool IsLeaving => _leaving;

        private void SetUpSaving()
        {
            Message = new MessagePanel(_document.rootVisualElement.Q("message-panel-instance"));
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
                    SavedTexts.LeaveAnyway, Leave, SavedTexts.Stay, () => _leaving = false);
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
