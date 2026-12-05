// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Avalonia.Controls;
using CMiX.Studio.Avalonia.Tree.Drag;
using CMiX.Studio.Avalonia.Tree.Layout;
using CMiX.Studio.Avalonia.Tree.Move;
using CMiX.Studio.Avalonia.Tree.Rows;
using CMiX.Studio.Avalonia.ViewModels.Tree;
using CMiX.Studio.Avalonia.Views.Controls;
using CMiX.Studio.Avalonia.Views.Controls.Tree;

namespace CMiX.Studio.Avalonia.Views
{
    // The card areas and the marks on rows and areas (selection, hover, drop target), in tree order.
    internal sealed class TreeSurfaces
    {
        private readonly PanelTreeRows panel;
        private readonly List<FrameTreeCard> areas = new();
        private readonly TreeSpareControls<FrameTreeCard> spareAreas = new();
        private readonly FrameTreeOutline outline = new() { IsHitTestVisible = false, IsVisible = false, ZIndex = TreeLayers.DropOutline };

        private TreeNode? selected;
        private IReadOnlySet<TreeNode> alsoSelected = ImmutableHashSet<TreeNode>.Empty;
        private TreeNode? dropTarget;
        private bool isDragging;

        public TreeSurfaces(PanelTreeRows panel)
        {
            this.panel = panel;
        }

        public IReadOnlyList<FrameTreeCard> Areas => areas;

        public FrameTreeOutline Outline => outline;

        public TreeNode? DropTarget => dropTarget;

        public FrameTreeCard? CardAreaOf(TreeRowKey key) => areas.FirstOrDefault(area => area.Place?.Key == key);

        public void Show(IReadOnlyList<TreeRow> rows, TreeLayout shown)
        {
            var window = panel.RowWindow;
            var cards = new List<(TreeRow Row, TreePlace Place)>();
            var cardKeys = new HashSet<TreeRowKey>();
            foreach (var row in rows)
            {
                if (shown.PlaceOf(row.Key) is { CanToggle: true } place && window.Overlaps(place.Y, place.AreaHeight))
                {
                    cards.Add((row, place));
                    cardKeys.Add(row.Key);
                }
            }

            var kept = new Dictionary<TreeRowKey, FrameTreeCard>();
            foreach (var area in areas)
            {
                if (cardKeys.Contains(area.Place!.Key))
                    kept.Add(area.Place.Key, area);
                else
                    spareAreas.Keep(area);
            }

            areas.Clear();
            foreach (var card in cards)
                areas.Add(AreaOf(kept, card.Row, card.Place));

            if (!panel.Children.Contains(outline))
                panel.Children.Add(outline);
            ShowMarks();
        }

        // During a drag, the hover and the selection marks hide and the holder of the candidate is the drop target.
        public void ShowDrag(TreeDragLook look)
        {
            isDragging = true;
            dropTarget = look.DropTarget;
            Show(look.Rows, look.Layout);
        }

        public void EndDrag()
        {
            isDragging = false;
            dropTarget = null;
        }

        public void Select(TreeNode? node)
        {
            selected = node;
            ShowMarks();
        }

        public void SelectAlso(IEnumerable<TreeNode> nodes)
        {
            alsoSelected = new HashSet<TreeNode>(nodes, ReferenceEqualityComparer.Instance);
            ShowMarks();
        }

        public void MarkDropTarget(TreeNode? node)
        {
            if (ReferenceEquals(node, dropTarget))
                return;

            dropTarget = node;
            ShowMarks();
        }

        public void ShowMarks()
        {
            var rows = panel.RealizedRows.ToList();
            var marks = isDragging ? new TreeMarks(null, dropTarget) : new TreeMarks(selected, dropTarget) { AlsoSelected = alsoSelected };
            foreach (var row in rows)
                row.ShowMarks(marks);
            foreach (var area in areas)
                area.ShowMarks(marks);
            outline.Show(dropTarget, dropTarget == null ? null : panel.ShownPlaceOf(dropTarget));
        }

        // An area that stays in the window keeps its control. A card that comes into the window takes a spare control first.
        private FrameTreeCard AreaOf(Dictionary<TreeRowKey, FrameTreeCard> kept, TreeRow row, TreePlace place)
        {
            if (!kept.Remove(place.Key, out var area))
                area = spareAreas.Take() ?? AddArea();

            area.ZIndex = TreeLayers.CardArea + place.Depth;
            area.Place = place;
            area.DataContext = row.Node;
            return area;
        }

        private FrameTreeCard AddArea()
        {
            var area = new FrameTreeCard();
            panel.Children.Add(area);
            return area;
        }
    }
}
