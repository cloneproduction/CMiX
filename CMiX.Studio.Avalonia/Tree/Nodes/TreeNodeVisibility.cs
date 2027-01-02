// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.ComponentModel;
using System.Linq;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Visibility;
using CMiX.Foundation.BaseControls;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Studio.Avalonia.Tree.Nodes;

// Hidden and solo: the eye of the entry, a solo of a sibling, and the hidden entries above it.
public sealed class TreeNodeVisibility : ObservableObject, IDisposable
{
    private readonly TreeNode node;
    private readonly VisibilityProcessor visibility;
    private readonly EntryCounts counts;

    private bool isMutedBySolo;

    internal TreeNodeVisibility(TreeNode node, VisibilityProcessor visibility, EntryCounts counts)
    {
        this.node = node;
        this.visibility = visibility;
        this.counts = counts;

        if (node.Item is not IPrefab prefab)
            return;

        isMutedBySolo = visibility.IsMutedBySolo(prefab.ID);
        visibility.Changed += OnVisibilityChanged;
        HiddenValue = prefab.Hidden;
        HiddenValue.PropertyChanged += OnHiddenChanged;
    }

    // Null for an entry with no eye.
    public GenericValue<bool>? HiddenValue { get; }

    // The engine draws nothing under a hidden entry, but the entries under it keep their own state.
    public bool IsHidden => HiddenValue is { Value: true };

    // A sibling is soloed and this item is not. The engine draws nothing of it, and its eye does not change.
    public bool IsMutedBySolo
    {
        get => isMutedBySolo;
        private set
        {
            if (SetProperty(ref isMutedBySolo, value))
                RaiseUnderHiddenParentChanged();
        }
    }

    // The toggles look greyed but work: the entry keeps its own visibility.
    public bool IsUnderHiddenParent =>
        TreeWalk.ParentsOf(node).Any(parent => parent.Visibility.IsHidden || parent.Visibility.IsMutedBySolo);

    public void Dispose()
    {
        if (HiddenValue is null)
            return;

        visibility.Changed -= OnVisibilityChanged;
        HiddenValue.PropertyChanged -= OnHiddenChanged;
    }

    private void OnVisibilityChanged() => IsMutedBySolo = visibility.IsMutedBySolo(node.Item!.ID);

    private void OnHiddenChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != "Value")
            return;

        OnPropertyChanged(nameof(IsHidden));
        RaiseUnderHiddenParentChanged();
        counts.RecountHiddenAbove();
    }

    private void RaiseUnderHiddenParentChanged()
    {
        foreach (var child in node.Children)
        {
            child.Visibility.OnPropertyChanged(nameof(IsUnderHiddenParent));
            child.Visibility.RaiseUnderHiddenParentChanged();
        }
    }
}
