using Mogul.Simulation.Terrain;
using Mogul.Simulation.Viewing;
using UnityEngine;

namespace Mogul.Presentation.Selection
{
    /// <summary>
    /// Marks a group of pick colliders on the <see cref="SelectionColliders.LayerName"/> layer as one selectable object
    /// (game-play-lift-maintenance design §6). The colliders are children of this object; a hit on any of them selects
    /// <see cref="Target"/>.
    /// </summary>
    public sealed class WorldSelectable : MonoBehaviour
    {
        [SerializeField] private SelectionKind _kind;
        [SerializeField] private int _id;

        public SelectionKind Kind => _kind;

        public int Id => _id;

        public SelectionTarget Target => new SelectionTarget(_kind, _id);

        public void Assign(SelectionKind kind, int id)
        {
            _kind = kind;
            _id = id;
        }
    }

    /// <summary>
    /// Builds pick colliders for selection: trigger-free colliders without rigidbodies on a dedicated layer, so only
    /// the tap raycast sees them (design §6, "Colliders on poles and cables").
    /// </summary>
    public static class SelectionColliders
    {
        public const string LayerName = "Selectable";

        /// <summary>The Selectable layer, or Ignore Raycast's neighbour Default when the project lacks it.</summary>
        public static int Layer
        {
            get
            {
                var layer = LayerMask.NameToLayer(LayerName);
                return layer >= 0 ? layer : 0;
            }
        }

        public static int Mask => 1 << Layer;

        /// <summary>A new selectable group under <paramref name="parent"/> (world positions in the children).</summary>
        public static WorldSelectable Group(Transform parent, string name, SelectionKind kind, int id)
        {
            var go = new GameObject(name) { layer = Layer };
            go.transform.SetParent(parent, false);
            var selectable = go.AddComponent<WorldSelectable>();
            selectable.Assign(kind, id);
            return selectable;
        }

        /// <summary>A box centred at <paramref name="centre"/> (world), turned by <paramref name="yawDegrees"/>.</summary>
        public static BoxCollider Box(WorldSelectable group, string name, Vector3 centre, float yawDegrees, Vector3 size)
        {
            var go = Child(group, name);
            go.transform.SetPositionAndRotation(centre, Quaternion.Euler(0f, yawDegrees, 0f));
            var box = go.AddComponent<BoxCollider>();
            box.size = size;
            return box;
        }

        /// <summary>A capsule from <paramref name="a"/> to <paramref name="b"/> (world) of <paramref name="radius"/>.</summary>
        public static CapsuleCollider Capsule(WorldSelectable group, string name, Vector3 a, Vector3 b, float radius)
        {
            var go = Child(group, name);
            var axis = b - a;
            var length = axis.magnitude;
            go.transform.SetPositionAndRotation((a + b) * 0.5f,
                length > 1e-4f ? Quaternion.FromToRotation(Vector3.up, axis / length) : Quaternion.identity);
            var capsule = go.AddComponent<CapsuleCollider>();
            capsule.direction = 1;
            capsule.radius = radius;
            capsule.height = length + 2f * radius;
            return capsule;
        }

        /// <summary>World position of a map point at an altitude on a map with <paramref name="profile"/>.</summary>
        public static Vector3 World(MapProfile profile, Unity.Mathematics.float2 map, float altitude) => new Vector3(map.x, profile.ToWorldY(altitude), map.y);

        private static GameObject Child(WorldSelectable group, string name)
        {
            var go = new GameObject(name) { layer = Layer };
            go.transform.SetParent(group.transform, false);
            return go;
        }
    }
}
