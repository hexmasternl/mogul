using UnityEngine;

namespace Mogul.Presentation.Maintenance
{
    /// <summary>
    /// The mechanic placeholder (game-play-lift-maintenance design §7): built in code from primitives until the
    /// visitor rig with the work palette exists. An orange work suit and helmet with dark trousers, so it reads as
    /// staff at the default camera distance and never as a visitor (visitors wear no orange suits). No colliders:
    /// it never blocks a world pick.
    /// </summary>
    public static class MechanicFigure
    {
        /// <summary>The work-suit orange (the snowmobile's safety colour family).</summary>
        public static readonly Color SuitOrange = new Color(0.93f, 0.45f, 0.10f);

        /// <summary>The dark work trousers.</summary>
        public static readonly Color TrouserGrey = new Color(0.20f, 0.21f, 0.24f);

        public static readonly Color Skin = new Color(0.87f, 0.69f, 0.56f);

        /// <summary>Height of the standing figure, metres.</summary>
        public const float Height = 1.8f;

        private static Material _suit;
        private static Material _trousers;
        private static Material _skin;

        public static Material SuitMaterial => _suit != null ? _suit : _suit = Make("Mechanic suit", SuitOrange);

        /// <summary>Builds the figure under <paramref name="parent"/>, feet at its origin, facing +Z.</summary>
        public static Transform Create(Transform parent)
        {
            var root = new GameObject("Mechanic figure").transform;
            root.SetParent(parent, false);
            Part(root, PrimitiveType.Capsule, "Legs", new Vector3(0f, 0.45f, 0f), new Vector3(0.34f, 0.45f, 0.26f),
                _trousers != null ? _trousers : _trousers = Make("Mechanic trousers", TrouserGrey));
            Part(root, PrimitiveType.Capsule, "Suit", new Vector3(0f, 1.15f, 0f), new Vector3(0.44f, 0.38f, 0.30f), SuitMaterial);
            Part(root, PrimitiveType.Sphere, "Head", new Vector3(0f, 1.62f, 0f), new Vector3(0.24f, 0.26f, 0.24f),
                _skin != null ? _skin : _skin = Make("Mechanic skin", Skin));
            Part(root, PrimitiveType.Sphere, "Helmet", new Vector3(0f, 1.70f, 0f), new Vector3(0.27f, 0.17f, 0.27f), SuitMaterial);
            return root;
        }

        private static void Part(Transform root, PrimitiveType type, string name, Vector3 position, Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            var collider = go.GetComponent<Collider>();
            if (Application.isPlaying)
            {
                Object.Destroy(collider);
            }
            else
            {
                Object.DestroyImmediate(collider);
            }

            go.transform.SetParent(root, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private static Material Make(string name, Color color)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var material = new Material(shader) { name = name, color = color };
            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }

            return material;
        }
    }
}
