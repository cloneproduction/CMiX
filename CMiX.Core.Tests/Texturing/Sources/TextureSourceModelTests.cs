// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.Json;
using CMiX.Core.Persistence;
using CMiX.Core.Texturing.Sources;
using CMiX.Foundation;
using CMiX.Foundation.BaseControls;
using Xunit;

namespace CMiX.Core.Tests.Texturing.Sources;

public class TextureSourceModelTests
{
    private static readonly string[] SharedKeys =
    [
        "$type", "ID", "Name", "Hidden", "Solo",
        "Compositing", "Mask", "TextureModifierManager", "ModifierManager", "SelectedOutput", "ModulatorManager",
    ];

    [Theory]
    [InlineData(typeof(ImageModel), "AssetSelector")]
    [InlineData(typeof(VideoPlayerModel), "DoSeek", "SeekTarget", "Playing", "Speed", "Volume", "PlayMode", "Direction", "FPS", "AssetSelector")]
    [InlineData(typeof(VideoInModel), "Resolution")]
    [InlineData(typeof(TouchBlobModel), "TextureResolution", "Size", "Color", "Background")]
    [InlineData(typeof(TypeWriterModel), "StringControl", "FontColor", "BackgroundColor", "TextureResolution", "Position", "FontSize", "FontFamily", "Style")]
    public void Serialize_OfAMediaModel_WritesTheKeysOfTheProjectFile(Type type, params string[] ownKeys)
    {
        var model = (IControlModel)Activator.CreateInstance(type)!;

        using var json = JsonDocument.Parse(JsonSerializer.Serialize(model, ProjectSerializer.Options));

        var keys = json.RootElement.EnumerateObject().Select(property => property.Name);
        Assert.Equal(SharedKeys.Concat(ownKeys).Order(), keys.Order());
        Assert.Equal(type.FullName, json.RootElement.GetProperty("$type").GetString());
    }

    [Theory]
    [InlineData(typeof(NoiseModel), nameof(NoiseModel.ColorA))]
    [InlineData(typeof(PlasmaModel), nameof(PlasmaModel.ColorA))]
    [InlineData(typeof(VoronoiseModel), nameof(VoronoiseModel.ColorA))]
    [InlineData(typeof(VoronoiModel), nameof(VoronoiModel.ColorB))]
    public void New_OfASourceModel_StartsTheColorWithSolidBlack(Type type, string name)
    {
        var model = Activator.CreateInstance(type);

        var color = (GenericValueModel<string>)type.GetProperty(name)!.GetValue(model)!;

        Assert.Equal("#FF000000", color.Value);
    }
}
