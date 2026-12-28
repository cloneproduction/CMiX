// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CMiX.Core.Entities;
using CMiX.Core.Factories;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Rendering.Cameras;
using CMiX.Core.Rendering.Lights;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.UI.Controls.Pickers;
using CMiX.UI.Language;

namespace CMiX.Studio.Avalonia.Tree.Add;

public static class AddableTypes
{
    public static readonly IReadOnlyList<Type> EntityTypes = [typeof(Entity), typeof(FullscreenQuad), typeof(TextEntity)];
    public static readonly IReadOnlyList<Type> CameraTypes = [typeof(Camera)];
    public static readonly IReadOnlyList<Type> LightTypes = [typeof(LightEntity)];

    // What a scene holds, in the order of the menu.
    public static readonly IReadOnlyList<Type> ContentTypes = [.. EntityTypes, .. CameraTypes, .. LightTypes];

    private static readonly Dictionary<Type, IReadOnlyList<Type>> cache = [];

    public static IReadOnlyList<Type> ForOwner(Type ownerType) =>
        Cached(ownerType, () => typeof(ModifierPanelAttribute).Assembly
            .GetTypes()
            .Concat(ownerType.Assembly.GetTypes())
            .Distinct()
            .Where(IsAddable)
            .Where(type => type.IsDefined(typeof(ModifierPanelAttribute), true) && ListRules.CanHold(ownerType, type)));

    public static IReadOnlyList<Type> AllModifiers() =>
        Cached(typeof(ModifierPanelAttribute), () => typeof(ModifierPanelAttribute).Assembly
            .GetTypes()
            .Where(IsAddable)
            .Where(type => type.IsDefined(typeof(ModifierPanelAttribute), true)));

    public static IReadOnlyList<Type> ForInterface(Type interfaceType) =>
        Cached(interfaceType, () => interfaceType.Assembly
            .GetTypes()
            .Where(IsAddable)
            .Where(interfaceType.IsAssignableFrom));

    // The modulators, the texture filters and the texture sources give one group for each category, in the order of their
    // category enum. Other types give one group with no header.
    // The value of an entry is its type. The entries keep the order of the types, which is the order of the English names.
    public static IReadOnlyList<PickerGroup> GroupsOf(IReadOnlyList<Type> types)
    {
        if (types.Count == 0)
            return [GroupOf(string.Empty, types, null)];

        if (types.All(typeof(IModulator).IsAssignableFrom))
            return GroupsByCategory(types, ModulatorCategoryAttribute.Of, TreeCategory.Modulator);

        if (types.All(typeof(ITextureFilter).IsAssignableFrom))
            return GroupsByCategory(types, FilterCategoryAttribute.Of, TreeCategory.Filter);

        if (types.All(typeof(ITextureSource).IsAssignableFrom))
            return GroupsByCategory(types, SourceCategoryAttribute.Of, TreeCategory.Texture);

        return [GroupOf(string.Empty, types, null)];
    }

    private static IReadOnlyList<PickerGroup> GroupsByCategory<TCategory>(IEnumerable<Type> types, Func<Type, TCategory> categoryOf, TreeCategory kind)
        where TCategory : struct, Enum =>
        types
            .GroupBy(categoryOf)
            .OrderBy(group => group.Key)
            .Select(group => GroupOf(group.Key.ToString(), group, kind))
            .ToList();

    private static PickerGroup GroupOf(string header, IEnumerable<Type> types, TreeCategory? kind)
    {
        var shownHeader = UiText.Of(header);

        PickerItem ItemOf(Type type) =>
            new(ShownLabelOf(type), type) { EnglishText = LabelOf(type), Path = AddSearchPath.Of(shownHeader, header) };

        return new(shownHeader, types.Select(ItemOf).ToList(), kind);
    }

    private static readonly string[] Suffixes = ["Modifier", "Modulator"];

    // A modifier or a modulator drops the word Modifier or Modulator: TranslateModifier gives Translate.
    public static string LabelOf(Type type)
    {
        if (TypeDisplayName.LabelOf(type) is { } label)
            return label;

        if (!IsModifierOrModulator(type))
            return TypeDisplayName.Of(type);

        var name = type.Name;
        foreach (var suffix in Suffixes)
        {
            if (name.Length > suffix.Length && name.EndsWith(suffix, StringComparison.Ordinal))
            {
                name = name[..^suffix.Length];
                break;
            }
        }

        return TypeDisplayName.PascalCaseToDisplay(name);
    }

    // The key of the shown label. The kind of the type is the context: Modulator|Step is not Step, the size of a step.
    public static string TextKeyOf(Type type)
    {
        if (TreeCategories.OfType(type) is { } category)
            return TreeCategories.Label(category, 1) + "|" + LabelOf(type);

        return LabelOf(type);
    }

    // LabelOf in the language of the application.
    public static string ShownLabelOf(Type type) => UiText.Of(TextKeyOf(type));

    public static AddEntry ContentEntryOf(Type type)
    {
        var kind = TreeKinds.OfContent(type);
        return new AddEntry(kind.AddId, kind.Label);
    }

    private static bool IsModifierOrModulator(Type type) =>
        typeof(IModifier).IsAssignableFrom(type)
        || typeof(IModulator).IsAssignableFrom(type)
        || type.IsDefined(typeof(ModifierPanelAttribute), true);

    private static bool IsAddable(Type type) =>
        !type.IsAbstract && !type.IsInterface && type.GetCustomAttribute<HiddenInMenuAttribute>() is null;

    private static IReadOnlyList<Type> Cached(Type key, Func<IEnumerable<Type>> discover)
    {
        lock (cache)
        {
            if (!cache.TryGetValue(key, out var types))
                cache[key] = types = discover().OrderBy(LabelOf).ToList();

            return types;
        }
    }
}
