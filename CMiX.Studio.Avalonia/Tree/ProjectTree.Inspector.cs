// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using CMiX.Core.Compositing;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Texturing;
using CMiX.Foundation;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Studio.Avalonia.Tree;

// The parts of the inspector that depend on the place of the inspected item: its Output and its "Worn by" section.
public sealed partial class ProjectTree
{
    // The Output setting of the inspected use. Null when the item is not a composable in a stack.
    public OutputState? InspectedOutput { get; private set; }

    // True when an entity wears the inspected group or scene: it renders whole, at its own resolution.
    public bool IsInspectedItemWorn { get; private set; }

    // The open state of the "Worn by" section. It is not saved.
    [ObservableProperty]
    private bool wornByIsExpanded = true;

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

    // A source row is a use of its owner, so the use is the entry above it.
    private OutputState? OutputStateOf(TreeNode? node)
    {
        var use = node?.SourceOf is not null ? node.Parent : node;
        if (use?.Item is not IComposable composable || use.Owner is not { } stack || !use.IsInStack)
            return null;

        return new OutputState(composable, stack, outputRules, project.OutputMappingManager);
    }

    private bool IsWorn(IControl item) =>
        repository.GetCollectionManagers(item).Any(list => list.Owner is ITexturable entity && IsTextureListOf(entity, list));

    private static bool IsTextureListOf(ITexturable entity, CollectionManager list) =>
        ReferenceEquals(entity.Texture.DiffuseTexture.TextureManager.Collection, list)
        || ReferenceEquals(entity.Texture.MaskTexture.TextureManager.Collection, list);
}
