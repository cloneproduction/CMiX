// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using CMiX.Core.Compositing;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using CMiX.Foundation;
using CMiX.Studio.Avalonia.Prefabs;
using CMiX.Studio.Avalonia.Tree.Drop;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.UI.Language;

namespace CMiX.Studio.Avalonia.Tree.Add;

// What the Add panel of an entry shows. The places of the adds come from TreeAddPlaces.
// The headers are in the language of the application. The ids come from the English names.
public sealed class TreeAddCatalogue
{
    private readonly ControlRepository repository;
    private readonly StackRules stackRules;

    public TreeAddCatalogue(ControlRepository repository, StackRules stackRules)
    {
        this.repository = repository;
        this.stackRules = stackRules;
    }

    // The target is an entry of the tree, or the root entry for the root stack.
    public IReadOnlyList<TreeAddGroup> GroupsFor(TreeNode target)
    {
        TreeAdd Entry(Type type, string id, string name, string header, TreeCategory category)
        {
            var places = TreeAddPlaces.For(target, type);
            Action? execute = places.Default is { } place ? () => AddAt(place, type) : null;
            return new TreeAdd(id, header, execute, category, Enabled: execute is not null) { EnglishHeader = name, Type = type, Places = places };
        }

        TreeAdd EntryOfType(Type type, TreeCategory category) =>
            Entry(type, TreeAddIds.ForType(type), AddableTypes.LabelOf(type), AddableTypes.ShownLabelOf(type), category);

        TreeAddGroup Held(TreeCategory category, IReadOnlyList<Type> types)
        {
            var name = TreeCategories.Label(category, 1);
            return new TreeAddGroup("group.add-" + name.ToLowerInvariant(), UiText.Of(name), category, types.Select(type => EntryOfType(type, category)).ToList())
            {
                EnglishHeader = name
            };
        }

        TreeAddGroup ByCategory<TCategory>(TreeCategory kind, Type interfaceType, Func<Type, TCategory> categoryOf)
            where TCategory : struct, Enum
        {
            var name = TreeCategories.Label(kind, 1);
            var categories = CategoryEntries(AddableTypes.ForInterface(interfaceType), categoryOf, kind, type => EntryOfType(type, kind));
            return new TreeAddGroup("group.add-" + name.ToLowerInvariant(), UiText.Of(name), kind, categories) { EnglishHeader = name };
        }

        var content = AddableTypes.ContentTypes.Select(type =>
        {
            var entry = AddableTypes.ContentEntryOf(type);
            return Entry(type, entry.Id, entry.Label, UiText.Of(entry.Label), ContentCategoryOf(type));
        }).ToList();
        content.Add(Existing(target, TreeAddIds.ExistingEntity, "Existing Entity", TreeCategory.Entity, repository.ModelEntities));
        content.Add(Existing(target, TreeAddIds.ExistingCamera, "Existing Camera", TreeCategory.Camera, repository.Cameras));
        content.Add(Existing(target, TreeAddIds.ExistingLight, "Existing Light", TreeCategory.Light, repository.Lights));

        var composable = TreeCategories.Label(TreeCategory.Composable, 1);
        return
        [
            new TreeAddGroup("group.add-composable", UiText.Of(composable), TreeCategory.Composable,
            [
                Entry(typeof(Composition), TreeAddIds.Composition, "Group", UiText.Of("Composable|Group"), TreeCategory.Composable),
                Entry(typeof(Layer), TreeAddIds.Layer, "Scene", UiText.Of("Scene"), TreeCategory.Composable),
            ]) { EnglishHeader = composable, IsBasic = true },
            new TreeAddGroup("group.content", UiText.Of("Content"), TreeCategory.Entity, content) { EnglishHeader = "Content", IsBasic = true },
            ByCategory(TreeCategory.Texture, typeof(ITextureSource), SourceCategoryAttribute.Of),
            ByCategory(TreeCategory.Filter, typeof(ITextureFilter), FilterCategoryAttribute.Of),
            Held(TreeCategory.Modifier, AddableTypes.AllModifiers()),
        ];
    }

    // One entry per category that has a type, in the order of the enum. An entry holds the types of its
    // category. EntryOf gives the entry of one type. The Add panel of the tree and the Add Filter button of a card share it.
    public static IReadOnlyList<TreeAdd> CategoryEntries<TCategory>(IReadOnlyList<Type> types, Func<Type, TCategory> categoryOf, TreeCategory kind, Func<Type, TreeAdd> entryOf)
        where TCategory : struct, Enum
    {
        var prefix = TreeCategories.Label(kind, 1).ToLowerInvariant() + "-";

        TreeAdd CategoryEntry(IGrouping<TCategory, Type> category)
        {
            var name = category.Key.ToString();
            var idName = prefix + name.ToLowerInvariant();
            var group = new TreeAddGroup("group.add-" + idName, UiText.Of(name), kind, category.Select(entryOf).ToList()) { EnglishHeader = name };
            return new TreeAdd(TreeAddIds.ForKindMenu(idName), group.Header, Execute: null, kind, group.Items.Any(item => item.Enabled), group)
            {
                EnglishHeader = name
            };
        }

        return types
            .GroupBy(categoryOf)
            .OrderBy(category => category.Key)
            .Select(CategoryEntry)
            .ToList();
    }

    // Adds a new item of the type at the place. One undo step.
    public void AddAt(TreeAddPlace place, Type type)
    {
        var (list, index) = (place.Place.List, place.Place.Index);
        if (place.IsInNewScene)
            stackRules.AddItemInNewScene(list, type, index);
        else if (IsInStack(place))
            stackRules.AddItem(list, type, index);
        else
            list.AddItemAt(type, index, _ => { });
    }

    private static bool IsInStack(TreeAddPlace place) =>
        place.Owner.Lists.Any(list => ReferenceEquals(list.Manager, place.Place.List) && TreeDropRules.IsStack(list));

    // The items of the project that the nearest scene can take, in one group. Every item of the project is an entry, so every
    // target has the same entries. An item that the scene already holds, or refuses, is greyed. Without a scene every entry is greyed.
    private static TreeAdd Existing(TreeNode target, string id, string name, TreeCategory category, IEnumerable<IControl> items)
    {
        var header = UiText.Of(name);
        var place = TreeAddPlaces.InNearestScene(target, category);
        var entries = items.Select(item => ExistingItem(item, category, place)).ToList();
        var group = new TreeAddGroup("group.add-" + name.ToLowerInvariant().Replace(' ', '-'), header, category, entries) { EnglishHeader = name };
        return new TreeAdd(id, header, Execute: null, category, entries.Any(entry => entry.Enabled), group) { EnglishHeader = name };
    }

    private static TreeAdd ExistingItem(IControl item, TreeCategory category, TreeAddPlace? place)
    {
        var header = ItemNames.Of(item);
        var name = (item as IPrefab)?.Name.Value ?? string.Empty;
        if (place is null || !CanTake(place.Place.List, item))
            return new TreeAdd(TreeAddIds.ForExistingItem(item), header, Execute: null, category, Enabled: false) { EnglishHeader = name, Type = item.GetType() };

        return new TreeAdd(TreeAddIds.ForExistingItem(item), header, () => place.Place.List.AddExistingItem(item), category, Enabled: true)
        {
            EnglishHeader = name,
            Type = item.GetType(),
            Places = new TreeAddPlaces(place, place)
        };
    }

    private static bool CanTake(PrefabManager sceneList, IControl item)
    {
        if (sceneList.ManagerData.Items.Contains(item))
            return false;

        return sceneList.CanAddExistingItem?.Invoke(item) != false;
    }

    private static TreeCategory ContentCategoryOf(Type type) => TreeKinds.OfContent(type).Category;
}
