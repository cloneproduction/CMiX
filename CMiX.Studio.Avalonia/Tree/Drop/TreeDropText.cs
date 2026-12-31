// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using CMiX.Core.Compositing;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Prefabs;
using CMiX.Foundation;
using CMiX.Studio.Avalonia.Prefabs;
using CMiX.Studio.Avalonia.Tree.Add;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.UI.Language;

namespace CMiX.Studio.Avalonia.Tree.Drop;

public static class TreeDropText
{
    public static string CannotHold(IControl item, Type ownerType) =>
        UiText.Format("Cannot put {0} in {1}", KindOfItem(item), KindOf(ownerType));

    public static string CannotTake(TreeList list, TreeNode source) =>
        UiText.Format("\"{0}\" cannot take \"{1}\"", ItemNames.Of(list.OwnerItem), source.ShownName);

    public static string AlsoHeldBy(IReadOnlyList<Layer> sharing)
    {
        var names = sharing.Select(layer => $"\"{ItemNames.Of(layer)}\"").Aggregate((first, second) => UiText.Format("{0} and {1}", first, second));
        if (sharing.Count == 1)
            return UiText.Format("Scene {0} also holds it", names);

        return UiText.Format("Scenes {0} also hold it", names);
    }

    public static string SharesWithOtherLayers(IReadOnlyList<IPrefab> blocking) =>
        UiText.Format("It shares {0} with other scenes", string.Join(", ", blocking.Select(item => $"\"{ItemNames.Of(item)}\"")));

    // The stack is the one that holds the item already.
    public static string AlreadyIn(TreeNode source, IControl stackOwner) =>
        UiText.Format("\"{0}\" is already in {1}", source.ShownName, Quoted(stackOwner));

    public static string DescribeBlock(TreeNode source, TreeNode target, DropPosition position, IReadOnlyList<IPrefab> blocking)
    {
        var to = Quoted(ReceiverOf(target, position));
        if (source.Item is not Layer)
        {
            var fromStack = Quoted(TreeEntryOrder.StackAbove(source)?.OwnerItem);
            var layers = string.Join(", ", blocking.Select(layer => $"\"{ItemNames.Of(layer)}\""));

            return UiText.Format(
                "Cannot move \"{0}\" to {1}.\nThis item is also used by other scenes of {2}: {3}.\nAn item can belong to one group only. Remove the item from the other scenes first, or duplicate it, then move it.",
                source.ShownName, to, fromStack, layers);
        }

        var from = Quoted(source.List?.OwnerItem);
        var names = string.Join(", ", blocking.Select(ItemNames.Of));

        return UiText.Format(
            "Cannot move \"{0}\" to {1}.\nThis scene shares items with other scenes of {2}: {3}.\nAn item can belong to one group only. Remove the item from the other scenes first, or duplicate it, then move the scene.",
            source.ShownName, to, from, names);
    }

    public static string DescribeRefusal(TreeNode source, TreeNode target, DropPosition position, string reason) =>
        UiText.Format("Cannot move \"{0}\" to {1}.\n{2}.", source.ShownName, Quoted(ReceiverOf(target, position)), reason);

    // It does not say "Cannot move": a part of the move can be done.
    public static string DescribeError(TreeNode source, Exception exception) =>
        UiText.Format("The move of \"{0}\" stopped on an error: {1}", source.ShownName, exception.Message);

    // The item that gets the drop: the target for a drop inside, else the owner of the list of the target.
    private static IControl? ReceiverOf(TreeNode target, DropPosition position)
    {
        if (position == DropPosition.Inside)
            return target.Item;

        return target.List?.OwnerItem;
    }

    // The project has no name in the tree: its stack is the root.
    private static string Quoted(IControl? owner)
    {
        if (owner is Project)
            return UiText.Of("the root");

        return $"\"{ItemNames.Of(owner)}\"";
    }

    // A modifier keeps its name, because an owner holds only some of the modifiers: TranslateModifier is Translate modifier.
    private static string KindOfItem(IControl item)
    {
        if (item is IModifier)
            return UiText.Format("{0} modifier", AddableTypes.ShownLabelOf(item.GetType()));

        return KindOf(item.GetType());
    }

    // The word of the UI for the kind of the type: Group, Scene, Entity, Camera, Light, Texture, Filter or Modifier.
    private static string KindOf(Type type)
    {
        if (type == typeof(Composition))
            return UiText.Of("Composition|Group");

        if (type == typeof(Layer))
            return UiText.Of("Scene");

        if (TreeCategories.OfType(type) is { } category)
            return UiText.Of(TreeCategories.Label(category, 1));

        return AddableTypes.ShownLabelOf(type);
    }
}
