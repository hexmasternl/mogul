using System;
using System.Collections.Generic;
using Mogul.Simulation.Research;
using UnityEngine;

namespace Mogul.UI.Hud
{
    /// <summary>One node's place in the tree view: its lane (branch), column (depth), row within the lane and column, and box.</summary>
    public readonly struct ResearchTreeNodeLayout
    {
        public ResearchTreeNodeLayout(ResearchProject project, int lane, int column, int row, Rect box)
        {
            Project = project;
            Lane = lane;
            Column = column;
            Row = row;
            Box = box;
        }

        public ResearchProject Project { get; }

        public int Lane { get; }

        public int Column { get; }

        public int Row { get; }

        /// <summary>The node box in content (reference) pixels at zoom 1.</summary>
        public Rect Box { get; }
    }

    /// <summary>One branch lane: its branch, label and vertical band in content pixels.</summary>
    public readonly struct ResearchTreeLaneLayout
    {
        public ResearchTreeLaneLayout(ResearchBranch branch, float top, float height)
        {
            Branch = branch;
            Top = top;
            Height = height;
        }

        public ResearchBranch Branch { get; }

        public string Name => ResearchBranches.NameOf(Branch);

        public float Top { get; }

        public float Height { get; }
    }

    /// <summary>
    /// The computed tree layout (game-research-tree design §7): one horizontal lane per branch in branch order; a node's
    /// column is its depth (the longest prerequisite chain, across branches too), so it sits right of every
    /// prerequisite; nodes in the same lane and column stack in file order.
    /// </summary>
    public sealed class ResearchTreeLayout
    {
        public const float NodeWidth = 120f;
        public const float NodeHeight = 88f;
        public const float ColumnGap = 36f;
        public const float RowGap = 12f;
        public const float LaneLabelWidth = 104f;
        public const float LanePadding = 12f;

        private readonly Dictionary<string, ResearchTreeNodeLayout> _byId = new Dictionary<string, ResearchTreeNodeLayout>();

        private ResearchTreeLayout(List<ResearchTreeNodeLayout> nodes, List<ResearchTreeLaneLayout> lanes, Vector2 size)
        {
            Nodes = nodes;
            Lanes = lanes;
            Size = size;
            foreach (var n in nodes)
            {
                _byId[n.Project.Id] = n;
            }
        }

        public IReadOnlyList<ResearchTreeNodeLayout> Nodes { get; }

        public IReadOnlyList<ResearchTreeLaneLayout> Lanes { get; }

        /// <summary>The whole tree's size in content pixels at zoom 1.</summary>
        public Vector2 Size { get; }

        public bool TryGet(string id, out ResearchTreeNodeLayout node) => _byId.TryGetValue(id ?? string.Empty, out node);

        /// <summary>The branch of a project (a non-tree project goes in the Lifts lane).</summary>
        public static ResearchBranch BranchOf(ResearchProject project) =>
            project is ResearchNode node ? node.BranchKind : ResearchBranch.Lifts;

        public static ResearchTreeLayout Compute(IReadOnlyList<ResearchProject> projects)
        {
            var byId = new Dictionary<string, ResearchProject>();
            foreach (var p in projects)
            {
                if (!byId.ContainsKey(p.Id))
                {
                    byId.Add(p.Id, p);
                }
            }

            var depth = new Dictionary<string, int>();
            foreach (var p in projects)
            {
                Depth(p.Id, byId, depth, new HashSet<string>());
            }

            var lanes = new List<ResearchTreeLaneLayout>();
            var nodes = new List<ResearchTreeNodeLayout>();
            var top = 0f;
            var maxColumn = 0;
            foreach (var branch in ResearchBranches.All)
            {
                var rowsInColumn = new Dictionary<int, int>();
                var rows = 1;
                var laneNodes = new List<(ResearchProject Project, int Column, int Row)>();
                foreach (var p in projects)
                {
                    if (BranchOf(p) != branch)
                    {
                        continue;
                    }

                    var column = depth[p.Id];
                    rowsInColumn.TryGetValue(column, out var row);
                    rowsInColumn[column] = row + 1;
                    rows = Math.Max(rows, row + 1);
                    maxColumn = Math.Max(maxColumn, column);
                    laneNodes.Add((p, column, row));
                }

                var height = LanePadding * 2 + rows * NodeHeight + (rows - 1) * RowGap;
                foreach (var (project, column, row) in laneNodes)
                {
                    var box = new Rect(LaneLabelWidth + column * (NodeWidth + ColumnGap), top + LanePadding + row * (NodeHeight + RowGap), NodeWidth, NodeHeight);
                    nodes.Add(new ResearchTreeNodeLayout(project, (int)branch, column, row, box));
                }

                lanes.Add(new ResearchTreeLaneLayout(branch, top, height));
                top += height;
            }

            var width = LaneLabelWidth + (maxColumn + 1) * NodeWidth + maxColumn * ColumnGap + LanePadding;
            return new ResearchTreeLayout(nodes, lanes, new Vector2(width, top));
        }

        private static int Depth(string id, Dictionary<string, ResearchProject> byId, Dictionary<string, int> depth, HashSet<string> visiting)
        {
            if (depth.TryGetValue(id, out var known))
            {
                return known;
            }

            if (!byId.TryGetValue(id, out var project) || !visiting.Add(id))
            {
                return -1; // unknown or a cycle (the tree check reports both)
            }

            var d = 0;
            foreach (var pre in project.Prerequisites)
            {
                d = Math.Max(d, Depth(pre, byId, depth, visiting) + 1);
            }

            visiting.Remove(id);
            depth[id] = d;
            return d;
        }
    }
}
