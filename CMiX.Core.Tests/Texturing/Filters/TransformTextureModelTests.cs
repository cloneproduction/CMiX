// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.Json;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Core.Persistence;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing.Filters;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests.Texturing.Filters;

public class TransformTextureModelTests
{
    private const string SavedText = """{ "Location": { "X": { "Value": { "Value": 0.3 } }, "Y": { "Value": { "Value": 0.4 } } } }""";

    private static TransformTexture Create() =>
        (TransformTexture)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(TransformTexture));

    [Fact]
    public void Deserialize_TheKeyLocation_LoadsOffset()
    {
        var model = JsonSerializer.Deserialize<TransformTextureModel>(SavedText, ProjectSerializer.Options)!;

        Assert.Equal(0.3f, model.Offset.X.Value.Value);
        Assert.Equal(0.4f, model.Offset.Y.Value.Value);
    }

    [Fact]
    public void Serialize_AModel_WritesTheKeyLocation()
    {
        var model = new TransformTextureModel { Offset = ModulatableVector2Model.Of(0.3f, 0.4f) };

        var json = JsonSerializer.SerializeToNode(model, ProjectSerializer.Options)!.AsObject();

        Assert.Equal(0.3f, (float)json["Location"]!["X"]!["Value"]!["Value"]!);
        Assert.Equal(0.4f, (float)json["Location"]!["Y"]!["Value"]!["Value"]!);
        Assert.False(json.ContainsKey("Offset"));
    }

    [Fact]
    public void Deserialize_TheKeyUniform_LoadsUniformScale()
    {
        var model = JsonSerializer.Deserialize<TransformTextureModel>("""{ "Uniform": { "Value": { "Value": 2.5 } } }""", ProjectSerializer.Options)!;

        Assert.Equal(2.5f, model.UniformScale.Value.Value);
    }

    [Fact]
    public void Serialize_AModel_WritesTheKeyUniform()
    {
        var model = new TransformTextureModel { UniformScale = ModulatableValueModel<float>.Of(2.5f) };

        var json = JsonSerializer.SerializeToNode(model, ProjectSerializer.Options)!.AsObject();

        Assert.Equal(2.5f, (float)json["Uniform"]!["Value"]!["Value"]!);
        Assert.False(json.ContainsKey("UniformScale"));
    }

    [Fact]
    public void FromModel_OfASavedFilter_LoadsOffset()
    {
        var filter = Create();
        filter.Offset.X.Value = 0.3f;
        filter.Offset.Y.Value = 0.4f;

        var loaded = Create();
        loaded.FromModel(filter.ToModel());

        Assert.Equal(0.3f, loaded.Offset.X.Value);
        Assert.Equal(0.4f, loaded.Offset.Y.Value);
    }

    [Fact]
    public void Label_OfOffset_IsOffset()
    {
        var filter = Create();

        Assert.Equal("Offset", filter.Offset.Label);
        Assert.Equal("Offset X", filter.Offset.X.ValueSource.Label);
        Assert.Equal("Offset Y", filter.Offset.Y.ValueSource.Label);
    }
}
