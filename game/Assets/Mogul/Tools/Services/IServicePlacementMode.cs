using System.Collections.Generic;
using Mogul.UI.Build.Services;
using UnityEngine.UIElements;

namespace Mogul.Tools.Services
{
    /// <summary>
    /// A placement mode added to the one <see cref="ServiceBuildTool"/> by another change (game-play-build-service-buildings
    /// design §7): the ski garden and ski school of assets-ski-school. The mode offers its cards for the
    /// <see cref="ServicePicker"/> (shown after the three service buildings, modes in the order they were added); when
    /// the player chooses one of them the tool hides the picker and calls <see cref="BeginPlacement"/>. While the mode
    /// places it owns its UI in the layer and all pointer and keyboard input (the tool reads none). It hands control
    /// back with <see cref="ServiceBuildTool.ReturnToPicker"/> (Back, Escape) or <see cref="ServiceBuildTool.End"/>
    /// (Cancel, or after building); the tool then calls <see cref="EndPlacement"/>, which must remove every trace of
    /// the placement (UI, preview, tree marks, pointer claims).
    /// </summary>
    public interface IServicePlacementMode
    {
        /// <summary>The cards this mode places, in the order the picker shows them; keys must be unique in the picker.</summary>
        IEnumerable<ServiceCard> Cards { get; }

        /// <summary>Starts placing the item of <paramref name="cardKey"/>; UI goes into <paramref name="layer"/> (may be null in tests).</summary>
        void BeginPlacement(ServiceBuildTool tool, string cardKey, VisualElement layer);

        /// <summary>Stops placing and removes everything the placement showed; called once per <see cref="BeginPlacement"/>.</summary>
        void EndPlacement();
    }
}
