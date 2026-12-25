// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Entities;
using CMiX.Core.Modulation;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using CMiX.Studio.Avalonia.Tree.Kinds;
using Xunit;
using Camera = CMiX.Core.Rendering.Cameras.Camera;
using LightEntity = CMiX.Core.Rendering.Lights.LightEntity;

namespace CMiX.Studio.Avalonia.Tests.Support;

// Every item type that a card shows, and the list of a scene that holds it.
internal static class CardItems
{
    // A type that no list of the project can hold fails in ListOf.
    public static IEnumerable<Type> Types() =>
        typeof(IModulatable).Assembly.GetTypes()
            .Where(type => type.IsClass && !type.IsAbstract)
            .Where(type => IsFilter(type) || IsSource(type) || typeof(IModulatable).IsAssignableFrom(type))
            .OrderBy(type => type.FullName, StringComparer.Ordinal);

    public static bool IsFilter(Type type) => typeof(ITextureFilter).IsAssignableFrom(type);

    public static bool IsSource(Type type) => typeof(ITextureSource).IsAssignableFrom(type);

    // The list of the project that holds an item of this type.
    public static PrefabManager ListOf(TreeFixtures.Scene scene, Type type)
    {
        if (IsSource(type))
            return scene.Composition.LayerManager;

        if (IsFilter(type))
            return scene.Layer.TextureModifierManager;

        if (ListRules.CanHold(scene.Layer.GetType(), type))
            return scene.Layer.ModifierManager;

        if (ListRules.CanHold(typeof(Entity), type))
            return ModifiersOfNew(scene.Layer.ModelEntityManager, typeof(Entity));

        if (ListRules.CanHold(typeof(TextEntity), type))
            return ModifiersOfNew(scene.Layer.ModelEntityManager, typeof(TextEntity));

        if (ListRules.CanHold(typeof(Camera), type))
            return ModifiersOfNew(scene.Layer.CameraManager, typeof(Camera));

        Assert.True(ListRules.CanHold(typeof(LightEntity), type), $"{type.Name}: no owner can hold this modifier.");
        return ModifiersOfNew(scene.Layer.LightManager, typeof(LightEntity));
    }

    private static PrefabManager ModifiersOfNew(PrefabManager owners, Type ownerType)
    {
        owners.AddItem(ownerType);
        return ((IModifiable)owners.ManagerData.Items[^1]).ModifierManager;
    }
}
