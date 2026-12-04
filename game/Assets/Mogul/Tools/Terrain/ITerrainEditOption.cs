using Unity.Mathematics;

namespace Mogul.Tools.Terrain
{
    /// <summary>
    /// One shaping option of the terrain editor (game-play-terrain-editor design §5). The tool owns the states, the
    /// UI and the input; an option owns its mask, preview and figures. Flatten surface is the first; the next is a
    /// new class plus an options-bar entry.
    /// </summary>
    public interface ITerrainEditOption
    {
        /// <summary>Options-bar id (element names, selection).</summary>
        string Id { get; }

        string Label { get; }

        /// <summary>The square's side (m).</summary>
        float Side { get; }

        bool IsPinned { get; }

        /// <summary>True when the pinned edit has no placement issues (money aside).</summary>
        bool IsValidPlacement { get; }

        /// <summary>True when the pinned edit may be applied (Confirm enabled): valid and affordable.</summary>
        bool CanConfirm { get; }

        /// <summary>The price of the pinned edit (null while it has issues), shown in the step bar and charged on Confirm.</summary>
        Mogul.Simulation.Economy.Quote Quote { get; }

        /// <summary>Whether the balance pays for <see cref="Quote"/> now.</summary>
        Mogul.Simulation.Economy.Affordability Affordability { get; }

        /// <summary>The step bar figures for the pinned edit.</summary>
        string Figures { get; }

        /// <summary>The step bar state text: the reason when the edit is refused.</summary>
        string Reason { get; }

        void Begin();

        void End();

        /// <summary>Unpinned: the mask follows the pointer to <paramref name="map"/>.</summary>
        void Follow(float2 map);

        /// <summary>Pins the mask at <paramref name="map"/> (or moves the pinned mask there) and previews the edit.</summary>
        void Pin(float2 map);

        /// <summary>Unpins without changing anything.</summary>
        void Unpin();

        /// <summary>Changes the size by <paramref name="steps"/> entries of the size list (clamped).</summary>
        void Resize(int steps);

        /// <summary>Whether a press at <paramref name="map"/> lands on the pinned mask (a drag from there moves it).</summary>
        bool IsOnPinned(float2 map);

        /// <summary>Applies the pinned edit; true when the world changed. Unpins on success.</summary>
        bool Confirm();
    }
}
