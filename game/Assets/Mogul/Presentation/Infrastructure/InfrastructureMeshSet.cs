using System;
using UnityEngine;

namespace Mogul.Presentation.Infrastructure
{
    /// <summary>
    /// The fixed-shape infrastructure props (game-art-detail-infrastructure design D1, task 4.1): the meshes of the
    /// Blender models in Content/Models/Infrastructure (art/blender/infrastructure/build_infrastructure.py) with their
    /// LOD1 and Heavy snow caps, and the shared palette detail material they are drawn with. Filled by
    /// InfrastructureMeshSetBuilder; loaded from Resources, so the presenters need no scene wiring.
    /// </summary>
    [CreateAssetMenu(menuName = "Mogul/Infrastructure mesh set", fileName = "InfrastructureMeshSet")]
    public sealed class InfrastructureMeshSet : ScriptableObject
    {
        public const string ResourcePath = "InfrastructureMeshSet";

        /// <summary>Edge posts and markers keep LOD1 to here (m; design D7), props LOD1 to 600 m.</summary>
        public const float Lod1From = 120f;

        [Serializable]
        public struct Model
        {
            public Mesh Lod0;
            public Mesh Lod1;
            public Mesh SnowLod0;
            public Mesh SnowLod1;

            public Mesh Of(int lod) => lod == 0 ? Lod0 : Lod1;

            public Mesh SnowOf(int lod) => lod == 0 ? SnowLod0 : SnowLod1;

            public bool IsComplete => Lod0 != null && Lod1 != null;
        }

        public Model EdgePost;
        public Model LampPost;
        public Model PayMachine;
        public Model EntranceSign;
        public Model StopTimber;
        public Model StopGlass;

        /// <summary>The shared palette detail material (MogulPaletteDetail, instancing on).</summary>
        public Material Detail;

        /// <summary>The top of the line-sign post on both stop models, in model space (the plate's centre sits here).</summary>
        public Vector3 LineSignTop = new Vector3(5.4f, 3f, -1.55f);

        /// <summary>The lamp head's lens centre on the lamp-post model, in model space.</summary>
        public Vector3 LampHead = new Vector3(0.84f, 5.97f, 0f);

        private static InfrastructureMeshSet _loaded;

        /// <summary>The set under Resources, or null when it has not been built.</summary>
        public static InfrastructureMeshSet Load() => _loaded != null ? _loaded : _loaded = Resources.Load<InfrastructureMeshSet>(ResourcePath);

        /// <summary>The model of a bus stop design (design D6: <c>hash(stop.Id) &amp; 1</c>, 0 timber, 1 glass).</summary>
        public Model Stop(int design) => design == 0 ? StopTimber : StopGlass;
    }
}
