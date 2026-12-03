using UnityEngine.UIElements;

namespace Mogul.UI.Hud
{
    /// <summary>
    /// The in-game HUD (game-player-hud design §1): finds the top bar, drawer overlay and bottom bar in the Game
    /// scene's HUD document and owns one plain-C# controller per element. The Game scene's
    /// <c>GameSceneController</c> hosts it, registers the document with the theme and drives <see cref="Tick"/>.
    /// </summary>
    public sealed class HudController
    {
        /// <summary>Elements with this class take pointer input, so the camera ignores presses on them.</summary>
        public const string PickableClass = "hud-pill";

        public HudController(VisualElement root)
        {
            Root = root;
            TopBar = root.Q("hud-top");
            TopLeft = root.Q("hud-top-left");
            TopCentre = root.Q("hud-top-centre");
            TopRight = root.Q("hud-top-right");
            TopSecondRow = root.Q("hud-top-second-row");
            DrawerOverlay = root.Q("hud-drawer-overlay");
            BottomBar = root.Q("hud-bottom");
            BottomLeft = root.Q("hud-bottom-left");
            BottomCentre = root.Q("hud-bottom-centre");
            BottomRight = root.Q("hud-bottom-right");
            MoneyPill = root.Q("money-pill");
            WeatherPill = root.Q("weather-pill");
            VisitorsPill = root.Q("visitors-pill");
            MainMenuButton = root.Q<Button>("main-menu");
        }

        public VisualElement Root { get; }

        public VisualElement TopBar { get; }

        public VisualElement TopLeft { get; }

        public VisualElement TopCentre { get; }

        public VisualElement TopRight { get; }

        public VisualElement TopSecondRow { get; }

        public VisualElement DrawerOverlay { get; }

        public VisualElement BottomBar { get; }

        public VisualElement BottomLeft { get; }

        public VisualElement BottomCentre { get; }

        public VisualElement BottomRight { get; }

        public VisualElement MoneyPill { get; }

        public VisualElement WeatherPill { get; }

        public VisualElement VisitorsPill { get; }

        public Button MainMenuButton { get; }

        /// <summary>Advances the HUD by real (unscaled) time; called once per frame.</summary>
        public void Tick(double realSeconds)
        {
        }
    }
}
