// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.ComponentModel;
using CMiX.Core.Compositing;
using CMiX.Core.Factories;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Prefabs;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using CMiX.Hap.Playback;
using CMiX.Shaders;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests.Factories;

public class TypeDisplayNameTests
{
    [DisplayName("Grid")]
    private class NamedPattern { }

    private class PlainPattern { }

    [Fact]
    public void Of_ATypeWithADisplayName_GivesTheDisplayName()
    {
        Assert.Equal("Grid", TypeDisplayName.Of(typeof(NamedPattern)));
    }

    [Fact]
    public void Of_ATypeWithNoDisplayName_GivesItsNameWithSpaces()
    {
        Assert.Equal("Plain Pattern", TypeDisplayName.Of(typeof(PlainPattern)));
    }

    [Theory]
    [InlineData(typeof(Blur), "Blur")]
    [InlineData(typeof(GridPattern), "Grid")]
    [InlineData(typeof(Layer), "Scene")]
    [InlineData(typeof(Composition), "Group")]
    [InlineData(typeof(BubbleNoise), "Bubble Noise")]
    [InlineData(typeof(RandomModulator), "Random Modulator")]
    [InlineData(typeof(TranslateModifier), "Translate Modifier")]
    [InlineData(typeof(ComposableVisibilityModifier), "Visibility Modifier")]
    public void DefaultNameOf_AType_GivesTheNameOfANewItem(Type type, string expected)
    {
        var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();

        Assert.Equal(expected, TypeDisplayName.DefaultNameOf(type));
        Assert.Equal(expected, ((IPrefab)factory.Create(type)).Name.Value);
    }

    [Theory]
    [InlineData(TransferCurve.SRgb, "sRGB")]
    [InlineData(BlendMode.PNormA, "P-Norm A")]
    [InlineData(SampleMode.CubicBSpline, "Cubic B-Spline")]
    [InlineData(SampleMode.CubicCatmullRom, "Cubic Catmull-Rom")]
    [InlineData(VoronoiOutput.CellId, "Cell ID")]
    [InlineData(LomographKind.BlackWhite, "Black & White")]
    [InlineData(LomographKind.E6C41, "E-6 in C-41")]
    [InlineData(ToneMappingChannelCurve.FilmicAlu, "Filmic ALU")]
    [InlineData(Read.OklabL, "Oklab Lightness")]
    [InlineData(PlayMode.PlayOnceAndEject, "Once Then Eject")]
    [InlineData(PlayMode.PlayOnceAndHold, "Once Then Hold")]
    public void OfValue_AValueWithADescription_GivesTheDescription(Enum value, string expected)
    {
        Assert.Equal(expected, TypeDisplayName.OfValue(value));
    }

    [Theory]
    [InlineData(BlendMode.ColorBurn, "Color Burn")]
    [InlineData(PlayMode.PingPong, "Ping Pong")]
    [InlineData((BlendMode)999, "999")]
    public void OfValue_AValueWithNoDescription_GivesItsNameWithSpaces(Enum value, string expected)
    {
        Assert.Equal(expected, TypeDisplayName.OfValue(value));
    }

    [Theory]
    [InlineData("BubbleNoise", "Bubble Noise")]
    [InlineData("ColorBurn", "Color Burn")]
    [InlineData("SoftLight", "Soft Light")]
    [InlineData("AdditiveSubtractive", "Additive Subtractive")]
    [InlineData("PNormA", "P Norm A")]
    [InlineData("RGB", "RGB")]
    [InlineData("LinearRGB", "Linear RGB")]
    [InlineData("Texcoord0", "Texcoord 0")]
    public void PascalCaseToDisplay_AName_PutsASpaceBetweenItsWords(string name, string expected)
    {
        Assert.Equal(expected, TypeDisplayName.PascalCaseToDisplay(name));
    }
}
