// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using CMiX.Core.Compositing;
using CMiX.Core.Prefabs;
using CMiX.Foundation;
using CMiX.Studio.Avalonia.Tree.Nodes;

namespace CMiX.Studio.Avalonia.Tree.Drop;

public static class TreeDropText
{
    public static string CannotHold(IControl item, Type ownerType) =>
        $"{Capitalized(WithArticle(ItemName(item)))} cannot go to {WithArticle(OwnerName(ownerType))}";

    public static string CannotTake(TreeList list, TreeNode source) =>
        $"\"{NameOf(list.OwnerItem)}\" cannot take \"{source.Header}\"";

    public static string AlsoHeldBy(IReadOnlyList<Layer> sharing)
    {
        var names = string.Join(" and ", sharing.Select(layer => $"\"{layer.Name.Value}\""));
        return sharing.Count == 1 ? $"Layer {names} also holds it" : $"Layers {names} also hold it";
    }

    public static string SharesWithOtherLayers(IReadOnlyList<IPrefab> blocking) =>
        $"It shares {string.Join(", ", blocking.Select(item => $"\"{item.Name.Value}\""))} with other layers";

    public static string DescribeBlock(TreeNode source, TreeNode target, DropPosition position, IReadOnlyList<IPrefab> blocking)
    {
        var to = Quoted(ReceiverOf(target, position));
        if (source.Item is not Layer)
        {
            var fromStack = Quoted(TreeEntryOrder.StackAbove(source)?.OwnerItem);
            var layers = string.Join(", ", blocking.Select(layer => $"\"{layer.Name.Value}\""));

            return $"Cannot move \"{source.Header}\" to {to}.\n"
                + $"This item is also used by other layers of {fromStack}: {layers}.\n"
                + "An item can belong to one composition only. "
                + "Remove the item from the other layers first, or duplicate it, then move it.";
        }

        var from = Quoted(source.List?.OwnerItem);
        var names = string.Join(", ", blocking.Select(item => item.Name.Value));

        return $"Cannot move \"{source.Header}\" to {to}.\n"
            + $"This layer shares items with other layers of {from}: {names}.\n"
            + "An item can belong to one composition only. "
            + "Remove the item from the other layers first, or duplicate it, then move the layer.";
    }

    // The item that gets the drop: the target for a drop inside, else the owner of the list of the target.
    private static IControl? ReceiverOf(TreeNode target, DropPosition position)
    {
        if (position == DropPosition.Inside)
            return target.Item ?? target.SourceOf;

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

    // TranslateModifier is Translate.
    private static string ItemName(IControl item)
    {
        var name = item.GetType().Name;
        foreach (var suffix in new[] { "Modifier", "Filter" })
            if (name.Length > suffix.Length && name.EndsWith(suffix, StringComparison.Ordinal))
                return name[..^suffix.Length];

        return name;
    }

    // LightEntity is light entity.
    private static string OwnerName(Type type) =>
        string.Concat(type.Name.Select((letter, index) => index > 0 && char.IsUpper(letter) ? " " + char.ToLowerInvariant(letter) : char.ToLowerInvariant(letter).ToString()));

    private static string WithArticle(string name) =>
        (name.Length > 0 && "aeiouAEIOU".Contains(name[0]) ? "an " : "a ") + name;

    private static string Capitalized(string text) =>
        text.Length > 0 ? char.ToUpperInvariant(text[0]) + text[1..] : text;
}
