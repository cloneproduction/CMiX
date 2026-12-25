// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.Json;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Core.Persistence;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing.Filters;
using CMiX.Foundation;
using Microsoft.Extensions.DependencyInjection;
using VL.Serialization.MessagePack;
using Xunit;

namespace CMiX.Core.Tests.Texturing.Filters;

public class ToneMappingBaseTests
{
    private static readonly string[] FilterKeys =
        ["$type", "ID", "Name", "Hidden", "Solo", "Transform2D", "PresetName", "ModulatorManager", "Blend", "SampleMode", "SamplerState"];

    private static TextureFilterBase Create(Type type) =>
        (TextureFilterBase)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(type);

    private static float ValueOf(object owner, string name)
    {
        var value = owner.GetType().GetProperty(name).GetValue(owner);
        if (value is ModulatableValueModel<float> model)
            return model.Value.Value;
        return ((ModulatableValue<float>)value).Value;
    }

    public static TheoryData<Type, string[]> PinLabels() => new()
    {
        {
            typeof(ToneMapping),
            ["Exposure", "Key Value", "Average Luminance", "White Level", "Saturation", "Max Value", "Amount"]
        },
        {
            typeof(ToneMappingChannel),
            ["Exposure", "Key Value", "Average Luminance", "Max Value", "Amount"]
        },
        {
            typeof(ToneMappingDrago),
            ["Exposure", "Key Value", "Average Luminance", "White Level", "Bias", "Saturation", "Max Value", "Amount"]
        },
        {
            typeof(ToneMappingFilmicU2),
            [
                "Exposure", "Key Value", "Average Luminance", "Shoulder Strength", "Linear Strength", "Linear Angle",
                "Toe Strength", "Toe Numerator", "Toe Denominator", "Linear White", "Max Value", "Amount"
            ]
        },
    };

    [Theory]
    [MemberData(nameof(PinLabels))]
    public void Bindables_OfEachFilter_KeepTheirLabelsAndTheirOrder(Type type, string[] labels)
    {
        Assert.Equal(labels, Create(type).Bindables.Select(value => value.Label));
    }

    [Theory]
    [InlineData(typeof(ToneMapping), 0f)]
    [InlineData(typeof(ToneMappingChannel), 0f)]
    [InlineData(typeof(ToneMappingDrago), 0f)]
    [InlineData(typeof(ToneMappingFilmicU2), 1f)]
    public void Create_OfEachFilter_GivesTheDefaultsOfTheSharedValues(Type type, float exposure)
    {
        var filter = Create(type);

        foreach (var owner in new object[] { filter, filter.ToModel() })
        {
            Assert.Equal(exposure, ValueOf(owner, "Exposure"));
            Assert.Equal(1f, ValueOf(owner, "KeyValue"));
            Assert.Equal(1f, ValueOf(owner, "AverageLuminance"));
            Assert.Equal(1.25f, ValueOf(owner, "MaxValue"));
            Assert.Equal(1f, ValueOf(owner, "Amount"));
        }
    }

    public static TheoryData<Type, string[]> ModelKeys() => new()
    {
        {
            typeof(ToneMappingModel),
            ["Curve", "Exposure", "KeyValue", "AverageLuminance", "WhiteLevel", "Saturation", "MaxValue", "Amount"]
        },
        {
            typeof(ToneMappingChannelModel),
            ["Curve", "Exposure", "KeyValue", "AverageLuminance", "MaxValue", "Amount"]
        },
        {
            typeof(ToneMappingDragoModel),
            ["Exposure", "KeyValue", "AverageLuminance", "WhiteLevel", "Bias", "Saturation", "MaxValue", "Amount"]
        },
        {
            typeof(ToneMappingFilmicU2Model),
            [
                "Exposure", "KeyValue", "AverageLuminance", "ShoulderStrength", "LinearStrength", "LinearAngle",
                "ToeStrength", "ToeNumerator", "ToeDenominator", "LinearWhite", "MaxValue", "Amount"
            ]
        },
    };

    [Theory]
    [MemberData(nameof(ModelKeys))]
    public void Serialize_OfEachModel_KeepsItsKeysAndItsValues(Type modelType, string[] keys)
    {
        var model = (IControlModel)Activator.CreateInstance(modelType);
        modelType.GetProperty("Exposure").SetValue(model, ModulatableValueModel<float>.Of(0.5f));

        var json = JsonSerializer.Serialize(model, ProjectSerializer.Options);
        var loaded = JsonSerializer.Deserialize<IControlModel>(json, ProjectSerializer.Options);

        using var document = JsonDocument.Parse(json);
        Assert.Equal(FilterKeys.Concat(keys).Order(), document.RootElement.EnumerateObject().Select(property => property.Name).Order());
        Assert.IsType(modelType, loaded);
        Assert.Equal(0.5f, ValueOf(loaded, "Exposure"));
        Assert.Equal(json, JsonSerializer.Serialize(loaded, ProjectSerializer.Options));
    }

    [Theory]
    [InlineData(typeof(ToneMapping))]
    [InlineData(typeof(ToneMappingChannel))]
    [InlineData(typeof(ToneMappingDrago))]
    [InlineData(typeof(ToneMappingFilmicU2))]
    public void Serialize_OnTheWire_GivesAnEqualModel(Type type)
    {
        var filter = Create(type);
        filter.Bindables[0].Value = 0.5f;
        var model = filter.ToModel();

        var bytes = MessagePackSerialization.Serialize<IControlModel>(model);
        var read = MessagePackSerialization.Deserialize<IControlModel>(new ReadOnlyMemory<byte>(bytes));

        Assert.Equal(0.5f, ValueOf(read, "Exposure"));
        Assert.Equal(JsonSerializer.Serialize(model, ProjectSerializer.Options), JsonSerializer.Serialize(read, ProjectSerializer.Options));
    }
}
