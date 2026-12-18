using System;
using System.Collections.Generic;
using Unity.Mathematics;

namespace Mogul.Tools.Terrain
{
    /// <summary>An extra step-bar button of a stepwise option (Undo, Remove point, ...).</summary>
    public sealed class StepAction
    {
        public StepAction(string id, string label, Func<bool> enabled, Action invoke, Func<bool> visible = null, Func<string> labelOf = null)
        {
            Id = id;
            Label = label;
            Enabled = enabled;
            Invoke = invoke;
            Visible = visible;
            LabelOf = labelOf;
        }

        /// <summary>Element name suffix ("slope-undo").</summary>
        public string Id { get; }

        public string Label { get; }

        /// <summary>Whether the button shows in the final step (null: always); hidden buttons take no room.</summary>
        public Func<bool> Visible { get; }

        /// <summary>The label as it stands ("Merge into Slope 3"); null: <see cref="Label"/>.</summary>
        public Func<string> LabelOf { get; }

        /// <summary>The label to show now.</summary>
        public string CurrentLabel => LabelOf?.Invoke() ?? Label;

        /// <summary>Whether the button shows now (in the final step).</summary>
        public bool IsVisible => Visible?.Invoke() ?? true;

        public Func<bool> Enabled { get; }

        public Action Invoke { get; }
    }

    /// <summary>
    /// A terrain editor option that runs in several steps with its own pointer handling (game-play-slope-creator
    /// design §1): the tool forwards taps, drags, Back and the step bar to it. Flatten surface does not implement
    /// it and keeps working unchanged.
    /// </summary>
    public interface IStepwiseTerrainOption : ITerrainEditOption
    {
        /// <summary>The current step, from 1.</summary>
        int Step { get; }

        string StepTitle { get; }

        /// <summary>Whether the step bar shows Back (from step 2 on).</summary>
        bool ShowBack { get; }

        /// <summary>The size control's text ("Zone 60 m", "Width 30 m").</summary>
        string SizeText { get; }

        string SmallerLabel { get; }

        string LargerLabel { get; }

        /// <summary>Whether the mouse wheel over the terrain resizes (true) or zooms the camera (false) in this step.</summary>
        bool CapturesWheel { get; }

        /// <summary>The extra step-bar buttons.</summary>
        IReadOnlyList<StepAction> Actions { get; }

        /// <summary>Goes back one step, keeping what was placed before it.</summary>
        void Back();

        /// <summary>A tap or click on the ground at <paramref name="map"/>; <paramref name="radius"/> is the grab distance in metres.</summary>
        void Tap(float2 map, float radius);

        /// <summary>A press at <paramref name="map"/>: true when it lands on something the option drags (the camera then stays still).</summary>
        bool TryGrab(float2 map, float radius);

        void Drag(float2 map);

        void Release(float2 map);

        /// <summary>Per frame: <paramref name="handleRadius"/> is the drawn handle size in metres (44 px at mobile scale).</summary>
        void Tick(float deltaSeconds, float handleRadius);
    }
}
