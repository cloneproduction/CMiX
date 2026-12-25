// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.Json;
using CMiX.Core.Persistence;
using CMiX.Core.Texturing.Filters;
using CMiX.Foundation.BaseControls;
using Xunit;

namespace CMiX.Core.Tests.Texturing.Filters;

// A renamed value of a filter keeps its old key in a project file and in a preset.
public class FilterLegacyKeyTests
{
    private const string SavedSelector = """{ "ManagerData": { "SelectedIndex": 3 } }""";

    private static TModel Load<TModel>(string key, string value) =>
        JsonSerializer.Deserialize<TModel>($$"""{ "{{key}}": {{value}} }""", ProjectSerializer.Options)!;

    [Fact]
    public void Deserialize_TheKeyTextureSelectorOfAscii_LoadsGlyphsSelector()
    {
        Assert.Equal(3, Load<AsciiModel>("TextureSelector", SavedSelector).GlyphsSelector.ManagerData.SelectedIndex);
    }

    [Fact]
    public void Deserialize_TheKeyTextureSelectorOfDisplace_LoadsMapSelector()
    {
        Assert.Equal(3, Load<DisplaceModel>("TextureSelector", SavedSelector).MapSelector.ManagerData.SelectedIndex);
    }

    [Fact]
    public void Deserialize_TheKeyTextureSelectorOfSetAlpha_LoadsAlphaSelector()
    {
        Assert.Equal(3, Load<SetAlphaModel>("TextureSelector", SavedSelector).AlphaSelector.ManagerData.SelectedIndex);
    }

    [Fact]
    public void Deserialize_TheKeyMapTextureSelectorOfMapColor2D_LoadsMapSelector()
    {
        Assert.Equal(3, Load<MapColor2DModel>("MapTextureSelector", SavedSelector).MapSelector.ManagerData.SelectedIndex);
    }

    [Fact]
    public void Deserialize_TheKeyMatchTextureSelectorOfSiftHSV_LoadsMatchSelector()
    {
        Assert.Equal(3, Load<SiftHSVModel>("MatchTextureSelector", SavedSelector).MatchSelector.ManagerData.SelectedIndex);
    }

    [Fact]
    public void Deserialize_TheKeyOtherTextureSelectorOfSiftHSV_LoadsOtherSelector()
    {
        Assert.Equal(3, Load<SiftHSVModel>("OtherTextureSelector", SavedSelector).OtherSelector.ManagerData.SelectedIndex);
    }

    [Fact]
    public void Deserialize_TheKeyInvertChannelSelectorOfInvert_LoadsChannel()
    {
        var savedChannel = JsonSerializer.Serialize(new GenericValueModel<InvertChannel>(InvertChannel.Hue), ProjectSerializer.Options);

        Assert.Equal(InvertChannel.Hue, Load<InvertModel>("InvertChannelSelector", savedChannel).Channel.Value);
    }

    [Fact]
    public void Deserialize_TheKeyGreyScaleOfGrain_LoadsGrayscale()
    {
        Assert.Equal(0.3f, Load<GrainModel>("GreyScale", """{ "Value": { "Value": 0.3 } }""").Grayscale.Value.Value);
    }
}
