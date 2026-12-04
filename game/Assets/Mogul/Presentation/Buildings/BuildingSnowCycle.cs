using Mogul.Simulation.Snow;
using UnityEngine;

namespace Mogul.Presentation.Buildings
{
    /// <summary>
    /// A dev-scene control (galleries): one on-screen button, sized for touch, that steps every building snow
    /// view through None → Light → Moderate → Heavy by setting the override. The N key does the same.
    /// </summary>
    public sealed class BuildingSnowCycle : MonoBehaviour
    {
        [SerializeField] private BuildingSnowLevel _level = BuildingSnowLevel.Moderate;

        public BuildingSnowLevel Level => _level;

        /// <summary>Shows <paramref name="level"/> on every registered building.</summary>
        public void Show(BuildingSnowLevel level)
        {
            _level = level;
            foreach (var view in BuildingSnowViews.All)
            {
                view.SetSnowLevelOverride(level);
            }
        }

        /// <summary>The next level, wrapping from Heavy back to None.</summary>
        public BuildingSnowLevel Next()
        {
            Show((BuildingSnowLevel)(((int)_level + 1) % 4));
            return _level;
        }

        private void Update()
        {
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard != null && !Mogul.Simulation.Viewing.TextInputFocus.Active && keyboard.nKey.wasPressedThisFrame)
            {
                Next();
            }
        }

        private void OnGUI()
        {
            var scale = Mathf.Max(1f, Screen.height / 720f);
            var style = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(18 * scale) };
            if (GUI.Button(new Rect(16f * scale, 16f * scale, 220f * scale, 48f * scale), $"Snow: {_level} ▸", style))
            {
                Next();
            }
        }
    }
}
