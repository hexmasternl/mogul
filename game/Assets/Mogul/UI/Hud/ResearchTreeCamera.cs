using System.Collections.Generic;
using UnityEngine;

namespace Mogul.UI.Hud
{
    /// <summary>
    /// Pan and zoom of the research tree view (game-research-tree design §7): the content's offset (viewport pixels)
    /// and zoom, clamped so part of the tree stays in view and nodes stay at least 44 × 44 reference pixels
    /// (<see cref="MinZoom"/> × <see cref="ResearchTreeLayout.NodeHeight"/> = 44).
    /// </summary>
    public sealed class ResearchTreeCamera
    {
        public const float MinZoom = 0.5f;
        public const float MaxZoom = 1.5f;

        /// <summary>One + or − step multiplies or divides the zoom by this.</summary>
        public const float ZoomStep = 1.25f;

        /// <summary>Pixels of the tree that stay inside the viewport on each axis at any pan.</summary>
        public const float KeepVisible = 48f;

        /// <summary>An arrow button pans by this share of the viewport.</summary>
        public const float ArrowShare = 0.25f;

        public Vector2 Viewport { get; private set; }

        public Vector2 Content { get; private set; }

        public float Zoom { get; private set; } = 1f;

        /// <summary>Where the content's top-left corner sits in the viewport.</summary>
        public Vector2 Offset { get; private set; }

        public void SetSizes(Vector2 viewport, Vector2 content)
        {
            Viewport = viewport;
            Content = content;
            Clamp();
        }

        public void PanBy(Vector2 delta)
        {
            Offset += delta;
            Clamp();
        }

        /// <summary>Pans by an arrow button: (−1, 0) shows more on the left, and so on.</summary>
        public void Arrow(Vector2 direction) => PanBy(new Vector2(-direction.x * Viewport.x, -direction.y * Viewport.y) * ArrowShare);

        /// <summary>Multiplies the zoom by <paramref name="factor"/> (clamped) keeping the content point under <paramref name="pivot"/> (viewport pixels) in place.</summary>
        public void ZoomAt(float factor, Vector2 pivot)
        {
            var zoom = Mathf.Clamp(Zoom * factor, MinZoom, MaxZoom);
            var contentPoint = (pivot - Offset) / Zoom;
            Zoom = zoom;
            Offset = pivot - contentPoint * Zoom;
            Clamp();
        }

        public void ZoomIn() => ZoomAt(ZoomStep, Viewport * 0.5f);

        public void ZoomOut() => ZoomAt(1f / ZoomStep, Viewport * 0.5f);

        /// <summary>
        /// Frames the whole tree: the zoom that fits it (never below <see cref="MinZoom"/> or above 1), centred on each
        /// axis where it fits; where even the smallest zoom is too big, the tree starts at the lane labels and the
        /// roots (left and top), so the first research is in view.
        /// </summary>
        public void Fit()
        {
            if (Content.x <= 0f || Content.y <= 0f || Viewport.x <= 0f || Viewport.y <= 0f)
            {
                return;
            }

            Zoom = Mathf.Clamp(Mathf.Min(Viewport.x / Content.x, Viewport.y / Content.y, 1f), MinZoom, MaxZoom);
            var spare = Viewport - Content * Zoom;
            Offset = new Vector2(Mathf.Max(0f, spare.x * 0.5f), Mathf.Max(0f, spare.y * 0.5f));
            Clamp();
        }

        /// <summary>The content point (zoom-1 pixels) at viewport point <paramref name="viewportPoint"/>.</summary>
        public Vector2 ToContent(Vector2 viewportPoint) => (viewportPoint - Offset) / Zoom;

        private void Clamp()
        {
            Offset = new Vector2(ClampAxis(Offset.x, Viewport.x, Content.x * Zoom), ClampAxis(Offset.y, Viewport.y, Content.y * Zoom));
        }

        private static float ClampAxis(float offset, float view, float size)
        {
            var keep = Mathf.Min(KeepVisible, size, view);
            return Mathf.Clamp(offset, keep - size, view - keep);
        }
    }

    /// <summary>
    /// Turns pointers on the tree view into pan, pinch zoom and taps (game-research-tree design §7): one pointer drags
    /// to pan; two pointers pinch to zoom around their centre; a pointer that goes up within <see cref="TapDistance"/>
    /// pixels and <see cref="TapMilliseconds"/> of going down, with no second pointer meanwhile, is a tap. Positions are
    /// viewport pixels.
    /// </summary>
    public sealed class ResearchTreeGestures
    {
        public const float TapDistance = 10f;
        public const long TapMilliseconds = 300;

        private readonly ResearchTreeCamera _camera;
        private readonly Dictionary<int, Vector2> _pointers = new Dictionary<int, Vector2>();
        private Vector2 _downAt;
        private long _downTime;
        private bool _tapPossible;

        public ResearchTreeGestures(ResearchTreeCamera camera) => _camera = camera;

        /// <summary>Pointers currently down.</summary>
        public int Count => _pointers.Count;

        /// <summary>Whether the current single-pointer press has moved far enough to be a drag.</summary>
        public bool Dragging { get; private set; }

        public void Down(int pointerId, Vector2 position, long timeMs)
        {
            _pointers[pointerId] = position;
            if (_pointers.Count == 1)
            {
                _downAt = position;
                _downTime = timeMs;
                _tapPossible = true;
                Dragging = false;
            }
            else
            {
                _tapPossible = false;
            }
        }

        public void Move(int pointerId, Vector2 position)
        {
            if (!_pointers.TryGetValue(pointerId, out var before))
            {
                return;
            }

            if (_pointers.Count == 1)
            {
                if (!Dragging && Vector2.Distance(position, _downAt) > TapDistance)
                {
                    Dragging = true;
                    _tapPossible = false;
                    _camera.PanBy(position - _downAt); // the movement before the threshold too
                }
                else if (Dragging)
                {
                    _camera.PanBy(position - before);
                }

                _pointers[pointerId] = position;
                return;
            }

            Vector2 other = default;
            foreach (var p in _pointers)
            {
                if (p.Key != pointerId)
                {
                    other = p.Value;
                    break;
                }
            }

            var oldDistance = Vector2.Distance(before, other);
            var newDistance = Vector2.Distance(position, other);
            _pointers[pointerId] = position;
            var oldCentre = (before + other) * 0.5f;
            var newCentre = (position + other) * 0.5f;
            if (oldDistance > 1f)
            {
                _camera.ZoomAt(newDistance / oldDistance, oldCentre);
            }

            _camera.PanBy(newCentre - oldCentre);
        }

        /// <summary>Releases a pointer; true when it ends a tap.</summary>
        public bool Up(int pointerId, Vector2 position, long timeMs)
        {
            if (!_pointers.Remove(pointerId))
            {
                return false;
            }

            var tap = _pointers.Count == 0 && _tapPossible && Vector2.Distance(position, _downAt) <= TapDistance && timeMs - _downTime <= TapMilliseconds;
            if (_pointers.Count == 0)
            {
                Dragging = false;
                _tapPossible = false;
            }

            return tap;
        }

        /// <summary>Forgets every pointer (capture lost).</summary>
        public void Cancel()
        {
            _pointers.Clear();
            Dragging = false;
            _tapPossible = false;
        }
    }
}
