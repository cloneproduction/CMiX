// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Tree.Layout;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.UI.Themes;

namespace CMiX.Studio.Avalonia.Views.Tree;

public sealed partial class PanelTreeEntries
{
    public static readonly StyledProperty<IEnumerable<TreeNode>?> RootsProperty =
        AvaloniaProperty.Register<PanelTreeEntries, IEnumerable<TreeNode>?>(nameof(Roots));

    public IEnumerable<TreeNode>? Roots
    {
        get => GetValue(RootsProperty);
        set => SetValue(RootsProperty, value);
    }

    public static readonly StyledProperty<double> EntryHeightProperty =
        AvaloniaProperty.Register<PanelTreeEntries, double>(nameof(EntryHeight), TreeSizes.Default.EntryHeight);

    public double EntryHeight
    {
        get => GetValue(EntryHeightProperty);
        set => SetValue(EntryHeightProperty, value);
    }

    public static readonly StyledProperty<double> EntryGapProperty =
        AvaloniaProperty.Register<PanelTreeEntries, double>(nameof(EntryGap), TreeSizes.Default.Gap);

    public double EntryGap
    {
        get => GetValue(EntryGapProperty);
        set => SetValue(EntryGapProperty, value);
    }

    public static readonly StyledProperty<double> IndentProperty =
        AvaloniaProperty.Register<PanelTreeEntries, double>(nameof(Indent), TreeSizes.Default.Indent);

    public double Indent
    {
        get => GetValue(IndentProperty);
        set => SetValue(IndentProperty, value);
    }

    public static readonly StyledProperty<TreeNode?> SelectedNodeProperty =
        AvaloniaProperty.Register<PanelTreeEntries, TreeNode?>(nameof(SelectedNode));

    public TreeNode? SelectedNode
    {
        get => GetValue(SelectedNodeProperty);
        set => SetValue(SelectedNodeProperty, value);
    }

    public static readonly StyledProperty<IReadOnlyList<TreeNode>?> SelectedNodesProperty =
        AvaloniaProperty.Register<PanelTreeEntries, IReadOnlyList<TreeNode>?>(nameof(SelectedNodes));

    public IReadOnlyList<TreeNode>? SelectedNodes
    {
        get => GetValue(SelectedNodesProperty);
        set => SetValue(SelectedNodesProperty, value);
    }

    // During a search the entries show only the matches and their parents.
    public static readonly StyledProperty<bool> IsSearchActiveProperty =
        AvaloniaProperty.Register<PanelTreeEntries, bool>(nameof(IsSearchActive));

    public bool IsSearchActive
    {
        get => GetValue(IsSearchActiveProperty);
        set => SetValue(IsSearchActiveProperty, value);
    }

    // The toggles of the area: the kinds of rows that the entries show. Null shows every kind.
    public static readonly StyledProperty<TreeViewSettings?> ViewSettingsProperty =
        AvaloniaProperty.Register<PanelTreeEntries, TreeViewSettings?>(nameof(ViewSettings));

    public TreeViewSettings? ViewSettings
    {
        get => GetValue(ViewSettingsProperty);
        set => SetValue(ViewSettingsProperty, value);
    }

    // The time of an entry move. A test sets zero, so the entries are at their place at once.
    public static readonly StyledProperty<TimeSpan> MoveDurationProperty =
        AvaloniaProperty.Register<PanelTreeEntries, TimeSpan>(nameof(MoveDuration), ThemeMotion.Duration);

    public TimeSpan MoveDuration
    {
        get => GetValue(MoveDurationProperty);
        set => SetValue(MoveDurationProperty, value);
    }

    // The top of an entry in the layout. TreeEntrySlide slides its render to it.
    public static readonly AttachedProperty<double> TopProperty =
        AvaloniaProperty.RegisterAttached<PanelTreeEntries, Control, double>("Top");

    public static double GetTop(Control entry) => entry.GetValue(TopProperty);

    public static void SetTop(Control entry, double top) => entry.SetValue(TopProperty, top);
}
