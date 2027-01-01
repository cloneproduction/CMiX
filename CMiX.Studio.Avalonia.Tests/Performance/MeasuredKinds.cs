// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Entities;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Rendering.Cameras;
using CMiX.Core.Rendering.Lights;
using CMiX.Core.Texturing;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using CMiX.Foundation;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Performance;

// Adds one item of each kind to a composition. The kinds come from the code, so a new kind is measured with no edit here.
internal sealed class MeasuredKinds
{
    private readonly List<MeasuredKind> kinds = [];
    private readonly Composition composition;
    private readonly Layer layer;

    private MeasuredKinds(Composition composition)
    {
        this.composition = composition;
        layer = (Layer)Add(composition.LayerManager, typeof(Layer));
    }

    public static IReadOnlyList<MeasuredKind> AddTo(Composition composition)
    {
        var measured = new MeasuredKinds(composition);
        measured.AddScene();
        measured.AddFilters();
        measured.AddTextures();
        measured.AddModifiers();
        measured.AddModulators();
        measured.AssertHoldsEveryKind();
        return measured.kinds;
    }

    public static List<Type> TypesOf<T>() => typeof(Item).Assembly.GetTypes()
        .Where(type => type is { IsClass: true, IsAbstract: false, ContainsGenericParameters: false } && typeof(T).IsAssignableFrom(type))
        .ToList();

    public static IControl Add(PrefabManager list, Type type)
    {
        IControl added = null!;
        list.Edits.AddItem(type, item => added = item);
        return added;
    }

    private void Add(string name, IControl item) => kinds.Add(new MeasuredKind(name, item));

    private void AddScene()
    {
        Add(nameof(Composition), composition);
        // A layer shows a card for each of its filters. This one has the 3 filters of the fake project.
        Add(nameof(Layer), MeasuredScreen.LayersOf(composition)[0]);
        foreach (var type in TypesOf<IModelEntity>())
            Add(type.Name, Add(layer.ModelEntityManager, type));
        Add(nameof(Camera), Add(layer.CameraManager, typeof(Camera)));
        Add(nameof(LightEntity), Add(layer.LightManager, typeof(LightEntity)));
    }

    private void AddFilters()
    {
        foreach (var type in TypesOf<ITextureFilter>())
            Add(type.Name, Add(layer.TextureModifierManager, type));
    }

    // A texture in a stack also shows the alpha and the blend, so one of them is there too.
    private void AddTextures()
    {
        var entity = (Entity)Add(layer.ModelEntityManager, typeof(Entity));
        foreach (var type in TypesOf<ITextureSource>())
            Add(type.Name, Add(entity.Texture.DiffuseTexture.TextureManager, type));
        Add($"{nameof(CheckerBoard)} in a stack", Add(composition.LayerManager, typeof(CheckerBoard)));
        Add($"{nameof(Entity)} with {entity.Texture.DiffuseTexture.TextureManager.ManagerData.Items.Count} textures", entity);
    }

    // A modifier goes to the first owner that accepts it. The owners are not the measured items, so those stay empty.
    private void AddModifiers()
    {
        var owners = Add(composition.LayerManager, typeof(Layer));
        List<IControl> holders =
        [
            Add(((Layer)owners).ModelEntityManager, typeof(Entity)),
            Add(((Layer)owners).ModelEntityManager, typeof(TextEntity)),
            Add(((Layer)owners).CameraManager, typeof(Camera)),
            Add(((Layer)owners).LightManager, typeof(LightEntity)),
            owners,
        ];

        foreach (var type in TypesOf<IModifier>().Except(TypesOf<ITextureFilter>()))
        {
            var owner = holders.First(holder => ListRules.CanHold(holder.GetType(), type));
            Add(type.Name, Add(((IModifiable)owner).ModifierManager, type));
        }
    }

    // Each modulator has a filter of its own, so the inspector shows one card.
    private void AddModulators()
    {
        foreach (var type in TypesOf<IModulator>())
        {
            var filter = (Mosaic)Add(layer.TextureModifierManager, typeof(Mosaic));
            var modulator = (IModulator)Add(filter.ModulatorManager, type);
            kinds.Add(new MeasuredKind($"{nameof(Mosaic)} with {type.Name}", filter) { Modulator = modulator });
        }
    }

    private void AssertHoldsEveryKind()
    {
        var missing = TypesOf<Item>().Except(kinds.Select(kind => kind.Type)).Except([typeof(Project)]).Select(type => type.Name).ToList();
        Assert.True(missing.Count == 0, "These kinds are not measured: " + string.Join(", ", missing));
    }
}
