using System;
using System.Collections.Generic;
using System.Globalization;
using Mogul.Simulation.Research;
using Mogul.Simulation.Session;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.UI.Hud
{
    /// <summary>
    /// The research tree as a graph inside the Research panel (game-research-tree design §7, research-tree-view spec):
    /// a labelled lane per branch, a node box per node (name, kind icon, state icon and text, cost or progress) and a
    /// line from each prerequisite. Drag or one finger pans, the wheel or a pinch zooms, on-screen arrows, +, − and Fit
    /// do the same without gestures. A tap or click on a node (not a drag) opens its details card; Enter on a focused
    /// node opens it and Escape closes it. Nothing depends on hover or right-click. Styled with design tokens only.
    /// </summary>
    public sealed class ResearchTreeView
    {
        public const string RootName = "research-tree";
        public const string CardName = "research-tree-card";

        private static readonly CultureInfo Figures = CultureInfo.GetCultureInfo("en-GB");

        private readonly Func<GameSession> _session;
        private readonly Dictionary<string, VisualElement> _nodes = new Dictionary<string, VisualElement>();
        private readonly List<(string From, string To)> _links = new List<(string From, string To)>();
        private ResearchSystem _research;
        private ResearchTreeLayout _layout;
        private string _pressedNode;
        private bool _framed;

        public ResearchTreeView(Func<GameSession> session)
        {
            _session = session;
            Camera = new ResearchTreeCamera();
            Gestures = new ResearchTreeGestures(Camera);

            Root = new VisualElement { name = RootName };
            Root.AddToClassList("research-tree");
            Viewport = new VisualElement { name = "research-tree-viewport" };
            Viewport.AddToClassList("research-tree__viewport");
            Content = new VisualElement { name = "research-tree-content", pickingMode = PickingMode.Position };
            Content.AddToClassList("research-tree__content");
            Content.style.transformOrigin = new TransformOrigin(new Length(0f), new Length(0f), 0f);
            Lines = new VisualElement { name = "research-tree-lines", pickingMode = PickingMode.Ignore };
            Lines.AddToClassList("research-tree__lines");
            Lines.generateVisualContent += DrawLines;
            Viewport.Add(Content);
            Root.Add(Viewport);

            Controls = new VisualElement { name = "research-tree-controls" };
            Controls.AddToClassList("research-tree__controls");
            Controls.Add(Control("left", "◀", "Pan left", () => Arrow(new Vector2(-1f, 0f))));
            Controls.Add(Control("right", "▶", "Pan right", () => Arrow(new Vector2(1f, 0f))));
            Controls.Add(Control("up", "▲", "Pan up", () => Arrow(new Vector2(0f, -1f))));
            Controls.Add(Control("down", "▼", "Pan down", () => Arrow(new Vector2(0f, 1f))));
            Controls.Add(Control("zoom-in", "+", "Zoom in", ZoomIn));
            Controls.Add(Control("zoom-out", "−", "Zoom out", ZoomOut));
            Controls.Add(Control("fit", "Fit", "Show the whole tree", Fit));
            Root.Add(Controls);

            Card = new VisualElement { name = CardName };
            Card.AddToClassList("research-tree__card");
            Card.style.display = DisplayStyle.None;
            Root.Add(Card);

            Viewport.RegisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
            Viewport.RegisterCallback<PointerMoveEvent>(OnPointerMove, TrickleDown.TrickleDown);
            Viewport.RegisterCallback<PointerUpEvent>(OnPointerUp, TrickleDown.TrickleDown);
            Viewport.RegisterCallback<PointerCaptureOutEvent>(_ => Gestures.Cancel());
            Viewport.RegisterCallback<WheelEvent>(OnWheel);
            Viewport.RegisterCallback<GeometryChangedEvent>(_ => SyncSizes());
        }

        public VisualElement Root { get; }

        public VisualElement Viewport { get; }

        public VisualElement Content { get; }

        public VisualElement Lines { get; }

        public VisualElement Controls { get; }

        /// <summary>The details card of the selected node.</summary>
        public VisualElement Card { get; }

        public ResearchTreeCamera Camera { get; }

        public ResearchTreeGestures Gestures { get; }

        public ResearchTreeLayout Layout => _layout;

        /// <summary>The prerequisite lines drawn, from prerequisite to node.</summary>
        public IReadOnlyList<(string From, string To)> Links => _links;

        /// <summary>The node whose card is open; null when none.</summary>
        public string SelectedId { get; private set; }

        public bool CardOpen => SelectedId != null;

        public static string NodeName(string id) => "research-tree-node-" + id.Replace('.', '-');

        public VisualElement NodeOf(string id) => id != null && _nodes.TryGetValue(id, out var n) ? n : null;

        public Button ControlOf(string control) => Controls.Q<Button>("research-tree-" + control);

        /// <summary>A card action ("research", "queue", "close"); null when the card has none.</summary>
        public Button CardAction(string action) => Card.Q<Button>(CardName + "-" + action);

        public static string StateText(ResearchNodeState state) => state switch
        {
            ResearchNodeState.Available => "Available",
            ResearchNodeState.Queued => "Queued",
            ResearchNodeState.InProgress => "In progress",
            ResearchNodeState.Invented => "Invented",
            ResearchNodeState.ComingSoon => "Coming soon",
            _ => "Locked",
        };

        /// <summary>The class key of a state ("in-progress"): its node style and its icon.</summary>
        public static string StateKey(ResearchNodeState state) => state switch
        {
            ResearchNodeState.Available => "available",
            ResearchNodeState.Queued => "queued",
            ResearchNodeState.InProgress => "in-progress",
            ResearchNodeState.Invented => "invented",
            ResearchNodeState.ComingSoon => "coming-soon",
            _ => "locked",
        };

        /// <summary>Every state, for checks.</summary>
        public static readonly ResearchNodeState[] States =
        {
            ResearchNodeState.Locked, ResearchNodeState.Available, ResearchNodeState.Queued,
            ResearchNodeState.InProgress, ResearchNodeState.Invented, ResearchNodeState.ComingSoon,
        };

        /// <summary>Binds the view to <paramref name="research"/> and builds the graph (when the panel opens).</summary>
        public void Bind(ResearchSystem research)
        {
            if (_research != research || _layout == null)
            {
                _research = research;
                Build();
            }

            Refresh();
        }

        /// <summary>Shows every node's latest state, cost or progress, and the open card.</summary>
        public void Refresh()
        {
            if (_research == null)
            {
                return;
            }

            foreach (var pair in _nodes)
            {
                var project = _research.Find(pair.Key);
                var state = _research.StateOf(pair.Key);
                var node = pair.Value;
                foreach (var s in States)
                {
                    node.EnableInClassList("research-tree__node--" + StateKey(s), s == state);
                    node.Q("research-tree-state-icon").EnableInClassList("research-tree__state-icon--" + StateKey(s), s == state);
                }

                node.Q<Label>(node.name + "-state").text = StateText(state);
                node.Q<Label>(node.name + "-icon-text").text = state == ResearchNodeState.Invented ? "✓" : string.Empty;
                node.Q<Label>(node.name + "-cost").text = CostText(project, state);
            }

            if (SelectedId != null)
            {
                FillCard(SelectedId);
            }
        }

        private string CostText(ResearchProject project, ResearchNodeState state) =>
            state == ResearchNodeState.InProgress || (state != ResearchNodeState.Invented && _research.PointsOf(project.Id) > 0)
                ? ResearchPanel.PointsText(_research.PointsOf(project.Id), project.Points)
                : state == ResearchNodeState.Invented ? string.Empty
                : $"{project.Points:0.#} RP".Replace(',', '.');

        private void Build()
        {
            Content.Clear();
            _nodes.Clear();
            _links.Clear();
            SelectedId = null;
            Card.style.display = DisplayStyle.None;
            _layout = ResearchTreeLayout.Compute(_research.Catalogue);
            Content.style.width = _layout.Size.x;
            Content.style.height = _layout.Size.y;
            foreach (var lane in _layout.Lanes)
            {
                var id = ResearchBranches.IdOf(lane.Branch);
                var band = new VisualElement { name = "research-tree-lane-" + id, pickingMode = PickingMode.Ignore };
                band.AddToClassList("research-tree__lane");
                band.EnableInClassList("research-tree__lane--odd", (int)lane.Branch % 2 == 1);
                band.style.top = lane.Top;
                band.style.height = lane.Height;
                band.style.width = _layout.Size.x;
                var label = new Label(lane.Name) { name = "research-tree-lane-label-" + id, pickingMode = PickingMode.Ignore };
                label.AddToClassList("caption");
                label.AddToClassList("research-tree__lane-label");
                label.style.width = ResearchTreeLayout.LaneLabelWidth - 8f;
                band.Add(label);
                Content.Add(band);
            }

            Lines.style.width = _layout.Size.x;
            Lines.style.height = _layout.Size.y;
            Content.Add(Lines);
            foreach (var n in _layout.Nodes)
            {
                foreach (var pre in n.Project.Prerequisites)
                {
                    if (_layout.TryGet(pre, out _))
                    {
                        _links.Add((pre, n.Project.Id));
                    }
                }

                Content.Add(BuildNode(n));
            }

            Lines.MarkDirtyRepaint();
            _framed = false;
            SyncSizes();
        }

        private VisualElement BuildNode(ResearchTreeNodeLayout n)
        {
            var name = NodeName(n.Project.Id);
            var node = new VisualElement { name = name, focusable = true, tabIndex = 0, userData = n.Project.Id };
            node.AddToClassList("research-tree__node");
            node.style.left = n.Box.x;
            node.style.top = n.Box.y;
            node.style.width = n.Box.width;
            node.style.height = n.Box.height;

            var head = new VisualElement { pickingMode = PickingMode.Ignore };
            head.AddToClassList("research-tree__node-head");
            var kind = new VisualElement { name = name + "-kind", pickingMode = PickingMode.Ignore };
            kind.AddToClassList("research-tree__kind");
            kind.AddToClassList("research-tree__kind--" + ResearchBranches.IdOf(ResearchTreeLayout.BranchOf(n.Project)));
            head.Add(kind);
            head.Add(NodeLabel(name + "-name", n.Project.Name, "research-tree__node-name"));
            node.Add(head);

            var stateRow = new VisualElement { pickingMode = PickingMode.Ignore };
            stateRow.AddToClassList("research-tree__state-row");
            var icon = new VisualElement { name = "research-tree-state-icon", pickingMode = PickingMode.Ignore };
            icon.AddToClassList("research-tree__state-icon");
            icon.Add(NodeLabel(name + "-icon-text", string.Empty, "research-tree__state-glyph"));
            stateRow.Add(icon);
            stateRow.Add(NodeLabel(name + "-state", string.Empty, "research-tree__state"));
            node.Add(stateRow);
            node.Add(NodeLabel(name + "-cost", string.Empty, "research-tree__cost"));

            var id = n.Project.Id;
            node.RegisterCallback<NavigationSubmitEvent>(e =>
            {
                e.StopPropagation();
                OpenCard(id);
            });
            node.RegisterCallback<KeyDownEvent>(e =>
            {
                if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter)
                {
                    e.StopPropagation();
                    OpenCard(id);
                }
            });
            _nodes[id] = node;
            return node;
        }

        private static Label NodeLabel(string name, string text, string style)
        {
            var label = new Label(text) { name = name, pickingMode = PickingMode.Ignore };
            label.AddToClassList(style);
            return label;
        }

        private Button Control(string key, string text, string tooltip, Action run)
        {
            var button = new Button(run) { name = "research-tree-" + key, text = text, tooltip = tooltip };
            button.AddToClassList("mogul-button");
            button.AddToClassList("research-tree__control");
            return button;
        }

        // --- pan and zoom ---------------------------------------------------------------------------------------

        public void Arrow(Vector2 direction)
        {
            Camera.Arrow(direction);
            Apply();
        }

        public void ZoomIn()
        {
            Camera.ZoomIn();
            Apply();
        }

        public void ZoomOut()
        {
            Camera.ZoomOut();
            Apply();
        }

        public void Fit()
        {
            Camera.Fit();
            Apply();
        }

        private void SyncSizes()
        {
            var size = Viewport.contentRect.size;
            if (_layout == null || float.IsNaN(size.x) || size.x <= 0f || size.y <= 0f)
            {
                return;
            }

            Camera.SetSizes(size, _layout.Size);
            if (!_framed)
            {
                _framed = true;
                Camera.Fit();
            }

            Apply();
        }

        private void Apply()
        {
            Content.style.translate = new Translate(Camera.Offset.x, Camera.Offset.y);
            Content.style.scale = new Scale(new Vector3(Camera.Zoom, Camera.Zoom, 1f));
        }

        private void OnPointerDown(PointerDownEvent e)
        {
            if (e.pointerType == UnityEngine.UIElements.PointerType.mouse && e.button != 0)
            {
                return; // right-click is never needed
            }

            if (Gestures.Count == 0)
            {
                _pressedNode = NodeIdOf(e.target as VisualElement);
            }

            Viewport.CapturePointer(e.pointerId);
            Gestures.Down(e.pointerId, Viewport.WorldToLocal(e.position), e.timestamp);
            e.StopPropagation();
        }

        private void OnPointerMove(PointerMoveEvent e)
        {
            if (!Viewport.HasPointerCapture(e.pointerId))
            {
                return;
            }

            Gestures.Move(e.pointerId, Viewport.WorldToLocal(e.position));
            Apply();
            e.StopPropagation();
        }

        private void OnPointerUp(PointerUpEvent e)
        {
            if (!Viewport.HasPointerCapture(e.pointerId))
            {
                return;
            }

            Viewport.ReleasePointer(e.pointerId);
            var tap = Gestures.Up(e.pointerId, Viewport.WorldToLocal(e.position), e.timestamp);
            e.StopPropagation();
            if (tap && _pressedNode != null)
            {
                var id = _pressedNode;
                _pressedNode = null;
                NodeOf(id)?.Focus();
                OpenCard(id);
            }
        }

        private void OnWheel(WheelEvent e)
        {
            if (Mathf.Abs(e.delta.y) < 1e-3f)
            {
                return;
            }

            Camera.ZoomAt(e.delta.y < 0 ? ResearchTreeCamera.ZoomStep : 1f / ResearchTreeCamera.ZoomStep, Viewport.WorldToLocal(e.mousePosition));
            Apply();
            e.StopPropagation();
        }

        private static string NodeIdOf(VisualElement element)
        {
            for (var e = element; e != null; e = e.parent)
            {
                if (e.userData is string id && e.ClassListContains("research-tree__node"))
                {
                    return id;
                }
            }

            return null;
        }

        private void DrawLines(MeshGenerationContext ctx)
        {
            if (_layout == null)
            {
                return;
            }

            var p = ctx.painter2D;
            p.strokeColor = Lines.resolvedStyle.color;
            p.lineWidth = 2f;
            foreach (var (from, to) in _links)
            {
                if (!_layout.TryGet(from, out var a) || !_layout.TryGet(to, out var b))
                {
                    continue;
                }

                var start = new Vector2(a.Box.xMax, a.Box.center.y);
                var end = new Vector2(b.Box.xMin, b.Box.center.y);
                var bend = Mathf.Max(12f, (end.x - start.x) * 0.5f);
                p.BeginPath();
                p.MoveTo(start);
                p.BezierCurveTo(start + new Vector2(bend, 0f), end - new Vector2(bend, 0f), end);
                p.Stroke();
            }
        }

        // --- details card ---------------------------------------------------------------------------------------

        /// <summary>Selects <paramref name="id"/> and opens its details card.</summary>
        public void OpenCard(string id)
        {
            if (_research?.Find(id) == null)
            {
                return;
            }

            if (SelectedId != null)
            {
                NodeOf(SelectedId)?.RemoveFromClassList("research-tree__node--selected");
            }

            SelectedId = id;
            NodeOf(id)?.AddToClassList("research-tree__node--selected");
            FillCard(id);
            Card.style.display = DisplayStyle.Flex;
            var scroll = Root.GetFirstAncestorOfType<ScrollView>();
            if (scroll != null)
            {
                Card.schedule.Execute(() =>
                {
                    if (CardOpen)
                    {
                        scroll.ScrollTo(Card); // the card sits under the tree: bring it (and its actions) into view
                    }
                });
            }
        }

        /// <summary>Closes the card; focus returns to its node.</summary>
        public void CloseCard()
        {
            if (SelectedId == null)
            {
                return;
            }

            var node = NodeOf(SelectedId);
            node?.RemoveFromClassList("research-tree__node--selected");
            SelectedId = null;
            Card.style.display = DisplayStyle.None;
            Card.Clear();
            node?.Focus();
        }

        private void FillCard(string id)
        {
            var project = _research.Find(id);
            var state = _research.StateOf(id);
            var session = _session();
            Card.Clear();
            var head = new VisualElement();
            head.AddToClassList("research-tree__card-head");
            head.Add(CardLabel("name", project.Name, "research-tree__card-name"));
            var close = new Button(CloseCard) { name = CardName + "-close", text = "✕", tooltip = "Close" };
            close.AddToClassList("mogul-button");
            close.AddToClassList("research-tree__card-close");
            head.Add(close);
            Card.Add(head);
            Card.Add(CardLabel("state", "State: " + StateText(state), "research-tree__card-line"));
            if (project.Description.Length > 0)
            {
                Card.Add(CardLabel("description", project.Description, "research-tree__card-line"));
            }

            Card.Add(CardLabel("branch", "Branch: " + project.Branch, "research-tree__card-line"));
            var needs = new List<string>();
            var missing = new List<string>();
            foreach (var pre in project.Prerequisites)
            {
                var name = _research.Find(pre)?.Name ?? pre;
                needs.Add($"{name} ({StateText(_research.StateOf(pre))})");
                if (!_research.IsInvented(pre))
                {
                    missing.Add(name);
                }
            }

            Card.Add(CardLabel("prerequisites", "Prerequisites: " + (needs.Count == 0 ? "none" : string.Join(", ", needs)), "research-tree__card-line"));
            if (missing.Count > 0 && state != ResearchNodeState.Invented)
            {
                Card.Add(CardLabel("missing", "Missing: " + string.Join(", ", missing), "research-tree__card-line"));
            }

            if (project.Planned)
            {
                Card.Add(CardLabel("unlocks", "Coming soon: not in the game yet.", "research-tree__card-line"));
            }
            else
            {
                var gain = project.UnlocksText.Length > 0 ? project.UnlocksText : string.Join(", ", project.Unlocks);
                Card.Add(CardLabel("unlocks", (project.Effects.Count > 0 && project.Unlocks.Count == 0 ? "Effect: " : "Unlocks: ") + gain, "research-tree__card-line"));
            }

            Card.Add(CardLabel("cost", "Cost: " + ResearchPanel.PointsText(_research.PointsOf(id), project.Points), "research-tree__card-line"));
            var today = session?.Today ?? DateTime.Today;
            var canStart = _research.CanStart(id) && id != _research.ActiveId;
            var canQueue = _research.CanQueue(id) && !_research.QueueFull;
            if (canStart || canQueue || state == ResearchNodeState.InProgress || state == ResearchNodeState.Queued)
            {
                var finish = state == ResearchNodeState.InProgress || state == ResearchNodeState.Queued
                    ? _research.EstimatedFinish(id, today)
                    : _research.EstimatedFinishIfStarted(id, today);
                Card.Add(CardLabel("estimate", finish.HasValue ? "Estimated finish: " + ResearchPanel.DateText(finish.Value) : ResearchPanel.NoEstimateText, "research-tree__card-line"));
            }

            var actions = new VisualElement();
            actions.AddToClassList("research-tree__card-actions");
            if (canStart)
            {
                actions.Add(CardButton("research", "Research", () => session?.StartResearch(id)));
            }

            if (canQueue && _research.ActiveId != null)
            {
                actions.Add(CardButton("queue", "Queue", () => session?.QueueResearch(id)));
            }

            if (actions.childCount > 0)
            {
                Card.Add(actions);
            }
        }

        private static Label CardLabel(string key, string text, string style)
        {
            var label = new Label(text) { name = CardName + "-" + key, pickingMode = PickingMode.Ignore };
            label.AddToClassList("body");
            label.AddToClassList(style);
            return label;
        }

        private static Button CardButton(string key, string text, Action run)
        {
            var button = new Button(run) { name = CardName + "-" + key, text = text };
            button.AddToClassList("mogul-button");
            button.AddToClassList("research-tree__card-action");
            return button;
        }
    }
}
