// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Linq;
using CMiX.Core.Compositing;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Rendering;
using CMiX.Core.Texturing;
using CMiX.Foundation;
using CMiX.Foundation.Undo;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Studio.Avalonia.Tree;

// The row that the inspector shows, and the parts of the inspector that depend on its place: its Output and its "Worn by" section.
public sealed partial class TreeInspector : ObservableObject, IDisposable
{
    private readonly TreeSelection selection;
    private readonly ControlRepository repository;
    private readonly OutputRules outputRules;
    private readonly OutputMappingManager outputs;
    private readonly UndoManager undo;

    private TreeNode? inspectedNode;

    // True when an undo or a redo removed the shown row. The selection comes back after the remove.
    private bool showsSelectedAfterUndo;

    // The open state of the "Worn by" section. It is not saved.
    [ObservableProperty]
    private bool wornByIsExpanded = true;

    public TreeInspector(TreeSelection selection, ControlRepository repository, OutputRules outputRules, OutputMappingManager outputs,
        UndoManager undo)
    {
        this.selection = selection;
        this.repository = repository;
        this.outputRules = outputRules;
        this.outputs = outputs;
        this.undo = undo;
        repository.ListsChanged += OnListsChanged;
        undo.Changed += OnUndoChanged;
    }

    // Tree.Inspect, a middle click and a new item of the tree set it. When the shown row goes away, the selected row takes its place.
    // A selection never moves the inspector.
    public TreeNode? InspectedNode
    {
        get => inspectedNode;
        private set
        {
            var old = inspectedNode;
            if (!SetProperty(ref inspectedNode, value))
                return;

            if (old is not null)
                old.IsInspected = false;
            if (value is not null)
                value.IsInspected = true;
            UpdateInspectedUse(value);
        }
    }

    // The Output setting of the inspected use. Null when the item is not a composable in a stack.
    public OutputState? InspectedOutput { get; private set; }

    // True when an entity wears the inspected group or scene: it renders whole, at its own resolution.
    public bool IsInspectedItemWorn { get; private set; }

    public void Inspect(TreeNode? node) => InspectedNode = node;

    public void Dispose()
    {
        repository.ListsChanged -= OnListsChanged;
        undo.Changed -= OnUndoChanged;
        InspectedOutput?.Dispose();
    }

    // The inspector of a removed row shows the selected row, else the parent row.
    internal void LeaveRemoved(TreeNode removed)
    {
        if (inspectedNode is null || !inspectedNode.IsOrIsUnder(removed))
            return;

        if (undo.IsApplying)
            showsSelectedAfterUndo = true;
        Inspect(selection.SelectedRowBeside(removed) ?? selection.ParentRowOf(removed));
    }

    internal void ShowSelectedAfterUndo()
    {
        if (!showsSelectedAfterUndo)
            return;

        showsSelectedAfterUndo = false;
        Inspect(selection.SelectedNode);
    }

    private void OnUndoChanged() => ShowSelectedAfterUndo();

    private void UpdateInspectedUse(TreeNode? node)
    {
        InspectedOutput?.Dispose();
        InspectedOutput = OutputStateOf(node);
        IsInspectedItemWorn = node?.InspectorContent is ComposableBase composable && IsWorn(composable);
        OnPropertyChanged(nameof(InspectedOutput));
        OnPropertyChanged(nameof(IsInspectedItemWorn));
    }

    // An entity starts or stops to wear the inspected group or scene.
    private void OnListsChanged()
    {
        var isWorn = inspectedNode?.InspectorContent is ComposableBase composable && IsWorn(composable);
        if (isWorn == IsInspectedItemWorn)
            return;

        IsInspectedItemWorn = isWorn;
        OnPropertyChanged(nameof(IsInspectedItemWorn));
    }

    private OutputState? OutputStateOf(TreeNode? node)
    {
        if (node?.Item is not IComposable composable || node.Owner is not { } stack || !node.IsInStack)
            return null;

        return new OutputState(composable, stack, outputRules, outputs);
    }

    private bool IsWorn(IControl item) =>
        repository.GetCollectionManagers(item).Any(list => list.Owner is ITexturable entity && IsTextureListOf(entity, list));

    private static bool IsTextureListOf(ITexturable entity, CollectionManager list) =>
        ReferenceEquals(entity.Texture.DiffuseTexture.TextureManager.Collection, list)
        || ReferenceEquals(entity.Texture.MaskTexture.TextureManager.Collection, list);
}
