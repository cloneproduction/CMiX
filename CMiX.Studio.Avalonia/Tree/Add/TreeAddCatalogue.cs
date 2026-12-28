// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using CMiX.Core.Compositing;
using CMiX.Core.Entities;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Rendering.Cameras;
using CMiX.Core.Rendering.Lights;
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
            return new TreeAdd(id, header, execute, category, Enabled: execute is not null)
            {
                EnglishHeader = name,
                Type = type,
                Places = places,
                Owners = TreeAddPlaces.OwnersOf(type)
            };
        }

        TreeAdd EntryOfType(Type type, TreeCategory category) =>
            Entry(type, TreeAddIds.ForType(type), AddableTypes.LabelOf(type), AddableTypes.ShownLabelOf(type), category);

        TreeAddGroup Held(TreeCategory kind, IReadOnlyList<Type> types) =>
            GroupOfKind(kind, EntriesOf(kind, types, type => EntryOfType(type, kind)));

        var content = AddableTypes.ContentTypes.Select(type =>
        {
            var entry = AddableTypes.ContentEntryOf(type);
            return Entry(type, entry.Id, entry.Label, UiText.Of(entry.Label), ContentCategoryOf(type));
        }).ToList();
        var scenes = ScenesOfItems();
        content.Add(Existing(target, TreeAddIds.ExistingEntity, "Existing Entity", typeof(Entity), repository.ModelEntities, scenes));
        content.Add(Existing(target, TreeAddIds.ExistingCamera, "Existing Camera", typeof(Camera), repository.Cameras, scenes));
        content.Add(Existing(target, TreeAddIds.ExistingLight, "Existing Light", typeof(LightEntity), repository.Lights, scenes));

        var composable = TreeCategories.Label(TreeCategory.Composable, 1);
        return
        [
            new TreeAddGroup("group.add-composable", UiText.Of(composable), TreeCategory.Composable,
            [
                Entry(typeof(Composition), TreeAddIds.Composition, "Group", UiText.Of("Composable|Group"), TreeCategory.Composable),
                Entry(typeof(Layer), TreeAddIds.Layer, "Scene", UiText.Of("Scene"), TreeCategory.Composable),
            ]) { EnglishHeader = composable, IsBasic = true },
            new TreeAddGroup("group.content", UiText.Of("Content"), TreeCategory.Entity, content) { EnglishHeader = "Content", IsBasic = true },
            Held(TreeCategory.Texture, AddableTypes.ForInterface(typeof(ITextureSource))),
            Held(TreeCategory.Filter, AddableTypes.ForInterface(typeof(ITextureFilter))),
            Held(TreeCategory.Modifier, AddableTypes.AllModifiers()),
        ];
    }

    // The types that an Add button of a list offers. A pick runs the add with the type. Types of no kind have no header.
    public static TreeAddGroup GroupOf(IReadOnlyList<Type> types, Action<Type> add)
    {
        var kinds = types.Select(TreeCategories.OfType).Distinct().ToList();
        var kind = kinds.Count == 1 ? kinds[0] : null;

        TreeAdd EntryOf(Type type) =>
            new(TreeAddIds.ForType(type), AddableTypes.ShownLabelOf(type), () => add(type), kind, Enabled: true)
            {
                EnglishHeader = AddableTypes.LabelOf(type),
                Type = type
            };

        if (kind is { } known)
            return GroupOfKind(known, EntriesOf(known, types, EntryOf));

        return new TreeAddGroup("group.add", string.Empty, null, types.Select(EntryOf).ToList());
    }

    private static TreeAddGroup GroupOfKind(TreeCategory kind, IReadOnlyList<TreeAdd> entries)
    {
        var name = TreeCategories.Label(kind, 1);
        return new TreeAddGroup("group.add-" + name.ToLowerInvariant(), UiText.Of(name), kind, entries) { EnglishHeader = name };
    }

    // The textures, the filters and the modulators have categories. The other kinds have one entry per type.
    private static IReadOnlyList<TreeAdd> EntriesOf(TreeCategory kind, IReadOnlyList<Type> types, Func<Type, TreeAdd> entryOf) => kind switch
    {
        TreeCategory.Texture => CategoryEntries(types, SourceCategoryAttribute.Of, kind, entryOf),
        TreeCategory.Filter => CategoryEntries(types, FilterCategoryAttribute.Of, kind, entryOf),
        TreeCategory.Modulator => CategoryEntries(types, ModulatorCategoryAttribute.Of, kind, entryOf),
        _ => types.Select(entryOf).ToList()
    };

    // One entry per category that has a type, in the order of the enum. An entry holds the types of its category.
    private static IReadOnlyList<TreeAdd> CategoryEntries<TCategory>(IReadOnlyList<Type> types, Func<Type, TCategory> categoryOf, TreeCategory kind, Func<Type, TreeAdd> entryOf)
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

    // The places of one entry from the target. Every row can change while a menu is open, so the line of the menu reads them again.
    public static TreeAddPlaces PlacesOf(TreeAdd add, TreeNode target)
    {
        if (add.Type is not { } type || add.Group is not null)
            return TreeAddPlaces.None;

        if (!add.IsExistingItem)
            return TreeAddPlaces.For(target, type);

        var place = TreeAddPlaces.InNearestScene(target, ContentCategoryOf(type));
        return new TreeAddPlaces(place, place);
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

    // One entry that holds the items of the project that the nearest scene can take. An item that the scene holds or refuses is not in it.
    // The entry has a place when a scene is near and the project has an item of the kind.
    private static TreeAdd Existing(TreeNode target, string id, string name, Type type, IEnumerable<IControl> items, IReadOnlyDictionary<IControl, Layer> scenes)
    {
        var header = UiText.Of(name);
        var category = ContentCategoryOf(type);
        var place = TreeAddPlaces.InNearestScene(target, category);
        var existing = items.ToList();
        var group = new TreeAddGroup("group.add-" + name.ToLowerInvariant().Replace(' ', '-'), header, category, ExistingItems(existing, category, place, scenes))
        {
            EnglishHeader = name,
            EmptyText = UiText.Of("The scene already holds all of them")
        };

        return new TreeAdd(id, header, Execute: null, category, Enabled: place is not null && existing.Count > 0, group)
        {
            EnglishHeader = name,
            Type = type,
            Owners = OwnersOfExisting(existing)
        };
    }

    // With no item in the project, a scene does not help.
    private static IReadOnlyList<TreeKind> OwnersOfExisting(IReadOnlyList<IControl> items)
    {
        if (items.Count == 0)
            return [];

        return TreeKinds.All.Where(kind => kind.Type == typeof(Layer)).ToList();
    }

    private static IReadOnlyList<TreeAdd> ExistingItems(IReadOnlyList<IControl> items, TreeCategory category, TreeAddPlace? place, IReadOnlyDictionary<IControl, Layer> scenes)
    {
        if (place is null)
            return [];

        return items
            .Where(item => CanTake(place.Place.List, item))
            .Select(item => ExistingItem(item, category, place, scenes.GetValueOrDefault(item)))
            .ToList();
    }

    private static TreeAdd ExistingItem(IControl item, TreeCategory category, TreeAddPlace place, Layer? scene) =>
        new(TreeAddIds.ForExistingItem(item), ItemNames.Of(item), () => place.Place.List.AddExistingItem(item), category, Enabled: true)
        {
            EnglishHeader = (item as IPrefab)?.Name.Value ?? string.Empty,
            Type = item.GetType(),
            IsExistingItem = true,
            Scene = scene,
            Places = new TreeAddPlaces(place, place)
        };

    // The first scene of the project that holds each entity, camera and light.
    private Dictionary<IControl, Layer> ScenesOfItems()
    {
        var scenes = new Dictionary<IControl, Layer>();
        foreach (var scene in repository.Layers)
        {
            foreach (var list in new[] { scene.ModelEntityManager, scene.CameraManager, scene.LightManager })
            {
                foreach (var item in list.ManagerData.Items)
                    scenes.TryAdd(item, scene);
            }
        }

        return scenes;
    }

    private static bool CanTake(PrefabManager sceneList, IControl item)
    {
        if (sceneList.ManagerData.Items.Contains(item))
            return false;

        return sceneList.CanAddExistingItem?.Invoke(item) != false;
    }

    private static TreeCategory ContentCategoryOf(Type type) => TreeKinds.OfContent(type).Category;
}
