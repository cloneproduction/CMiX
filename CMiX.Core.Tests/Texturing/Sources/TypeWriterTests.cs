// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.Json;
using CMiX.Core.Factories;
using CMiX.Core.Persistence;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing.Sources;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests.Texturing.Sources;

public class TypeWriterTests
{
    [Fact]
    public void Create_ATypeWriter_LabelsEveryValue()
    {
        var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();

        var source = (TypeWriter)factory.Create(typeof(TypeWriter));

        Assert.Equal("Text", source.Text.Label);
        Assert.Equal("Font Family", source.FontFamily.Label);
        Assert.Equal("Font Size", source.FontSize.Label);
        Assert.Equal("Style", source.Style.Label);
        Assert.Equal("Font Color", source.FontColor.Label);
        Assert.Equal("Background Color", source.BackgroundColor.Label);
    }

    [Fact]
    public void Deserialize_TheKeyStringControl_LoadsText()
    {
        var model = JsonSerializer.Deserialize<TypeWriterModel>("""{ "StringControl": { "Value": "Hello" } }""", ProjectSerializer.Options)!;

        Assert.Equal("Hello", model.Text.Value);
    }

    [Fact]
    public void Serialize_ATypeWriterModel_WritesTextUnderTheKeyStringControl()
    {
        var model = new TypeWriterModel { Text = new("Hello") };

        using var json = JsonDocument.Parse(JsonSerializer.Serialize(model, ProjectSerializer.Options));

        Assert.Equal("Hello", json.RootElement.GetProperty("StringControl").GetProperty("Value").GetString());
        Assert.False(json.RootElement.TryGetProperty("Text", out _));
    }
}
