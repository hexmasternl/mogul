using System;
using System.Collections.Generic;
using Mogul.Presentation.Lifts.CableCar;
using Mogul.Presentation.Lifts.Tow;
using Mogul.Simulation.Lifts;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Lifts.Tow;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Mogul.Tools.Lifts
{
    /// <summary>
    /// The in-world preview of a lift replacement (lift-replacement "Preview on the existing line"), drawn with the
    /// build tools' line previews: a tow target as the tow tool's <see cref="TowLiftView"/> preview (ghost stations and
    /// poles, red where invalid, warning signs), a cable car as the cable car tool's ghost <see cref="CableCarView"/>
    /// line, and a warning sign at every problem of any target. It never touches the session; showing null clears it.
    /// </summary>
    public sealed class LiftReplaceWorldPreview : IDisposable
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private readonly Transform _parent;
        private readonly TowLiftPrefabSet _ghosts;
        private readonly Func<ITowTerrain> _terrain;
        private readonly Func<MapProfile> _profile;
        private readonly Func<CableCarModelInfo> _cableCarInfo;
        private readonly List<GameObject> _markers = new List<GameObject>();
        private GameObject _root;
        private Mesh _warningMesh;

        public LiftReplaceWorldPreview(Transform parent, TowLiftPrefabSet ghosts, Func<ITowTerrain> terrain, Func<MapProfile> profile,
            Func<CableCarModelInfo> cableCarInfo)
        {
            _parent = parent;
            _ghosts = ghosts;
            _terrain = terrain;
            _profile = profile;
            _cableCarInfo = cableCarInfo;
        }

        /// <summary>The tow line preview while a tow target is shown.</summary>
        public TowLiftView TowLine { get; private set; }

        /// <summary>The cable car line preview while a cable car target is shown.</summary>
        public CableCarView CableCarLine { get; private set; }

        /// <summary>Warning signs shown now (gondola and cable car targets; a tow preview draws its own).</summary>
        public int Markers => _markers.Count;

        public void Show(LiftReplacePreview preview)
        {
            Clear();
            var terrain = _terrain();
            if (preview == null || terrain == null)
            {
                return;
            }

            if (preview.TowPlan != null)
            {
                if (_ghosts != null)
                {
                    TowLine = TowLiftView.CreatePreview(_profile(), _parent, _ghosts, preview.TowPlan, terrain);
                }

                return;
            }

            _root = new GameObject("Lift replacement preview");
            _root.transform.SetParent(_parent, false);
            var car = preview.CableCarPlan;
            var info = _cableCarInfo();
            if (car?.Path != null && info != null)
            {
                CableCarLine = CableCarView.CreatePreview(_profile(), _root.transform, info, car.Path, terrain.AltitudeAt);
                foreach (var renderer in CableCarLine.GetComponentsInChildren<Renderer>(true))
                {
                    if (renderer != CableCarLine.Ropes)
                    {
                        Ghost(renderer, !car.IsValid);
                    }
                }
            }

            if (car != null)
            {
                foreach (var issue in car.Issues)
                {
                    Warning(terrain, issue.Position);
                }
            }

            if (preview.GondolaPlan != null)
            {
                foreach (var issue in preview.GondolaPlan.Issues)
                {
                    Warning(terrain, issue.Position);
                }
            }
        }

        private void Ghost(Renderer renderer, bool invalid)
        {
            if (_ghosts == null)
            {
                return;
            }

            var material = invalid ? _ghosts.GhostInvalid : _ghosts.Ghost;
            var materials = renderer.sharedMaterials;
            for (var i = 0; i < materials.Length; i++)
            {
                materials[i] = material;
            }

            renderer.sharedMaterials = materials;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        private void Warning(ITowTerrain terrain, float2 at)
        {
            if (_ghosts == null)
            {
                return;
            }

            _warningMesh ??= TowLiftView.CreateWarningMesh();
            var go = new GameObject("Warning");
            go.transform.SetParent(_root.transform, false);
            go.transform.localPosition = new Vector3(at.x, terrain.AltitudeAt(at.x, at.y) + TowLiftView.WarningHeight - _profile().ValleyFloor, at.y);
            go.AddComponent<MeshFilter>().sharedMesh = _warningMesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = _ghosts.Marker;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColorId, TowLiftView.WarningColour);
            renderer.SetPropertyBlock(block);
            _markers.Add(go);
        }

        private void Clear()
        {
            TowLine?.Dispose();
            TowLine = null;
            if (_root != null)
            {
                Object.Destroy(_root);
            }

            _root = null;
            CableCarLine = null;
            _markers.Clear();
        }

        public void Dispose()
        {
            Clear();
            if (_warningMesh != null)
            {
                Object.Destroy(_warningMesh);
                _warningMesh = null;
            }
        }
    }
}
