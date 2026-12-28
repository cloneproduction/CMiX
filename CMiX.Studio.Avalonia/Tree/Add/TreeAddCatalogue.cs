// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using CMiX.Core.Compositing;
using CMiX.Core.Entities;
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

// What the Add panel of an entry shows. The adds come from the lists of the entry (TreeList).
// The headers are in the language of the application. The ids come from the English names.
public sealed class TreeAddCatalogue
{
    private static readonly Type[] ContentTypes = [typeof(Entity), typeof(FullscreenQuad), typeof(TextEntity), typeof(Camera), typeof(LightEntity)];
    private static readonly Type[] EntityTypes = [typeof(Entity), typeof(FullscreenQuad), typeof(TextEntity)];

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
        var lists = target.Lists;
        var available = AvailableFor(lists);

        TreeAdd Entry(string id, string name, string header, TreeCategory category) =>
            available.TryGetValue(id, out var add)
                ? add with { Header = header, EnglishHeader = name, Category = category }
                : new TreeAdd(id, header, Execute: null, Category: category, Enabled: false) { EnglishHeader = name };

        TreeAdd EntryOfType(Type type, TreeCategory category) =>
            Entry(TreeAddIds.ForType(type), AddableTypes.LabelOf(type), AddableTypes.ShownLabelOf(type), category);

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

        var content = ContentTypes.Select(type =>
        {
            var entry = AddableTypes.ContentEntryOf(type);
            return Entry(entry.Id, entry.Label, UiText.Of(entry.Label), ContentCategoryOf(type));
        }).ToList();
        content.Add(Existing(TreeAddIds.ExistingEntity, "Existing Entity", UiText.Of("Existing Entity"), TreeCategory.Entity, SceneListOf(lists, TreeCategory.Entity), repository.ModelEntities));
        content.Add(Existing(TreeAddIds.ExistingCamera, "Existing Camera", UiText.Of("Existing Camera"), TreeCategory.Camera, SceneListOf(lists, TreeCategory.Camera), repository.Cameras));
        content.Add(Existing(TreeAddIds.ExistingLight, "Existing Light", UiText.Of("Existing Light"), TreeCategory.Light, SceneListOf(lists, TreeCategory.Light), repository.Lights));

        var composable = TreeCategories.Label(TreeCategory.Composable, 1);
        return
        [
            new TreeAddGroup("group.add-composable", UiText.Of(composable), TreeCategory.Composable,
            [
                Entry(TreeAddIds.Composition, "Group", UiText.Of("Composable|Group"), TreeCategory.Composable),
                Entry(TreeAddIds.Layer, "Scene", UiText.Of("Scene"), TreeCategory.Composable),
            ]) { EnglishHeader = composable },
            new TreeAddGroup("group.content", UiText.Of("Content"), TreeCategory.Entity, content) { EnglishHeader = "Content" },
            ByCategory(TreeCategory.Texture, typeof(ITextureSource), SourceCategoryAttribute.Of),
            ByCategory(TreeCategory.Filter, typeof(ITextureFilter), FilterCategoryAttribute.Of),
            Held(TreeCategory.Modifier, AddableTypes.AllModifiers()),
        ];
    }

    // One entry per category that has a type, in the order of the enum. An entry is a sub header with the types of its
    // category under it. EntryOf gives the entry of one type. The Add panel of the tree and the Add Filter button of a card share it.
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

    private Dictionary<string, TreeAdd> AvailableFor(IReadOnlyList<TreeList> lists)
    {
        var available = new Dictionary<string, TreeAdd>();
        foreach (var add in lists.SelectMany(AddsOf))
            available.TryAdd(add.Id, add);

        return available;
    }

    // A stack takes groups, scenes, textures and filters. A content goes into a new scene of the stack.
    private IEnumerable<TreeAdd> AddsOf(TreeList list)
    {
        var manager = list.Manager;
        int EndOfList() => manager.ManagerData.Items.Count;

        if (TreeDropRules.IsStack(list))
            return
            [
                Add(TreeAddIds.Composition, () => stackRules.AddItem(manager, typeof(Composition), EndOfList())),
                Add(TreeAddIds.Layer, () => stackRules.AddItem(manager, typeof(Layer), EndOfList())),
                .. TypeAdds(AddableTypes.ForInterface(typeof(ITextureSource)), type => () => stackRules.AddItem(manager, type, EndOfList())),
                .. TypeAdds(AddableTypes.ForInterface(typeof(ITextureFilter)), type => () => stackRules.AddItem(manager, type, EndOfList())),
                .. ContentTypes.Select(type => Add(AddableTypes.ContentEntryOf(type).Id, () => stackRules.AddItemInNewScene(manager, type, EndOfList()))),
            ];

        // The inspector adds the texture of an input.
        if (list.Group is TextureInputsGroup)
            return [];

        Func<Type, Action> addTo = type => () => manager.AddItem(type);
        return list.Category switch
        {
            TreeCategory.Entity => EntityTypes.Select(type => Add(AddableTypes.ContentEntryOf(type).Id, addTo(type))),
            TreeCategory.Camera => [Add(TreeAddIds.Camera, addTo(typeof(Camera)))],
            TreeCategory.Light => [Add(TreeAddIds.Light, addTo(typeof(LightEntity)))],
            TreeCategory.Texture => TypeAdds(AddableTypes.ForInterface(typeof(ITextureSource)), addTo),
            TreeCategory.Filter => TypeAdds(AddableTypes.ForInterface(typeof(ITextureFilter)), addTo),
            TreeCategory.Modifier => TypeAdds(AddableTypes.ForOwner(list.OwnerItem.GetType()), addTo),
            _ => [],
        };
    }

    // GroupsFor gives the header and the kind.
    private static TreeAdd Add(string id, Action execute) => new(id, string.Empty, execute, Category: null, Enabled: true);

    private static IEnumerable<TreeAdd> TypeAdds(IEnumerable<Type> types, Func<Type, Action> executeOf) =>
        types.Select(type => Add(TreeAddIds.ForType(type), executeOf(type)));

    // The entities, the cameras or the lights of a scene. Null when the target is not a scene.
    private static PrefabManager? SceneListOf(IReadOnlyList<TreeList> lists, TreeCategory category) =>
        lists.FirstOrDefault(list => list.OwnerItem is Layer && list.Category == category)?.Manager;

    // The items of the project that the scene can take, under one sub header. Every item of the project is an entry, so every
    // target has the same entries. An item that the scene already holds, or refuses, is greyed. Without a scene every entry is greyed.
    private static TreeAdd Existing(string id, string name, string header, TreeCategory category, PrefabManager? sceneList, IEnumerable<IControl> items)
    {
        var entries = items.Select(item => ExistingItem(item, category, sceneList)).ToList();
        var group = new TreeAddGroup("group.add-" + name.ToLowerInvariant().Replace(' ', '-'), header, category, entries) { EnglishHeader = name };
        return new TreeAdd(id, header, Execute: null, category, entries.Any(entry => entry.Enabled), group) { EnglishHeader = name };
    }

    private static TreeAdd ExistingItem(IControl item, TreeCategory category, PrefabManager? sceneList)
    {
        var header = ItemNames.Of(item);
        var name = (item as IPrefab)?.Name.Value ?? string.Empty;
        if (sceneList is null || !CanTake(sceneList, item))
            return new TreeAdd(TreeAddIds.ForExistingItem(item), header, Execute: null, category, Enabled: false) { EnglishHeader = name };

        return new TreeAdd(TreeAddIds.ForExistingItem(item), header, () => sceneList.AddExistingItem(item), category, Enabled: true) { EnglishHeader = name };
    }

    private static bool CanTake(PrefabManager sceneList, IControl item)
    {
        if (sceneList.ManagerData.Items.Contains(item))
            return false;

        return sceneList.CanAddExistingItem?.Invoke(item) != false;
    }

    private static TreeCategory ContentCategoryOf(Type type) => TreeKinds.OfContent(type).Category;
}
