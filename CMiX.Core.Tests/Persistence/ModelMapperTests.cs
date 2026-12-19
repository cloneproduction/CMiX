// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Persistence;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Presets;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Transformation;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests.Persistence;

public class ModelMapperTests
{
    private static ControlFactory CreateFactory() =>
        TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();

    [Fact]
    public void Save_OfATransform_HoldsItsValues()
    {
        var transform = (TransformSRT)CreateFactory().Create(typeof(TransformSRT));
        transform.Scale.X.Value = 3f;

        var model = (TransformSRTModel)ModelMapper.Save(transform);

        Assert.Equal(3f, model.Scale.X.Value);
    }

    [Fact]
    public void Save_OfAModifier_HoldsItsId()
    {
        var modifier = CreateFactory().Create(typeof(ScaleModifier));

        var model = (ScaleModifierModel)ModelMapper.Save(modifier);

        Assert.Equal(modifier.ID, model.ID);
    }

    [Fact]
    public void Id_OfEveryModel_IsOnTheModelsOfTheItemsOnly()
    {
        var assembly = typeof(IItemModel).Assembly;
        var withId = assembly.GetTypes()
            .Where(type => type.IsClass && !type.IsAbstract && typeof(IControlModel).IsAssignableFrom(type))
            .Where(type => type.GetProperty(nameof(IItemModel.ID)) is not null);
        var ofItems = ProjectWithEveryItem.ItemTypes.Append(typeof(Project))
            .Select(type => assembly.GetType(type.FullName + "Model"));

        Assert.All(ofItems, type => Assert.True(typeof(IItemModel).IsAssignableFrom(type), $"{type} has no ID."));
        Assert.All(withId, type => Assert.True(typeof(IItemModel).IsAssignableFrom(type), $"{type} has an ID."));
    }

    [Fact]
    public void Save_OfAModifier_HoldsAPlainValue()
    {
        var modifier = (ScaleModifier)CreateFactory().Create(typeof(ScaleModifier));
        modifier.IsExpanded = false;

        Assert.False(((ScaleModifierModel)ModelMapper.Save(modifier)).IsExpanded);
    }

    [Fact]
    public void Load_OfAModulatedValue_FindsItsModulator()
    {
        var source = (ScaleModifier)CreateFactory().Create(typeof(ScaleModifier));
        source.ModulatorManager.AddItem(typeof(LFOModulator));
        source.X.ModulatorID = source.ModulatorManager.SelectedItem.ID;

        var loaded = (ScaleModifier)CreateFactory().Create(ModelMapper.Save(source));

        Assert.NotNull(loaded.X.BoundModulator);
    }

    [Fact]
    public void LoadPartsExcept_OfAFilter_KeepsItsIdItsNameAndItsModulators()
    {
        var factory = CreateFactory();
        var filter = (Displace)factory.Create(typeof(Displace));
        filter.ModulatorManager.AddItem(typeof(LFOModulator));
        var id = filter.ID;
        var name = filter.Name.Value;
        var model = new DisplaceModel { Amount = ModulatableOf(5f), PresetName = new("Other") };

        ModelMapper.LoadPartsExcept(filter, model, PresetRules.KeptByPreset);

        Assert.Equal(5f, filter.Amount.Value);
        Assert.Equal(id, filter.ID);
        Assert.Equal(name, filter.Name.Value);
        Assert.NotEqual("Other", filter.PresetName.Value);
        Assert.Single(filter.ModulatorManager.ManagerData.Items);
    }

    [Fact]
    public void LoadPartsExcept_OfAFilter_KeepsItsHiddenAndItsSolo()
    {
        var factory = CreateFactory();
        var filter = (Displace)factory.Create(typeof(Displace));
        filter.Hidden.Value = true;
        filter.Solo.Value = true;
        var model = new DisplaceModel { Hidden = new(false), Solo = new(false) };

        ModelMapper.LoadPartsExcept(filter, model, PresetRules.KeptByPreset);

        Assert.True(filter.Hidden.Value);
        Assert.True(filter.Solo.Value);
    }

    [Fact]
    public void Load_OfAControlWithAList_LoadsTheItemsOfTheList()
    {
        var source = (ScaleModifier)CreateFactory().Create(typeof(ScaleModifier));
        source.ModulatorManager.AddItem(typeof(LFOModulator));
        source.ModulatorManager.AddItem(typeof(LFOModulator));

        var loaded = (ScaleModifier)CreateFactory().Create(ModelMapper.Save(source));

        Assert.Equal(
            source.ModulatorManager.ManagerData.Items.Select(item => item.ID),
            loaded.ModulatorManager.ManagerData.Items.Select(item => item.ID));
    }

    [Fact]
    public void IsList_OfEveryMappedProperty_IsTrueForThePrefabManagersOnly()
    {
        var properties = MapsOfCore().SelectMany(map => map.Properties).ToArray();

        Assert.Contains(properties, property => property.IsList);
        Assert.All(properties, property =>
            Assert.True(property.IsList == (property.Model.PropertyType == typeof(PrefabManagerModel)), property.Name));
    }

    [Fact]
    public void Properties_OfEveryModulatableControl_StartWithTheModulators()
    {
        var modulatable = MapsOfCore()
            .Where(map => map.Properties.Any(property => property.Name == nameof(IModulatable.ModulatorManager)))
            .ToArray();

        Assert.NotEmpty(modulatable);
        Assert.All(modulatable, map =>
            Assert.Equal(nameof(IModulatable.ModulatorManager), map.Properties[0].Name));
    }

    [Fact]
    public void Save_OfAControlOfTheTestAssembly_HoldsItsValuesAndLoadsThemBack()
    {
        var model = (FakeControlModel)ModelMapper.Save(new FakeControl { Count = 3 });
        var loaded = new FakeControl();
        ModelMapper.Load(loaded, model);

        Assert.Equal(3, model.Count);
        Assert.Equal(3, loaded.Count);
    }

    private static IEnumerable<ModelMap> MapsOfCore()
    {
        var assembly = typeof(IControl).Assembly;
        return assembly.GetTypes()
            .Where(type => !type.IsAbstract && !type.IsGenericType && typeof(IControl).IsAssignableFrom(type))
            .Select(type => (Control: type, Model: assembly.GetType(type.FullName + "Model")))
            .Where(pair => pair.Model is not null)
            .Select(pair => new ModelMap(pair.Control, pair.Model));
    }

    private static CMiX.Core.Modulation.ModulatableValueModel<float> ModulatableOf(float value) =>
        CMiX.Core.Modulation.ModulatableValueModel<float>.Of(value);
}
