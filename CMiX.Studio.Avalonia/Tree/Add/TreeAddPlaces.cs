// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using CMiX.Core.Compositing;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using CMiX.Studio.Avalonia.Tree.Drop;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.Studio.Avalonia.Tree.Nodes;

namespace CMiX.Studio.Avalonia.Tree.Add;

// The two places of a new item. Other is the place with Shift: it is the default place when there is no second one.
// Both are null when no row from the target up to the root takes the type.
public sealed record TreeAddPlaces(TreeAddPlace? Default, TreeAddPlace? Other)
{
    public static readonly TreeAddPlaces None = new(null, null);

    // The target is a row of the tree, or the root row when nothing is selected.
    public static TreeAddPlaces For(TreeNode target, Type type)
    {
        var places = PlacesFrom(target, type);
        return new TreeAddPlaces(places.FirstOrDefault(), OtherOf(places, target));
    }

    // The end of the entities, the cameras or the lights of the nearest scene. Null when the target is not in a scene.
    public static TreeAddPlace? InNearestScene(TreeNode target, TreeCategory category)
    {
        var scene = RowsUpFrom(target).FirstOrDefault(row => row.Item is Layer);
        if (scene?.Lists.FirstOrDefault(list => list.Category == category) is not { } list)
            return null;

        return new TreeAddPlace(new ListPlace(list.Manager, CountOf(list)), scene, Role: null, IsInNewScene: false);
    }

    // The kinds of rows that take a modifier. A modifier never goes to a parent. Every other type goes to a parent, so it gives none.
    public static IReadOnlyList<TreeKind> OwnersOf(Type type) =>
        TreeKinds.All.Where(kind => AddableTypes.ForOwner(kind.Type).Contains(type)).ToList();

    // The types that a list of the tree takes from an add. A stack takes a content in a new scene.
    // The inspector adds the mask and the maps of an entity.
    public static IEnumerable<Type> TypesOf(TreeList list)
    {
        if (TreeDropRules.IsStack(list))
            return
            [
                typeof(Composition),
                typeof(Layer),
                .. AddableTypes.ForInterface(typeof(ITextureSource)),
                .. AddableTypes.ForInterface(typeof(ITextureFilter)),
                .. AddableTypes.ContentTypes,
            ];

        return list.Group switch
        {
            EntitiesGroup => AddableTypes.EntityTypes,
            CamerasGroup => AddableTypes.CameraTypes,
            LightsGroup => AddableTypes.LightTypes,
            TexturesGroup => AddableTypes.ForInterface(typeof(ITextureSource)),
            TextureInputsGroup when list.OwnerItem is ITextureFilter => AddableTypes.ForInterface(typeof(ITextureSource)),
            FiltersGroup => AddableTypes.ForInterface(typeof(ITextureFilter)),
            ModifiersGroup => AddableTypes.ForOwner(list.OwnerItem.GetType()),
            _ => [],
        };
    }

    // From the target up to the root. A list gives one place only, the first one. A full input comes last.
    private static IReadOnlyList<TreeAddPlace> PlacesFrom(TreeNode target, Type type)
    {
        // A modifier never goes to a parent.
        var rows = AddableTypes.AllModifiers().Contains(type) ? [target] : RowsUpFrom(target);

        return rows
            .SelectMany(row => PlacesAt(row, target, type))
            .DistinctBy(place => place.Place.List)
            .OrderBy(IsFullInput)
            .ToList();
    }

    private static IEnumerable<TreeAddPlace> PlacesAt(TreeNode row, TreeNode target, Type type)
    {
        var inside = row.Lists.Where(list => Takes(list, type)).Select(list => Inside(row, list, type));
        if (NextTo(row, type) is not { } nextTo)
            return inside;

        // A filter goes above the selected texture of a stack, not into it.
        if (ReferenceEquals(row, target) && row.IsInStack && row.Item is ITextureSource && typeof(ITextureFilter).IsAssignableFrom(type))
            return inside.Prepend(nextTo);

        return inside.Append(nextTo);
    }

    private static TreeAddPlace Inside(TreeNode row, TreeList list, Type type) =>
        PlaceIn(row, list, TreeDropRules.IsStack(list) ? 0 : CountOf(list), type);

    private static TreeAddPlace? NextTo(TreeNode row, Type type)
    {
        if (row.Parent is not { } owner || row.List is not { } list || !Takes(list, type))
            return null;

        // Above the row in a stack, below it in every other list.
        return PlaceIn(owner, list, TreeDropRules.IsStack(list) ? row.IndexInOwner : row.IndexInOwner + 1, type);
    }

    private static TreeAddPlace PlaceIn(TreeNode owner, TreeList list, int index, Type type) =>
        new(new ListPlace(list.Manager, index),
            owner,
            (list.Group as TextureInputsGroup)?.Role,
            TreeDropRules.IsStack(list) && AddableTypes.ContentTypes.Contains(type));

    private static TreeAddPlace? OtherOf(IReadOnlyList<TreeAddPlace> places, TreeNode target)
    {
        if (places.Count < 2)
            return places.FirstOrDefault();

        if (IsInside(places[0], target))
            return places.FirstOrDefault(place => !IsInside(place, target)) ?? places[0];

        return places.FirstOrDefault(place => IsInside(place, target)) ?? places[1];
    }

    private static bool IsInside(TreeAddPlace place, TreeNode target) => ReferenceEquals(place.Owner, target);

    private static bool IsFullInput(TreeAddPlace place) => place.Role is not null && place.Place.List.ManagerData.Items.Count > 0;

    private static bool Takes(TreeList list, Type type) => TypesOf(list).Contains(type);

    private static int CountOf(TreeList list) => list.Manager.ManagerData.Items.Count;

    // The row, then its parents. The root is the last one.
    private static IEnumerable<TreeNode> RowsUpFrom(TreeNode row)
    {
        for (var current = row; current is not null; current = current.Parent)
            yield return current;
    }
}
