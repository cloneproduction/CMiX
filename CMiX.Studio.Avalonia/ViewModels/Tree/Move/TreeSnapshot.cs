// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using CMiX.Studio.Avalonia.ViewModels.Tree;
using CMiX.Studio.Avalonia.ViewModels.Tree.Nodes;
using CMiX.Studio.Avalonia.ViewModels.Tree.Rows;

namespace CMiX.Studio.Avalonia.ViewModels.Tree.Move
{
    public sealed class TreeSnapshot
    {
        public TreeSnapshot(IReadOnlyList<TreeRow> roots)
        {
            Roots = roots;
        }

        public IReadOnlyList<TreeRow> Roots { get; }

        public static TreeSnapshot Of(IEnumerable<TreeNode> roots) => Of(roots, ListTreeSearchFilter.None);

        public static TreeSnapshot Of(IEnumerable<TreeNode> roots, ListTreeSearchFilter filter) => new(RowsOf(roots, 0, null, filter));

        public IReadOnlyList<TreeRow> VisibleRows()
        {
            var rows = new List<TreeRow>();
            AddVisibleRows(Roots, rows);
            return rows;
        }

        public IReadOnlyList<TreeNode> VisibleNodes() => VisibleRows().Select(row => row.Node).OfType<TreeNode>().ToArray();

        // Also the rows under a closed card, in tree order.
        public IReadOnlyList<TreeRow> AllRows()
        {
            var rows = new List<TreeRow>();
            AddAllRows(Roots, rows);
            return rows;
        }

        // Null when the node has no row in the snapshot.
        public TreeRow? RowOf(TreeNode node) => AllRows().FirstOrDefault(row => ReferenceEquals(row.Node, node));

        private static void AddAllRows(IEnumerable<TreeRow> nodes, List<TreeRow> rows)
        {
            foreach (var row in nodes)
            {
                rows.Add(row);
                AddAllRows(row.Children, rows);
            }
        }

        private static void AddVisibleRows(IEnumerable<TreeRow> nodes, List<TreeRow> rows)
        {
            foreach (var row in nodes)
            {
                rows.Add(row);
                if (row.IsExpanded)
                    AddVisibleRows(row.Children, rows);
            }
        }

        private static IReadOnlyList<TreeRow> RowsOf(IEnumerable<TreeNode> nodes, int depth, ListTreeRowKey? parent, ListTreeSearchFilter filter) =>
            nodes.Where(filter.Shows).Select(node => RowOf(node, depth, ListTreeRowKey.Of(node, parent), filter)).Where(row => row.IsShown).ToArray();

        private static TreeRow RowOf(TreeNode node, int depth, ListTreeRowKey key, ListTreeSearchFilter filter) =>
            new(key, node, depth, IsCard(node), node.Group != null, filter.ShowsOpen(node), RowsOf(node.Children, depth + 1, key, filter));

        private static bool IsCard(TreeNode node) => node.ChildManager != null || node.Children.Count > 0;
    }
}
