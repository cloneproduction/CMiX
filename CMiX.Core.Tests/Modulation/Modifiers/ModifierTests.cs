// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using CMiX.Core.Compositing;
using CMiX.Core.Entities;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Persistence;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Rendering.Cameras;
using CMiX.Core.Rendering.Lights;
using CMiX.Core.Tests.Support;
using CMiX.Foundation;
using CMiX.Foundation.Undo;
using Microsoft.Extensions.DependencyInjection;
using VL.Serialization.MessagePack;
using Xunit;

namespace CMiX.Core.Tests.Modulation.Modifiers;

// Every modifier that a panel offers. A new modifier is found by reflection and needs a row in the owner table.
public class ModifierTests
{
    public static IEnumerable<object[]> AddableModifierTypes() =>
        AddableTypes().Select(t => new object[] { t });

    public static IEnumerable<object[]> ModulatedModifierTypes() =>
        ModulatedTypes().Select(t => new object[] { t });

    public static IEnumerable<object[]> ModifierTypesWithTwoValues() =>
        ModulatedTypes().Where(t => Create(t).Bindables.Count >= 2).Select(t => new object[] { t });

    public static IEnumerable<object[]> ModifierTypesWithAValue() =>
        ModulatedTypes().Where(t => Create(t).Bindables.Count >= 1).Select(t => new object[] { t });

    public static IEnumerable<object[]> SpreadModifierTypes() =>
        AddableTypes()
            .Where(t => typeof(SpreadModifier).IsAssignableFrom(t))
            .Select(t => new object[] { t });

    public static TheoryData<Type> TransformModifierTypes =>
    [
        typeof(ColorModifier),
        typeof(RotationModifier),
        typeof(ScaleModifier),
        typeof(TexCoordModifier),
        typeof(TransformSRTModifier),
        typeof(TranslateModifier),
    ];

    public static TheoryData<Type, Type[]> Owners => new TheoryData<Type, Type[]>
    {
        { typeof(AlphaModifier), new[] { typeof(IComposable) } },
        { typeof(BillboardModifier), new[] { typeof(Entity) } },
        { typeof(CharWriterModifier), new[] { typeof(TextEntity) } },
        { typeof(CircularSpreadModifier), new[] { typeof(Entity), typeof(LightEntity) } },
        { typeof(ColorModifier), new[] { typeof(Entity), typeof(LightEntity) } },
        { typeof(ColorPaletteModifier), new[] { typeof(Entity), typeof(LightEntity) } },
        { typeof(ComposableVisibilityModifier), new[] { typeof(IComposable) } },
        { typeof(FlipModifier), new[] { typeof(Entity) } },
        { typeof(GridModifier), new[] { typeof(Entity), typeof(LightEntity) } },
        { typeof(LinearModifier), new[] { typeof(Entity) } },
        { typeof(OrbitModifier), new[] { typeof(Camera) } },
        { typeof(RandomModifier), new[] { typeof(Entity) } },
        { typeof(RenderRandomEntityModifier), new[] { typeof(Layer) } },
        { typeof(RenderSequenceEntityModifier), new[] { typeof(Layer) } },
        { typeof(RotationModifier), new[] { typeof(Entity), typeof(LightEntity) } },
        { typeof(ScaleModifier), new[] { typeof(Entity) } },
        { typeof(SplitModifier), new[] { typeof(TextEntity) } },
        { typeof(TargetModifier), new[] { typeof(Camera) } },
        { typeof(TexCoordModifier), new[] { typeof(Entity) } },
        { typeof(TransformSRTModifier), new[] { typeof(Entity) } },
        { typeof(TranslateModifier), new[] { typeof(Entity), typeof(LightEntity) } },
        { typeof(VisibilityModifier), new[] { typeof(Entity), typeof(LightEntity) } },
        { typeof(ZoomModifier), new[] { typeof(Camera) } },
    };

    public static TheoryData<Type, string[]> ValuePaths => new TheoryData<Type, string[]>
    {
        { typeof(AlphaModifier), new[] { "Alpha" } },
        { typeof(CircularSpreadModifier), new[] { "Width.X", "Width.Y", "Phase", "Factor" } },
        { typeof(ColorModifier), new[] { "Hue", "Saturation", "Value", "Alpha" } },
        { typeof(GridModifier), new[] { "Width.X", "Width.Y", "Width.Z", "Phase.X", "Phase.Y", "Phase.Z" } },
        { typeof(LinearModifier), new[] { "Width", "Phase" } },
        { typeof(OrbitModifier), new[] { "Yaw", "Pitch" } },
        { typeof(RandomModifier), new[] { "Seed", "Center", "Width" } },
        { typeof(RenderRandomEntityModifier), new[] { "Control" } },
        { typeof(RenderSequenceEntityModifier), new[] { "Control" } },
        { typeof(RotationModifier), new[] { "Rotation.X", "Rotation.Y", "Rotation.Z" } },
        { typeof(ScaleModifier), new[] { "Scale.X", "Scale.Y", "Scale.Z", "UniformScale" } },
        { typeof(TargetModifier), new[] { "Target.X", "Target.Y", "Target.Z" } },
        { typeof(TexCoordModifier), new[] { "Offset.X", "Offset.Y", "Scale.X", "Scale.Y", "Rotation", "UniformScale" } },
        { typeof(TransformSRTModifier), new[]
            {
                "Position.X", "Position.Y", "Position.Z",
                "Scale.X", "Scale.Y", "Scale.Z", "UniformScale",
                "Rotation.X", "Rotation.Y", "Rotation.Z",
            }
        },
        { typeof(TranslateModifier), new[] { "Position.X", "Position.Y", "Position.Z" } },
        { typeof(ZoomModifier), new[] { "Distance", "FOV" } },
    };

    public static TheoryData<Type, string[]> ValueLabels => new TheoryData<Type, string[]>
    {
        { typeof(AlphaModifier), new[] { "Alpha" } },
        { typeof(CircularSpreadModifier), new[] { "Width X", "Width Y", "Phase", "Factor" } },
        { typeof(ColorModifier), new[] { "Hue", "Saturation", "Value", "Alpha" } },
        { typeof(LinearModifier), new[] { "Width", "Phase" } },
        { typeof(RenderRandomEntityModifier), new[] { "Control" } },
        { typeof(RenderSequenceEntityModifier), new[] { "Control" } },
        { typeof(RotationModifier), new[] { "Rotation X", "Rotation Y", "Rotation Z" } },
        { typeof(ScaleModifier), new[] { "Scale X", "Scale Y", "Scale Z", "Uniform Scale" } },
        { typeof(TargetModifier), new[] { "Target X", "Target Y", "Target Z" } },
        { typeof(TexCoordModifier), new[] { "Offset X", "Offset Y", "Scale X", "Scale Y", "Rotation", "Uniform Scale" } },
        { typeof(TransformSRTModifier), new[]
            {
                "Position X", "Position Y", "Position Z",
                "Scale X", "Scale Y", "Scale Z", "Uniform Scale",
                "Rotation X", "Rotation Y", "Rotation Z",
            }
        },
        { typeof(TranslateModifier), new[] { "Position X", "Position Y", "Position Z" } },
    };

    public static TheoryData<Type, string, object> Defaults => new TheoryData<Type, string, object>
    {
        { typeof(AlphaModifier), "Alpha", 1f },
        { typeof(CircularSpreadModifier), "Width.X", 1f },
        { typeof(CircularSpreadModifier), "Width.Y", 1f },
        { typeof(ColorModifier), "Hue", 0f },
        { typeof(ColorModifier), "Saturation", 0f },
        { typeof(ColorModifier), "Value", 1f },
        { typeof(ColorModifier), "Alpha", 1f },
        { typeof(ComposableVisibilityModifier), "Visible", true },
        { typeof(GridModifier), "Count.X", 1 },
        { typeof(GridModifier), "Count.Y", 1 },
        { typeof(GridModifier), "Count.Z", 1 },
        { typeof(ScaleModifier), "Scale.X", 1f },
        { typeof(ScaleModifier), "Scale.Y", 1f },
        { typeof(ScaleModifier), "Scale.Z", 1f },
        { typeof(ScaleModifier), "UniformScale", 1f },
        { typeof(TransformSRTModifier), "Position.X", 0f },
        { typeof(TransformSRTModifier), "Position.Y", 0f },
        { typeof(TransformSRTModifier), "Position.Z", 0f },
        { typeof(TransformSRTModifier), "Scale.X", 1f },
        { typeof(TransformSRTModifier), "Scale.Y", 1f },
        { typeof(TransformSRTModifier), "Scale.Z", 1f },
        { typeof(TransformSRTModifier), "UniformScale", 1f },
        { typeof(TransformSRTModifier), "Rotation.X", 0f },
        { typeof(TransformSRTModifier), "Rotation.Y", 0f },
        { typeof(TransformSRTModifier), "Rotation.Z", 0f },
        { typeof(VisibilityModifier), "Visible", true },
    };

    // Every modifier saves these keys. The table SavedKeys does not repeat them.
    private static readonly string[] ItemKeys = ["Hidden", "ID", "Name", "Solo"];

    public static TheoryData<Type, string[]> SavedKeys => new TheoryData<Type, string[]>
    {
        { typeof(AlphaModifier), new[] { "Alpha", "IsExpanded", "ModulatorManager" } },
        { typeof(BillboardModifier), new[] { "IsExpanded" } },
        { typeof(CharWriterModifier), new[] { "IsExpanded" } },
        { typeof(CircularSpreadModifier), new[]
            {
                "Count", "Factor", "IsExpanded", "ModifierModeSelector.Mode", "ModulatorManager",
                "Phase", "Width.X", "Width.Y",
            }
        },
        { typeof(ColorModifier), new[]
            {
                "Alpha", "ColorMode", "Hue", "IsExpanded",
                "ModulatorManager", "Saturation", "Value",
            }
        },
        { typeof(ColorPaletteModifier), new[] { "ColorManager", "IsExpanded", "Resample" } },
        { typeof(ComposableVisibilityModifier), new[] { "IsExpanded", "ModulatorManager", "Visible" } },
        { typeof(FlipModifier), new[]
            {
                "DirectionXYZ.DirectionX", "DirectionXYZ.DirectionY", "DirectionXYZ.DirectionZ",
                "IsExpanded",
            }
        },
        { typeof(GridModifier), new[]
            {
                "Count.X", "Count.Y", "Count.Z", "IsExpanded", "ModulatorManager",
                "Phase.X", "Phase.Y", "Phase.Z", "Width.X", "Width.Y", "Width.Z",
            }
        },
        { typeof(LinearModifier), new[]
            {
                "Count", "IsExpanded", "ModifierModeSelector.Mode", "ModulatorManager",
                "Phase", "Width",
            }
        },
        { typeof(OrbitModifier), new[] { "IsExpanded", "ModulatorManager", "Pitch", "Yaw" } },
        { typeof(RandomModifier), new[]
            {
                "Center", "Count", "IsExpanded", "ModifierModeSelector.Mode", "ModulatorManager",
                "Seed", "Width",
            }
        },
        { typeof(RenderRandomEntityModifier), new[] { "Control", "EntityType", "IsExpanded", "ModulatorManager" } },
        { typeof(RenderSequenceEntityModifier), new[] { "Control", "EntityType", "IsExpanded", "ModulatorManager" } },
        { typeof(RotationModifier), new[]
            {
                "IsExpanded", "ModulatorManager",
                "Rotation.X", "Rotation.Y", "Rotation.Z",
            }
        },
        { typeof(ScaleModifier), new[]
            {
                "IsExpanded", "ModulatorManager",
                "Scale.X", "Scale.Y", "Scale.Z", "UniformScale",
            }
        },
        { typeof(SplitModifier), new[] { "IsExpanded", "Separator", "Type" } },
        { typeof(TargetModifier), new[] { "IsExpanded", "ModulatorManager", "Target.X", "Target.Y", "Target.Z" } },
        { typeof(TexCoordModifier), new[]
            {
                "IsExpanded", "ModulatorManager", "Offset.X", "Offset.Y", "Rotation",
                "Scale.X", "Scale.Y", "UniformScale",
            }
        },
        { typeof(TransformSRTModifier), new[]
            {
                "DirectionXYZ.DirectionX", "DirectionXYZ.DirectionY", "DirectionXYZ.DirectionZ",
                "IsExpanded", "ModulatorManager",
                "Position.X", "Position.Y", "Position.Z",
                "Rotation.X", "Rotation.Y", "Rotation.Z", "Scale.X", "Scale.Y", "Scale.Z", "UniformScale",
            }
        },
        { typeof(TranslateModifier), new[]
            {
                "IsExpanded", "ModulatorManager",
                "Position.X", "Position.Y", "Position.Z",
            }
        },
        { typeof(VisibilityModifier), new[] { "IsExpanded", "ModulatorManager", "Visible" } },
        { typeof(ZoomModifier), new[] { "Distance", "FOV", "IsExpanded", "ModulatorManager" } },
    };

    public static TheoryData<Type> VisibilityModifierTypes =>
    [
        typeof(VisibilityModifier),
        typeof(ComposableVisibilityModifier),
    ];

    private static IEnumerable<Type> AddableTypes() =>
        typeof(ModifierPanelAttribute).Assembly.GetTypes()
            .Where(t => !t.IsAbstract && !t.IsInterface)
            .Where(t => t.GetCustomAttributes(typeof(ModifierPanelAttribute), false).Length > 0)
            .OrderBy(t => t.Name, StringComparer.Ordinal);

    private static IEnumerable<Type> ModulatedTypes() =>
        AddableTypes().Where(t => typeof(ModulatableModifier).IsAssignableFrom(t));

    private static ModulatableModifier Create(Type type) =>
        (ModulatableModifier)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(type);

    private static T Create<T>() where T : ModulatableModifier => (T)Create(typeof(T));

    private static T AddModulator<T>(ModulatableModifier modifier) where T : IModulator
    {
        modifier.ModulatorManager.Edits.AddItem(typeof(T));
        return (T)modifier.ModulatorManager.ManagerData.Items[^1];
    }

    private static void Bind(IModulatorBindable value, IModulator modulator) =>
        value.SetModulatorCommand.Execute(new ModulatorOutputSelection(modulator, modulator.Outputs[0]));

    private static object Resolve(object root, string path) =>
        path.Split('.').Aggregate(root, (o, name) => o.GetType().GetProperty(name)!.GetValue(o));

    // A part gives one path per key, for example Width.X. A value and a manager give only their own key.
    private static IEnumerable<string> SavedKeysOf(IControlModel model)
    {
        var json = JsonSerializer.SerializeToNode(model, model.GetType(), ProjectSerializer.Options)!.AsObject();

        foreach (var (key, node) in json)
        {
            if (node is JsonObject part && !part.ContainsKey("Value") && !key.EndsWith("Manager"))
            {
                foreach (var child in part)
                    yield return $"{key}.{child.Key}";
            }
            else
            {
                yield return key;
            }
        }
    }

    private static ModulatableValue<bool> VisibleOf(ModulatableModifier modifier) =>
        (ModulatableValue<bool>)Resolve(modifier, "Visible");

    [Fact]
    public void AddableModifierTypes_OfTheCoreAssembly_HoldEveryModifier()
    {
        var types = AddableTypes().ToList();

        Assert.True(types.Count >= 23, $"Only {types.Count} modifier types were found.");
        Assert.Contains(typeof(ScaleModifier), types);
        Assert.Contains(typeof(OrbitModifier), types);
    }

    [Fact]
    public void Owners_OfTheTable_HoldEveryAddableModifier()
    {
        var inTable = Owners.Select(row => (Type)row[0]).ToHashSet();

        Assert.All(AddableTypes(), type => Assert.Contains(type, inTable));
    }

    [Fact]
    public void ValuePaths_OfTheTable_HoldEveryModifierWithFloats()
    {
        var inTable = ValuePaths.Select(row => (Type)row[0]).ToHashSet();
        var withValues = ModulatedTypes().Where(t => Create(t).Bindables.Count >= 1);

        Assert.All(withValues, type => Assert.Contains(type, inTable));
    }

    [Fact]
    public void SavedKeys_OfTheTable_HoldEveryAddableModifier()
    {
        var inTable = SavedKeys.Select(row => (Type)row[0]).ToHashSet();

        Assert.All(AddableTypes(), type => Assert.Contains(type, inTable));
    }

    [Theory]
    [MemberData(nameof(SavedKeys))]
    public void ToModel_OfEveryModifier_SavesTheKeysOfTheTable(Type type, string[] keys)
    {
        var modifier = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(type);

        var actual = SavedKeysOf(modifier.ToModel());

        Assert.Equal(ItemKeys.Concat(keys).Order(StringComparer.Ordinal), actual.Order(StringComparer.Ordinal));
    }

    [Theory]
    [MemberData(nameof(Owners))]
    public void ModifierPanel_OfAModifier_NamesItsOwners(Type type, Type[] owners)
    {
        var actual = type.GetCustomAttributes<ModifierPanelAttribute>().Select(a => a.PanelOwner).OrderBy(t => t.Name);

        Assert.Equal(owners.OrderBy(t => t.Name), actual);
    }

    [Theory]
    [MemberData(nameof(AddableModifierTypes))]
    public void Create_OfAnAddableModifier_GivesTheModifier(Type type)
    {
        var control = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(type);

        Assert.IsType(type, control);
    }

    [Theory]
    [MemberData(nameof(AddableModifierTypes))]
    public void AddableModifierType_OfThePanel_IsAModifier(Type type)
    {
        Assert.True(typeof(Modifier).IsAssignableFrom(type), $"{type.Name} is not a Modifier.");
    }

    [Theory]
    [MemberData(nameof(AddableModifierTypes))]
    public void FromModel_OfAClosedModifier_StaysClosed(Type type)
    {
        var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();
        var modifier = (Modifier)factory.Create(type);
        modifier.IsExpanded = false;

        var loaded = (Modifier)factory.Create(type);
        loaded.FromModel(modifier.ToModel());

        Assert.False(loaded.IsExpanded);
    }

    [Fact]
    public void Create_OfASplitModifier_NamesItSplitModifier()
    {
        var split = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(SplitModifier));

        Assert.Equal("Split Modifier", ((SplitModifier)split).Name.Value);
    }

    [Theory]
    [MemberData(nameof(SpreadModifierTypes))]
    public void Create_OfASpreadModifier_SetsTheCountToOne(Type type)
    {
        var modifier = (SpreadModifier)Create(type);

        Assert.Equal(1, modifier.Count.Value);
    }

    [Theory]
    [MemberData(nameof(Defaults))]
    public void Create_OfAModifier_GivesTheModelDefault(Type type, string path, object expected)
    {
        var value = Resolve(Resolve(Create(type), path), "Value");

        Assert.Equal(expected, value);
    }

    [Theory]
    [MemberData(nameof(ValuePaths))]
    public void Bindables_OfAModifier_AreTheNamedValuesInOrder(Type type, string[] paths)
    {
        var modifier = Create(type);

        Assert.Equal(paths.Length, modifier.Bindables.Count);
        for (var i = 0; i < paths.Length; i++)
            Assert.Same(modifier.Bindables[i], Resolve(modifier, paths[i]));
    }

    [Theory]
    [MemberData(nameof(ModulatedModifierTypes))]
    public void Floats_OfAModifier_HaveLabelsThatDiffer(Type type)
    {
        var labels = Create(type).Modulators.Floats.Select(value => value.Label).ToList();

        Assert.Equal(labels.Distinct(), labels);
    }

    [Theory]
    [MemberData(nameof(ModulatedModifierTypes))]
    public void Floats_OfAModifier_AreItsBindablesInOrder(Type type)
    {
        var modifier = Create(type);

        Assert.Equal(modifier.Bindables, modifier.Modulators.Floats);
    }

    [Theory]
    [MemberData(nameof(SpreadModifierTypes))]
    public void Integers_OfASpreadModifier_AreItsCount(Type type)
    {
        var modifier = (SpreadModifier)Create(type);

        Assert.Same(modifier.Count, Assert.Single(modifier.Modulators.Integers));
    }

    [Theory]
    [MemberData(nameof(TransformModifierTypes))]
    public void Integers_OfATransformModifier_AreEmpty(Type type)
    {
        Assert.Empty(Create(type).Modulators.Integers);
    }

    [Theory]
    [MemberData(nameof(TransformModifierTypes))]
    public void ModifierModeSelector_OfATransformModifier_IsNoProperty(Type type)
    {
        Assert.Null(type.GetProperty(nameof(SpreadModifier.ModifierModeSelector)));
    }

    [Fact]
    public void Integers_OfAGrid_AreTheCountXYAndZ()
    {
        var grid = Create<GridModifier>();

        Assert.Equal([grid.Count.X, grid.Count.Y, grid.Count.Z], grid.Modulators.Integers);
    }

    [Theory]
    [MemberData(nameof(VisibilityModifierTypes))]
    public void Booleans_OfAVisibilityModifier_AreVisible(Type type)
    {
        var modifier = Create(type);

        Assert.Same(VisibleOf(modifier), Assert.Single(modifier.Modulators.Booleans));
    }

    [Theory]
    [MemberData(nameof(ValueLabels))]
    public void Bindables_OfAModifier_CarryTheLabelsInOrder(Type type, string[] labels)
    {
        Assert.Equal(labels, Create(type).Bindables.Select(b => b.Label));
    }

    [Theory]
    [MemberData(nameof(ModifierTypesWithTwoValues))]
    public void SetModulatorCommand_OnTheFirstAndTheLastValue_BindsOnlyThoseTwo(Type type)
    {
        var modifier = Create(type);
        var modulator = AddModulator<RandomModulator>(modifier);
        var last = modifier.Bindables.Count - 1;

        Bind(modifier.Bindables[0], modulator);
        Bind(modifier.Bindables[last], modulator);

        for (var i = 0; i <= last; i++)
        {
            if (i == 0 || i == last)
                Assert.Equal(modulator.ID, modifier.Bindables[i].ModulatorID);
            else
                Assert.Null(modifier.Bindables[i].ModulatorID);
        }
    }

    [Theory]
    [MemberData(nameof(ModulatedModifierTypes))]
    public void FromModel_OfABoundModifier_BindsEveryValueToTheLoadedModulator(Type type)
    {
        var modifier = Create(type);
        var modulator = AddModulator<RandomModulator>(modifier);
        foreach (var value in modifier.Bindables)
            Bind(value, modulator);

        var loaded = Create(type);
        loaded.FromModel(modifier.ToModel());

        var loadedModulator = Assert.IsType<RandomModulator>(Assert.Single(loaded.ModulatorManager.ManagerData.Items));
        Assert.Equal(modifier.Bindables.Count, loaded.Bindables.Count);
        Assert.All(loaded.Bindables, value => Assert.Same(loadedModulator, value.BoundModulator));
    }

    [Theory]
    [MemberData(nameof(ModifierTypesWithAValue))]
    public void RemoveItem_OfABoundModulator_UnbindsEveryValue(Type type)
    {
        var modifier = Create(type);
        var modulator = AddModulator<RandomModulator>(modifier);
        foreach (var value in modifier.Bindables)
            Bind(value, modulator);

        modifier.ModulatorManager.Edits.RemoveItem(modulator);

        Assert.All(modifier.Bindables, value =>
        {
            Assert.Null(value.ModulatorID);
            Assert.Null(value.BoundModulator);
        });
    }

    [Theory]
    [MemberData(nameof(ModifierTypesWithTwoValues))]
    public void Move_OfTwoBoundModulators_KeepsEveryBinding(Type type)
    {
        var modifier = Create(type);
        var first = AddModulator<RandomModulator>(modifier);
        var second = AddModulator<RandomModulator>(modifier);
        for (var i = 0; i < modifier.Bindables.Count; i++)
            Bind(modifier.Bindables[i], i % 2 == 0 ? first : second);

        modifier.ModulatorManager.ManagerData.Items.Move(0, 1);

        for (var i = 0; i < modifier.Bindables.Count; i++)
        {
            var expected = i % 2 == 0 ? first : second;
            Assert.Equal(expected.ID, modifier.Bindables[i].ModulatorID);
            Assert.Same(expected, modifier.Bindables[i].BoundModulator);
        }
    }

    [Fact]
    public void FromModel_OfAGridWithTheFirstCountAxisBound_BindsOnlyThatAxis()
    {
        var grid = Create<GridModifier>();
        var modulator = AddModulator<RandomModulator>(grid);
        Bind(grid.Count.X, modulator);

        var loaded = Create<GridModifier>();
        loaded.FromModel(grid.ToModel());

        var loadedModulator = Assert.IsType<RandomModulator>(loaded.ModulatorManager.ManagerData.Items[0]);
        Assert.Same(loadedModulator, loaded.Count.X.BoundModulator);
        Assert.Null(loaded.Count.Y.BoundModulator);
        Assert.Null(loaded.Count.Z.BoundModulator);
    }

    [Fact]
    public void FromModel_OfAGridWithTheLastCountAxisBound_KeepsTheOutputName()
    {
        var grid = Create<GridModifier>();
        var lfo = AddModulator<LFOModulator>(grid);
        grid.Count.Z.SetModulatorCommand.Execute(new ModulatorOutputSelection(lfo, lfo.Outputs.First(o => o.Name == "Cycles")));

        var loaded = Create<GridModifier>();
        loaded.FromModel(grid.ToModel());

        Assert.Null(loaded.Count.X.BoundModulator);
        Assert.NotNull(loaded.Count.Z.BoundModulator);
        Assert.Equal(lfo.ID, loaded.Count.Z.ModulatorID);
        Assert.Equal("Cycles", loaded.Count.Z.BoundOutputName);
    }

    [Fact]
    public void FromModel_OfABoundNestedValue_BindsItWithoutRebind()
    {
        var grid = Create<GridModifier>();
        var modulator = AddModulator<RandomModulator>(grid);
        Bind(grid.Count.Y, modulator);

        var loaded = Create<GridModifier>();
        loaded.FromModel(grid.ToModel());

        Assert.True(loaded.Count.Y.IsModulated);
        Assert.Equal(modulator.ID, loaded.Count.Y.BoundModulator.ID);
    }

    // A Grid with the counts 4, 3, 2 and a modulator on Count Y.
    private static GridModifier GridWithABoundCount()
    {
        var grid = Create<GridModifier>();
        grid.Count.X.Value = 4;
        grid.Count.Y.Value = 3;
        grid.Count.Z.Value = 2;
        Bind(grid.Count.Y, AddModulator<RandomModulator>(grid));
        return grid;
    }

    private static void AssertLoadsTheBoundCount(GridModifier saved, IControlModel model)
    {
        var loaded = Create<GridModifier>();
        loaded.FromModel(model);

        Assert.Equal([4, 3, 2], loaded.Count.Bindables.Select(count => count.Value));
        Assert.Equal(saved.Count.Y.ModulatorID, loaded.Count.Y.ModulatorID);
        Assert.Same(Assert.Single(loaded.ModulatorManager.ManagerData.Items), loaded.Count.Y.BoundModulator);
        Assert.Null(loaded.Count.X.BoundModulator);
        Assert.Null(loaded.Count.Z.BoundModulator);
    }

    [Fact]
    public void FromModel_OfAGridFromAProjectFile_KeepsTheCountAndItsModulator()
    {
        var grid = GridWithABoundCount();
        var json = JsonSerializer.Serialize(grid.ToModel(), ProjectSerializer.Options);

        AssertLoadsTheBoundCount(grid, JsonSerializer.Deserialize<IControlModel>(json, ProjectSerializer.Options)!);
    }

    [Fact]
    public void FromModel_OfAGridFromTheWire_KeepsTheCountAndItsModulator()
    {
        var grid = GridWithABoundCount();
        var bytes = MessagePackSerialization.Serialize(grid.ToModel());

        AssertLoadsTheBoundCount(grid, MessagePackSerialization.Deserialize<IControlModel>(new ReadOnlyMemory<byte>(bytes)));
    }

    [Fact]
    public void Reset_OfTheCountOfAGrid_GivesOne()
    {
        var grid = GridWithABoundCount();

        foreach (var count in grid.Count.Bindables)
            count.ResetCommand.Execute(null);

        Assert.Equal([1, 1, 1], grid.Count.Bindables.Select(count => count.Value));
    }

    // An older project saved the counts as CountX, CountY and CountZ. The file must open.
    [Fact]
    public void FromModel_OfAnOldGridFile_GivesTheCountOne()
    {
        const string json = "{\"$type\":\"CMiX.Core.Modulation.Modifiers.GridModifierModel\"," +
            "\"CountX\":{\"Value\":{\"Value\":4}},\"CountY\":{\"Value\":{\"Value\":3}},\"CountZ\":{\"Value\":{\"Value\":2}}}";
        var model = JsonSerializer.Deserialize<IControlModel>(json, ProjectSerializer.Options)!;

        var grid = Create<GridModifier>();
        grid.FromModel(model);

        Assert.Equal([1, 1, 1], grid.Count.Bindables.Select(count => count.Value));
    }

    [Fact]
    public void RemoveItem_OfAModulatorOnTwoCountAxes_UnbindsBoth()
    {
        var grid = Create<GridModifier>();
        var modulator = AddModulator<RandomModulator>(grid);
        Bind(grid.Count.X, modulator);
        Bind(grid.Count.Z, modulator);

        grid.ModulatorManager.Edits.RemoveItem(modulator);

        Assert.Null(grid.Count.X.ModulatorID);
        Assert.Null(grid.Count.X.BoundModulator);
        Assert.Null(grid.Count.Z.ModulatorID);
        Assert.Null(grid.Count.Z.BoundModulator);
        Assert.Null(grid.Count.Y.ModulatorID);
    }

    [Fact]
    public void RemoveItem_OfAModulatorOnTheSpreadCount_UnbindsTheCount()
    {
        var linear = Create<LinearModifier>();
        var modulator = AddModulator<RandomModulator>(linear);
        Bind(linear.Count, modulator);

        linear.ModulatorManager.Edits.RemoveItem(modulator);

        Assert.Null(linear.Count.ModulatorID);
        Assert.Null(linear.Count.BoundModulator);
    }

    [Fact]
    public void FromModel_OfABoundSpreadCount_BindsTheLoadedModulator()
    {
        var linear = Create<LinearModifier>();
        var modulator = AddModulator<RandomModulator>(linear);
        Bind(linear.Count, modulator);

        var loaded = Create<LinearModifier>();
        loaded.FromModel(linear.ToModel());

        var loadedModulator = Assert.IsType<RandomModulator>(loaded.ModulatorManager.ManagerData.Items[0]);
        Assert.Same(loadedModulator, loaded.Count.BoundModulator);
    }

    [Fact]
    public void Create_OfAModelWithABinding_BindsTheValueToTheLoadedModulator()
    {
        var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();
        var scale = (ScaleModifier)factory.Create(typeof(ScaleModifier));
        var modulator = AddModulator<RandomModulator>(scale);
        Bind(scale.Scale.X, modulator);

        var loaded = (ScaleModifier)factory.Create(scale.ToModel());

        Assert.Equal(modulator.ID, loaded.Scale.X.ModulatorID);
        Assert.NotNull(loaded.Scale.X.BoundModulator);
        Assert.Equal(modulator.ID, loaded.Scale.X.BoundModulator.ID);
    }

    [Fact]
    public void Dispose_OfAModifier_KeepsTheModulatorListUsable()
    {
        var scale = Create<ScaleModifier>();
        Assert.IsAssignableFrom<IDisposable>(scale);

        scale.Dispose();
        scale.ModulatorManager.Edits.AddItem(typeof(RandomModulator));

        Assert.Single(scale.ModulatorManager.ManagerData.Items);
    }

    [Fact]
    public void Undo_AfterSetModulator_ClearsTheIDTheNameAndTheModulatorInOneStep()
    {
        var provider = TestServiceProviderFactory.Create();
        var undoManager = provider.GetRequiredService<UndoManager>();
        var scale = (ScaleModifier)provider.GetRequiredService<ControlFactory>().Create(typeof(ScaleModifier));
        var modulator = AddModulator<RandomModulator>(scale);

        Bind(scale.Scale.X, modulator);

        Assert.Equal(modulator.ID, scale.Scale.X.ModulatorID);
        Assert.Equal("Value", scale.Scale.X.BoundOutputName);
        Assert.NotNull(scale.Scale.X.BoundModulator);

        undoManager.Undo();

        Assert.Null(scale.Scale.X.ModulatorID);
        Assert.Null(scale.Scale.X.BoundOutputName);
        Assert.Null(scale.Scale.X.BoundModulator);
    }

    [Theory]
    [MemberData(nameof(VisibilityModifierTypes))]
    public void FromModel_OfAVisibilityModifier_KeepsTheValueAndTheGateBinding(Type type)
    {
        var modifier = Create(type);
        var lfo = AddModulator<LFOModulator>(modifier);
        VisibleOf(modifier).Value = false;
        VisibleOf(modifier).SetModulatorCommand.Execute(new ModulatorOutputSelection(lfo, lfo.Outputs.Single(o => o is ModulatorOutput<bool>)));

        var copy = Create(type);
        copy.FromModel(modifier.ToModel());

        Assert.False(VisibleOf(copy).Value);
        Assert.Equal(lfo.ID, VisibleOf(copy).ModulatorID);
        Assert.Equal("Gate", VisibleOf(copy).BoundOutputName);
        Assert.NotNull(VisibleOf(copy).BoundModulator);
    }

    [Theory]
    [MemberData(nameof(VisibilityModifierTypes))]
    public void RemoveItem_OfTheGateModulator_UnbindsVisible(Type type)
    {
        var modifier = Create(type);
        var lfo = AddModulator<LFOModulator>(modifier);
        VisibleOf(modifier).SetModulatorCommand.Execute(new ModulatorOutputSelection(lfo, lfo.Outputs.Single(o => o is ModulatorOutput<bool>)));

        modifier.ModulatorManager.Edits.RemoveItem(lfo);

        Assert.Null(VisibleOf(modifier).ModulatorID);
    }

    // Before the toggle, the modifier saved a float named Value. A project file with that key must open.
    [Fact]
    public void FromModel_OfAnOldFloatVisibilityFile_LeavesTheModifierVisible()
    {
        const string json = "{\"$type\":\"CMiX.Core.Modulation.Modifiers.VisibilityModifierModel\",\"Value\":{\"Value\":{\"Value\":0.25}}}";
        var model = JsonSerializer.Deserialize<IControlModel>(json, ProjectSerializer.Options)!;

        var modifier = Create<VisibilityModifier>();
        modifier.FromModel(model);

        Assert.True(modifier.Visible.Value);
        Assert.Null(modifier.Visible.ModulatorID);
    }

    [Fact]
    public void LabelOf_TheComposableVisibilityModifier_IsVisibility()
    {
        Assert.Equal("Visibility", TypeDisplayName.LabelOf(typeof(ComposableVisibilityModifier)));
    }

    [Fact]
    public void Create_OfAComposableVisibilityModifier_NamesItVisibilityModifier()
    {
        Assert.Equal("Visibility Modifier", Create<ComposableVisibilityModifier>().Name.Value);
    }

    [Fact]
    public void IComposable_AsAnIModifiable_IsAssignable()
    {
        Assert.True(typeof(IModifiable).IsAssignableFrom(typeof(IComposable)));
    }

    [Theory]
    [InlineData(typeof(Composition), typeof(AlphaModifier))]
    [InlineData(typeof(Composition), typeof(ComposableVisibilityModifier))]
    [InlineData(typeof(Layer), typeof(ComposableVisibilityModifier))]
    public void AddItemCommand_OfAComposableModifier_PutsItInTheList(Type owner, Type modifierType)
    {
        var compositionManager = TestServiceProviderFactory.Create().GetRequiredService<PrefabManager>();
        compositionManager.Edits.AddItem(typeof(Composition));
        var composition = (Composition)compositionManager.SelectedItem;
        composition.LayerManager.Edits.AddItem(typeof(Layer));
        var modifiers = owner == typeof(Layer) ? ((Layer)composition.LayerManager.SelectedItem).ModifierManager : composition.ModifierManager;

        modifiers.Edits.AddItem(modifierType);

        Assert.Single(modifiers.ManagerData.Items, item => item.GetType() == modifierType);
    }
}
