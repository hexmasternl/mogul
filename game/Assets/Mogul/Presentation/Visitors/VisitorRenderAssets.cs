using UnityEngine;

namespace Mogul.Presentation.Visitors
{
    /// <summary>
    /// The three assets a <see cref="VisitorRenderer"/> needs, loadable at run time from Resources
    /// (<see cref="ResourcePath"/>): the profiling scene uses it now, the visitor simulation presenter later.
    /// </summary>
    [CreateAssetMenu(menuName = "Mogul/Visitors/Render assets")]
    public sealed class VisitorRenderAssets : ScriptableObject
    {
        public const string ResourcePath = "VisitorRenderAssets";

        [SerializeField] private VisitorCharacterSet characterSet;
        [SerializeField] private Material material;
        [SerializeField] private ComputeShader cull;

        public VisitorCharacterSet CharacterSet => characterSet;

        public Material Material => material;

        public ComputeShader Cull => cull;

        public static VisitorRenderAssets Load() => Resources.Load<VisitorRenderAssets>(ResourcePath);

        /// <summary>A renderer on these assets, or null when any is missing.</summary>
        public VisitorRenderer CreateRenderer()
            => characterSet != null && material != null && cull != null ? new VisitorRenderer(characterSet, material, cull) : null;
    }
}
