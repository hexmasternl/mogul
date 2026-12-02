using Unity.VectorGraphics;
using Unity.VectorGraphics.Editor;
using UnityEditor;

namespace Mogul.Editor.Import
{
    /// <summary>
    /// Imports the main-menu background SVGs as UI Toolkit vector images on their full 2560×1280 artboard,
    /// so every layer lines up with the others and stays sharp at any resolution.
    /// </summary>
    public sealed class MainMenuBackgroundImport : AssetPostprocessor
    {
        public const string Folder = "Assets/Mogul/Content/UI/MainMenu/Background/";

        /// <summary>Tessellation in artboard units: fine enough for 4K, coarse enough for the UI budget.</summary>
        public static VectorUtils.TessellationOptions Tessellation => new()
        {
            StepDistance = StepDistance,
            MaxCordDeviation = MaxCordDeviation,
            MaxTanAngleDeviation = MaxTangentAngle * UnityEngine.Mathf.Deg2Rad,
            SamplingStepSize = 1f / SamplingStepDistance,
        };

        private const float StepDistance = 10000f; // curves are bounded by cord deviation and tangent angle; straight edges stay whole
        private const float MaxCordDeviation = 0.5f;
        private const float MaxTangentAngle = 5f;
        private const float SamplingStepDistance = 100f;
        private const ushort GradientResolution = 128;

        public static bool IsBackgroundLayer(string path) =>
            path.StartsWith(Folder) && path.EndsWith(".svg");

        private void OnPreprocessAsset()
        {
            if (IsBackgroundLayer(assetPath) && assetImporter is SVGImporter svg)
            {
                Configure(svg);
            }
        }

        /// <summary>Applies the background settings; returns true when anything changed.</summary>
        public static bool Configure(SVGImporter svg)
        {
            var changed = false;

            void Set<T>(T current, T wanted, System.Action<T> apply)
            {
                if (!Equals(current, wanted))
                {
                    apply(wanted);
                    changed = true;
                }
            }

            Set(svg.SvgType, SVGType.VectorImage, v => svg.SvgType = v);
            Set(svg.ViewportOptions, ViewportOptions.PreserveViewport, v => svg.ViewportOptions = v);
            Set(svg.GradientResolution, GradientResolution, v => svg.GradientResolution = v);
            Set(svg.AdvancedMode, true, v => svg.AdvancedMode = v);
            Set(svg.StepDistance, StepDistance, v => svg.StepDistance = v);
            Set(svg.SamplingStepDistance, SamplingStepDistance, v => svg.SamplingStepDistance = v);
            Set(svg.MaxCordDeviationEnabled, true, v => svg.MaxCordDeviationEnabled = v);
            Set(svg.MaxCordDeviation, MaxCordDeviation, v => svg.MaxCordDeviation = v);
            Set(svg.MaxTangentAngleEnabled, true, v => svg.MaxTangentAngleEnabled = v);
            Set(svg.MaxTangentAngle, MaxTangentAngle, v => svg.MaxTangentAngle = v);
            return changed;
        }

        /// <summary>Re-imports every background layer whose settings are not yet the ones above.</summary>
        [MenuItem("Mogul/Reimport main menu background")]
        public static void ReimportAll()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:VectorImage", new[] { Folder.TrimEnd('/') }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetImporter.GetAtPath(path) is SVGImporter svg && Configure(svg))
                {
                    svg.SaveAndReimport();
                }
            }
        }
    }
}
