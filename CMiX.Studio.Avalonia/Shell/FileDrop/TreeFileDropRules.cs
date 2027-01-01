// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using CMiX.Core.Assets;
using CMiX.Core.Compositing;
using CMiX.Core.Prefabs.Managers;
using CMiX.Foundation.Undo;
using CMiX.Studio.Avalonia.Tree.Nodes;

namespace CMiX.Studio.Avalonia.Shell.FileDrop;

public sealed class TreeFileDropRules
{
    private readonly PathDropRules pathDrop;
    private readonly PrefabManager compositions;
    private readonly TransactionManager transactions;

    public TreeFileDropRules(PathDropRules pathDrop, PrefabManager compositions, TransactionManager transactions)
    {
        this.pathDrop = pathDrop;
        this.compositions = compositions;
        this.transactions = transactions;
    }

    // No node, or a node under no group and no scene, gives null: the drop then goes to the root.
    public TreeNode? FindTarget(TreeNode? hovered) =>
        hovered is null ? null : TreeWalk.ParentsOf(hovered).Prepend(hovered).FirstOrDefault(entry => entry.Item is ComposableBase);

    // The other rows under a scene pass the drop to it but are not the target.
    public bool IsTarget(TreeNode node) => node.Item is ComposableBase;

    public bool Accepts(string path) => pathDrop.AcceptsItem(path);

    public bool CanDrop(IEnumerable<string> paths) => paths.Any(pathDrop.AcceptsItem);

    // A scene takes each file as an entity. A stack (a group or the root) takes the texture of a file.
    // A file with no texture (a geometry, a text) goes as an entity into a new scene of the stack.
    public void Drop(TreeNode? hovered, IReadOnlyList<string> paths)
    {
        var accepted = paths.Where(pathDrop.AcceptsItem).ToList();
        if (accepted.Count == 0)
            return;

        var target = FindTarget(hovered);
        using (transactions.Begin())
        {
            switch (target?.Item)
            {
                case Layer layer:
                    AddPaths(layer, accepted);
                    break;
                case Composition composition:
                    AddToStack(composition, accepted);
                    break;
                default:
                    AddToRoot(accepted);
                    break;
            }
        }
    }

    private void AddToStack(Composition composition, IReadOnlyList<string> paths)
    {
        foreach (var path in paths.Where(pathDrop.AcceptsTexture))
            pathDrop.AddTexture(composition.LayerManager, path);

        var others = paths.Where(path => !pathDrop.AcceptsTexture(path)).ToList();
        if (others.Count > 0)
            AddLayerWithPaths(composition, others);
    }

    private void AddToRoot(IReadOnlyList<string> paths)
    {
        foreach (var path in paths.Where(pathDrop.AcceptsTexture))
            AddTextureToRoot(path);

        var others = paths.Where(path => !pathDrop.AcceptsTexture(path)).ToList();
        if (others.Count > 0)
            compositions.Edits.AddItem(typeof(Layer), item => AddPathsOnOutput1((Layer)item, others));
    }

    // A root item on output 0 shows on no output.
    private void AddPathsOnOutput1(Layer layer, IReadOnlyList<string> paths)
    {
        layer.SelectedOutput.Value = 1;
        AddPaths(layer, paths);
    }

    // A root item on output 0 shows on no output.
    private void AddTextureToRoot(string path)
    {
        var before = compositions.ManagerData.Items.ToList();
        pathDrop.AddTexture(compositions, path);
        foreach (var added in compositions.ManagerData.Items.Except(before).OfType<IComposable>())
            added.SelectedOutput.Value = 1;
    }

    private void AddLayerWithPaths(Composition composition, IReadOnlyList<string> paths) =>
        composition.LayerManager.Edits.AddItem(typeof(Layer), item => AddPaths((Layer)item, paths));

    private void AddPaths(Layer layer, IEnumerable<string> paths)
    {
        foreach (var path in paths)
            pathDrop.AddItem(layer.ModelEntityManager, path);
    }
}
