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
    public void Deserialize_TheKeyLocation_LoadsTranslate()
    {
        var model = JsonSerializer.Deserialize<TransformTextureModel>(SavedText, ProjectSerializer.Options)!;

        Assert.Equal(0.3f, model.Translate.X.Value.Value);
        Assert.Equal(0.4f, model.Translate.Y.Value.Value);
    }

    [Fact]
    public void Serialize_AModel_WritesTheKeyLocation()
    {
        var model = new TransformTextureModel { Translate = ModulatableVector2Model.Of(0.3f, 0.4f) };

        var json = JsonSerializer.SerializeToNode(model, ProjectSerializer.Options)!.AsObject();

        Assert.Equal(0.3f, (float)json["Location"]!["X"]!["Value"]!["Value"]!);
        Assert.Equal(0.4f, (float)json["Location"]!["Y"]!["Value"]!["Value"]!);
        Assert.False(json.ContainsKey("Translate"));
    }

    [Fact]
    public void FromModel_OfASavedFilter_LoadsTranslate()
    {
        var filter = Create();
        filter.Translate.X.Value = 0.3f;
        filter.Translate.Y.Value = 0.4f;

        var loaded = Create();
        loaded.FromModel(filter.ToModel());

        Assert.Equal(0.3f, loaded.Translate.X.Value);
        Assert.Equal(0.4f, loaded.Translate.Y.Value);
    }

    [Fact]
    public void Label_OfTranslate_IsTranslate()
    {
        var filter = Create();

        Assert.Equal("Translate", filter.Translate.Label);
        Assert.Equal("Translate X", filter.Translate.X.ValueSource.Label);
        Assert.Equal("Translate Y", filter.Translate.Y.ValueSource.Label);
    }
}
