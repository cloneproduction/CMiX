// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using CMiX.Core.Compositing;
using CMiX.Core.Entities;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Prefabs;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using CMiX.Foundation;
using CMiX.Studio.Avalonia.Tree.Add;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.Studio.Avalonia.Tree.Nodes;

namespace CMiX.Studio.Avalonia.Tree.Drop;

public static class TreeDropText
{
    public static string CannotHold(IControl item, Type ownerType) =>
        $"{Capitalized(WithArticle(KindOfItem(item)))} cannot go to {WithArticle(KindOf(ownerType))}";

    public static string CannotTake(TreeList list, TreeNode source) =>
        $"\"{NameOf(list.OwnerItem)}\" cannot take \"{source.Header}\"";

    public static string AlsoHeldBy(IReadOnlyList<Layer> sharing)
    {
        var names = string.Join(" and ", sharing.Select(layer => $"\"{layer.Name.Value}\""));
        if (sharing.Count == 1)
            return $"Scene {names} also holds it";

        return $"Scenes {names} also hold it";
    }

    public static string SharesWithOtherLayers(IReadOnlyList<IPrefab> blocking) =>
        $"It shares {string.Join(", ", blocking.Select(item => $"\"{item.Name.Value}\""))} with other scenes";

    // The stack is the one that holds the item already.
    public static string AlreadyIn(TreeNode source, IControl stackOwner) =>
        $"\"{source.Header}\" is already in {Quoted(stackOwner)}";

    public static string DescribeBlock(TreeNode source, TreeNode target, DropPosition position, IReadOnlyList<IPrefab> blocking)
    {
        var to = Quoted(ReceiverOf(target, position));
        if (source.Item is not Layer)
        {
            var fromStack = Quoted(TreeEntryOrder.StackAbove(source)?.OwnerItem);
            var layers = string.Join(", ", blocking.Select(layer => $"\"{layer.Name.Value}\""));

            return $"Cannot move \"{source.Header}\" to {to}.\n"
                + $"This item is also used by other scenes of {fromStack}: {layers}.\n"
                + "An item can belong to one group only. "
                + "Remove the item from the other scenes first, or duplicate it, then move it.";
        }

        var from = Quoted(source.List?.OwnerItem);
        var names = string.Join(", ", blocking.Select(item => item.Name.Value));

        return $"Cannot move \"{source.Header}\" to {to}.\n"
            + $"This scene shares items with other scenes of {from}: {names}.\n"
            + "An item can belong to one group only. "
            + "Remove the item from the other scenes first, or duplicate it, then move the scene.";
    }

    public static string DescribeRefusal(TreeNode source, TreeNode target, DropPosition position, string reason) =>
        $"Cannot move \"{source.Header}\" to {Quoted(ReceiverOf(target, position))}.\n{reason}.";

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
            return "the root";

        return $"\"{NameOf(owner)}\"";
    }

    private static string NameOf(IControl? owner) => (owner as IPrefab)?.Name.Value ?? string.Empty;

    // A modifier keeps its name, because an owner holds only some of the modifiers: TranslateModifier is Translate modifier.
    private static string KindOfItem(IControl item)
    {
        if (item is IModifier)
            return $"{AddableTypes.LabelOf(item.GetType())} {KindOf(item.GetType())}";

        return KindOf(item.GetType());
    }

    // The word of the UI for the kind of the type: group, scene, entity, camera, light, texture, filter or modifier.
    private static string KindOf(Type type)
    {
        if (type == typeof(Composition))
            return "group";

        if (type == typeof(Layer))
            return "scene";

        if (CategoryOf(type) is { } category)
            return TreeCategories.Label(category, 1).ToLowerInvariant();

        return AddableTypes.LabelOf(type);
    }

    private static TreeCategory? CategoryOf(Type type)
    {
        if (TreeKinds.Of(type) is { } kind)
            return kind.Category;

        if (typeof(IModelEntity).IsAssignableFrom(type))
            return TreeCategory.Entity;

        if (typeof(IModifier).IsAssignableFrom(type))
            return TreeCategory.Modifier;

        if (typeof(ITextureFilter).IsAssignableFrom(type))
            return TreeCategory.Filter;

        if (typeof(ITextureSource).IsAssignableFrom(type))
            return TreeCategory.Texture;

        return null;
    }

    private static string WithArticle(string name) =>
        (name.Length > 0 && "aeiouAEIOU".Contains(name[0]) ? "an " : "a ") + name;

    private static string Capitalized(string text) =>
        text.Length > 0 ? char.ToUpperInvariant(text[0]) + text[1..] : text;
}
