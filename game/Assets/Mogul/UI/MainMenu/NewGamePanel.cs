using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.UI.MainMenu
{
    /// <summary>
    /// The New game screen of the main menu (game-play-map-selection design §8; spec map-selection): a panel over the
    /// menu with the dusk title bar "New game", a body of sections (today the map section, a <see cref="MapCardList"/>)
    /// and a bottom bar with Back and Start. The base map is selected on open. Back (or Escape) closes the screen;
    /// Start (or Enter) raises <see cref="StartRequested"/> with the <see cref="NewGameSetup"/>; the main menu then
    /// starts the game. Arrow keys move the map selection. game-play-new-game-setup (#81) adds its options as further
    /// sections in <see cref="Sections"/> and fields on <see cref="NewGameSetup"/>.
    /// </summary>
    public sealed class NewGamePanel
    {
        public const string InstanceName = "new-game-instance";
        public const string Title = "New game";

        /// <param name="root">The main menu document root (holds the panel instance).</param>
        /// <param name="maps">The map cards and the default map.</param>
        public NewGamePanel(VisualElement root, IMapCardSource maps)
        {
            Container = root.Q(InstanceName) ?? throw new ArgumentException("The root has no " + InstanceName + ".", nameof(root));
            Frame = Container.Q("new-game-frame");
            Panel = Container.Q("new-game-panel");
            Sections = Container.Q("new-game-sections");
            BackButton = Container.Q<Button>("new-game-back");
            StartButton = Container.Q<Button>("new-game-start");
            maps ??= new FixedMapCardSource(null, null);
            Maps = new MapCardList(Container.Q<ScrollView>("new-game-maps"), maps.Cards, maps.DefaultId);

            BackButton.clicked += Close;
            StartButton.clicked += Confirm;
            Panel.RegisterCallback<NavigationCancelEvent>(OnCancel);
            Panel.RegisterCallback<NavigationMoveEvent>(OnMove, TrickleDown.TrickleDown);
            Panel.RegisterCallback<NavigationSubmitEvent>(OnSubmit, TrickleDown.TrickleDown);
            Panel.RegisterCallback<KeyDownEvent>(OnKey, TrickleDown.TrickleDown);
            Container.style.display = DisplayStyle.None;
        }

        public VisualElement Container { get; }

        public VisualElement Frame { get; }

        public VisualElement Panel { get; }

        /// <summary>The body's sections, top to bottom: the map section first.</summary>
        public VisualElement Sections { get; }

        /// <summary>The map cards and the selection.</summary>
        public MapCardList Maps { get; }

        public Button BackButton { get; }

        public Button StartButton { get; }

        public bool IsOpen { get; private set; }

        public event Action Opened;

        /// <summary>Raised by Back or Escape: the main menu shows itself again.</summary>
        public event Action Closed;

        /// <summary>Raised by Start or Enter with what the new game starts with.</summary>
        public event Action<NewGameSetup> StartRequested;

        /// <summary>What Start would begin now.</summary>
        public NewGameSetup Setup => new NewGameSetup(Maps.SelectedId, Game);

        /// <summary>
        /// The mode and difficulty Start begins the game with (game-play-new-game-setup design §1); null for Career,
        /// Normal. The mode and difficulty steps of the screen set it.
        /// </summary>
        public Mogul.Simulation.Setup.GameSetup Game { get; set; }

        /// <summary>Opens the screen with the default map selected and focused.</summary>
        public void Open()
        {
            if (IsOpen)
            {
                return;
            }

            IsOpen = true;
            Maps.SelectDefault();
            Container.style.display = DisplayStyle.Flex;
            Maps.List.scrollOffset = Vector2.zero;
            FocusSelected();
            Panel.schedule.Execute(() =>
            {
                // Once laid out (a just-shown element may not take focus yet): focus and show the selected card.
                if (IsOpen)
                {
                    FocusSelected();
                    Maps.ScrollToSelected();
                }
            });
            Opened?.Invoke();
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            IsOpen = false;
            Container.style.display = DisplayStyle.None;
            Closed?.Invoke();
        }

        /// <summary>Start: asks the main menu to begin a game with <see cref="Setup"/>.</summary>
        public void Confirm()
        {
            if (IsOpen)
            {
                StartRequested?.Invoke(Setup);
            }
        }

        private void FocusSelected()
        {
            if (Maps.Selected != null)
            {
                Maps.Selected.Root.Focus();
            }
            else
            {
                StartButton.Focus();
            }
        }

        private void OnCancel(NavigationCancelEvent evt)
        {
            evt.StopPropagation();
            Close();
        }

        /// <summary>Arrow keys step the map selection (and focus follows it), whatever has focus.</summary>
        private void OnMove(NavigationMoveEvent evt)
        {
            var step = evt.direction switch
            {
                NavigationMoveEvent.Direction.Right => 1,
                NavigationMoveEvent.Direction.Down => 1,
                NavigationMoveEvent.Direction.Left => -1,
                NavigationMoveEvent.Direction.Up => -1,
                _ => 0,
            };
            if (step == 0)
            {
                return;
            }

            evt.StopPropagation();
            Panel.focusController?.IgnoreEvent(evt);
            Maps.Move(step);
            FocusSelected();
        }

        /// <summary>Enter starts the game, unless Back has focus (then it goes back).</summary>
        private void OnSubmit(NavigationSubmitEvent evt)
        {
            if (evt.target == BackButton || evt.target == StartButton)
            {
                return; // the button's own click
            }

            evt.StopPropagation();
            Panel.focusController?.IgnoreEvent(evt);
            Confirm();
        }

        private void OnKey(KeyDownEvent evt)
        {
            switch (evt.keyCode)
            {
                case KeyCode.Escape:
                    evt.StopPropagation();
                    Close();
                    break;
                case KeyCode.Return:
                case KeyCode.KeypadEnter:
                    if (evt.target != BackButton && evt.target != StartButton)
                    {
                        evt.StopPropagation();
                        Confirm();
                    }

                    break;
            }
        }
    }
}
