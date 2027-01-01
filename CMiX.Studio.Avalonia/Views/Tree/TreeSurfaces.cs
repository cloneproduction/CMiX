// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Avalonia.Controls;
using CMiX.Studio.Avalonia.Tree.Add;
using CMiX.Studio.Avalonia.Tree.Drag;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.Tree.Layout;
using CMiX.Studio.Avalonia.Tree.Move;
using CMiX.Studio.Avalonia.Tree.Nodes;

namespace CMiX.Studio.Avalonia.Views.Tree;

// The card areas and the marks on entries and areas (selection, hover, drop target), in tree order.
internal sealed class TreeSurfaces
{
    private readonly PanelTreeEntries panel;
    private readonly List<FrameTreeCard> areas = [];
    private readonly TreeSpareControls<FrameTreeCard> spareAreas = new();
    private readonly FrameTreeOutline outline = new() { IsHitTestVisible = false, IsVisible = false, ZIndex = TreeLayers.DropOutline };

    private readonly FrameTreeAdd addLine = new() { IsHitTestVisible = false, IsVisible = false, ZIndex = TreeLayers.DropOutline };

    private TreeNode? selected;
    private IReadOnlySet<TreeNode> alsoSelected = ImmutableHashSet<TreeNode>.Empty;
    private TreeNode? dropTarget;
    private bool isDragging;

    public TreeSurfaces(PanelTreeEntries panel)
    {
        this.panel = panel;
    }

    public IReadOnlyList<FrameTreeCard> Areas => areas;

    public FrameTreeOutline Outline => outline;

    public FrameTreeAdd AddLine => addLine;

    // Gives the line of the open Add menu, or null. Each new layout asks again, so the line follows every change of the rows.
    public Func<TreeAddLine?>? AddLineSource { get; set; }

    public TreeNode? DropTarget => dropTarget;

    public FrameTreeCard? CardAreaOf(TreeEntryKey key) => areas.FirstOrDefault(area => area.Place?.Key == key);

    public void Show(IReadOnlyList<TreeEntry> entries, TreeLayout shown)
    {
        var window = panel.EntryWindow;
        var cards = new List<(TreeEntry Entry, TreePlace Place)>();
        var cardKeys = new HashSet<TreeEntryKey>();
        foreach (var entry in entries)
        {
            if (shown.PlaceOf(entry.Key) is { CanToggle: true } place && window.Overlaps(place.Y, place.AreaHeight))
            {
                cards.Add((entry, place));
                cardKeys.Add(entry.Key);
            }
        }

        var kept = new Dictionary<TreeEntryKey, FrameTreeCard>();
        foreach (var area in areas)
        {
            if (cardKeys.Contains(area.Place!.Key))
                kept.Add(area.Place.Key, area);
            else
            {
                area.Place = null;
                spareAreas.Keep(area);
            }
        }

        areas.Clear();
        foreach (var card in cards)
            areas.Add(AreaOf(kept, card.Entry, card.Place));

        if (!panel.Children.Contains(outline))
            panel.Children.Add(outline);
        if (!panel.Children.Contains(addLine))
            panel.Children.Add(addLine);
        ShowMarks();
    }

    // During a drag, the hover and the selection marks hide and the holder of the candidate is the drop target.
    public void ShowDrag(TreeDragLook look)
    {
        isDragging = true;
        dropTarget = look.DropTarget;
        Show(look.Entries, look.Layout);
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
        var entries = panel.Controls.RealizedEntries.ToList();
        var marks = isDragging ? new TreeMarks(null, dropTarget) : new TreeMarks(selected, dropTarget) { AlsoSelected = alsoSelected };
        foreach (var entry in entries)
            entry.ShowMarks(marks);
        foreach (var area in areas)
            area.ShowMarks(marks);
        outline.Show(dropTarget, dropTarget is null ? null : panel.Controls.PlaceOf(dropTarget));
        ShowAddLine();
    }

    // A drag hides the line, so it never shows with the outline.
    public void ShowAddLine()
    {
        var line = isDragging || dropTarget is not null ? null : AddLineSource?.Invoke();
        if (addLine.Show(line, line?.TopOfNewRow(panel.LiveEntries, panel.Layout, panel.Sizes, panel.ShownFilter)))
            panel.InvalidateArrange();
    }

    // An area that stays in the window keeps its control. A card that comes into the window takes a spare control first.
    private FrameTreeCard AreaOf(Dictionary<TreeEntryKey, FrameTreeCard> kept, TreeEntry entry, TreePlace place)
    {
        if (!kept.Remove(place.Key, out var area))
            area = spareAreas.Take() ?? AddArea();

        area.ZIndex = TreeLayers.CardArea + place.Depth;
        area.Place = place;
        area.DataContext = entry.Node;
        return area;
    }

    private FrameTreeCard AddArea()
    {
        var area = new FrameTreeCard();
        panel.Children.Add(area);
        return area;
    }
}
