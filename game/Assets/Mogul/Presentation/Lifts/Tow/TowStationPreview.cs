using Mogul.Simulation.Terrain;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mogul.Presentation.Lifts.Tow
{
    /// <summary>
    /// One ghost station on its own (build step 1, and the top station while it is placed): the station prefab
    /// and its wheel in the ghost material, tinted invalid with a warning sign over it when its spot fails.
    /// Never part of the world; <see cref="Dispose"/> removes it.
    /// </summary>
    public sealed class TowStationPreview : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private TowLiftPrefabSet _set;
        private Renderer[] _renderers;
        private GameObject _warning;
        private Mesh _warningMesh;

        public bool IsValid { get; private set; } = true;

        /// <summary>Map position (x, z) of the station's pivot.</summary>
        public float2 Position { get; private set; }

        public float YawDegrees { get; private set; }

        public GameObject Warning => _warning;

        public static TowStationPreview Create(MapProfile profile, Transform parent, TowLiftPrefabSet set, string typeId, bool top)
        {
            var kit = set.Get(typeId);
            var go = new GameObject(top ? "Top station preview" : "Base station preview");
            go.transform.SetParent(parent, false);
            var preview = go.AddComponent<TowStationPreview>();
            preview._set = set;
            var station = Instantiate(top ? kit.TopStation : kit.BaseStation, go.transform);
            station.name = "Station";
            var wheel = Instantiate(kit.Bullwheel, station.transform);
            wheel.name = "Bullwheel";
            preview._renderers = go.GetComponentsInChildren<Renderer>(true);
            preview._warningMesh = TowLiftView.CreateWarningMesh();
            preview._warning = new GameObject("Warning");
            preview._warning.transform.SetParent(go.transform, false);
            preview._warning.transform.localPosition = new Vector3(0f, TowLiftView.WarningHeight, 0f);
            preview._warning.AddComponent<MeshFilter>().sharedMesh = preview._warningMesh;
            var sign = preview._warning.AddComponent<MeshRenderer>();
            sign.sharedMaterial = set.Marker;
            sign.shadowCastingMode = ShadowCastingMode.Off;
            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColorId, TowLiftView.WarningColour);
            sign.SetPropertyBlock(block);
            preview.Place(profile, float2.zero, 0f, 0f, true);
            return preview;
        }

        /// <summary>Moves the preview to a map position and ground altitude, facing <paramref name="yawDegrees"/>.</summary>
        public void Place(MapProfile profile, float2 position, float altitude, float yawDegrees, bool valid)
        {
            Position = position;
            YawDegrees = yawDegrees;
            transform.SetPositionAndRotation(new Vector3(position.x, profile.ToWorldY(altitude), position.y), Quaternion.Euler(0f, yawDegrees, 0f));
            IsValid = valid;
            var material = valid ? _set.Ghost : _set.GhostInvalid;
            foreach (var renderer in _renderers)
            {
                var materials = renderer.sharedMaterials;
                for (var i = 0; i < materials.Length; i++)
                {
                    materials[i] = material;
                }

                renderer.sharedMaterials = materials;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }

            _warning.SetActive(!valid);
        }

        public void SetVisible(bool visible) => gameObject.SetActive(visible);

        private void LateUpdate()
        {
            var camera = Camera.main;
            if (camera != null && _warning.activeSelf)
            {
                var to = camera.transform.position - _warning.transform.position;
                to.y = 0f;
                if (to.sqrMagnitude > 1e-4f)
                {
                    _warning.transform.rotation = Quaternion.LookRotation(-to);
                }
            }
        }

        public void Dispose()
        {
            if (this != null)
            {
                Destroy(gameObject);
            }
        }

        private void OnDestroy()
        {
            if (_warningMesh != null)
            {
                Destroy(_warningMesh);
            }
        }
    }
}
