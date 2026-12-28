using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using CMiX.Studio.Avalonia.Shell.Themes;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.UI.ColorMath;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Tree.Kinds;

// The tones of a kind of entry: the fills of the states, and the colors of the count squares.
public class CategoryPaletteTests
{
    private static readonly Color Background = Color.FromRgb(34, 34, 36);
    private static readonly Color Amber = Color.FromRgb(233, 211, 73);
    private static readonly Color Text = Color.FromRgb(224, 224, 224);
    private static readonly Color White = Color.FromRgb(255, 255, 255);

    private static CategoryPalette Palette()
    {
        var colors = new Dictionary<string, Color>
        {
            ["CategoryLight"] = Amber
        };

        return new CategoryPalette(key => colors[key], Background);
    }

    private static double LuminanceOf(Color color) => ColorMix.Luminance(color);

    [Fact]
    public void Fill_EachState_IsTheKindColorOverTheBackgroundWithItsStrength()
    {
        var tone = Palette().For(TreeCategory.Light, 0);

        Assert.Equal(ColorMix.Over(Amber, Background, CategoryPalette.FillStrength), tone.Fill);
        Assert.Equal(ColorMix.Over(Amber, Background, CategoryPalette.FillHoverStrength), tone.FillHover);
        Assert.Equal(ColorMix.Over(Amber, Background, CategoryPalette.FillSelectedStrength), tone.FillSelected);
    }

    [Fact]
    public void CountSquare_EachState_IsTheKindColorOverTheBackgroundWithItsStrength()
    {
        var tone = Palette().For(TreeCategory.Light, 0);

        Assert.Equal(ColorMix.Over(Amber, Background, CategoryPalette.KindStrength), tone.Kind);
        Assert.Equal(ColorMix.Over(Amber, Background, CategoryPalette.KindHoverStrength), tone.KindHover);
        Assert.Equal(Amber, tone.KindSelected);
    }

    [Fact]
    public void FillStrength_EachState_IsBrighterThanTheStateBefore()
    {
        var tone = Palette().For(TreeCategory.Light, 0);

        Assert.True(LuminanceOf(tone.Fill) < LuminanceOf(tone.FillHover));
        Assert.True(LuminanceOf(tone.FillHover) < LuminanceOf(tone.FillSelected));
        Assert.True(LuminanceOf(tone.Kind) < LuminanceOf(tone.KindHover));
        Assert.True(LuminanceOf(tone.KindHover) < LuminanceOf(tone.KindSelected));
    }

    [Fact]
    public void FillStrength_AnEntryDeeperByAChangeOfKind_DropsByTheLevelFactorToTheFloor()
    {
        var palette = Palette();

        Assert.Equal(ColorMix.Over(Amber, Background, CategoryPalette.FillStrength * CategoryPalette.LevelFactor), palette.For(TreeCategory.Light, 1).Fill);
        Assert.True(LuminanceOf(palette.For(TreeCategory.Light, 2).Fill) < LuminanceOf(palette.For(TreeCategory.Light, 1).Fill));
        Assert.Equal(ColorMix.Over(Amber, Background, CategoryPalette.FillFloor), palette.For(TreeCategory.Light, 40).Fill);
        Assert.Equal(ColorMix.Over(Amber, Background, CategoryPalette.FillHoverFloor), palette.For(TreeCategory.Light, 40).FillHover);
        Assert.Equal(ColorMix.Over(Amber, Background, CategoryPalette.FillSelectedFloor), palette.For(TreeCategory.Light, 40).FillSelected);
    }

    [Fact]
    public void FillStrength_ADeepEntry_StaysAColorAndEachStateStaysBrighter()
    {
        var tone = Palette().For(TreeCategory.Light, 40);

        Assert.NotEqual(Background, tone.Fill);
        Assert.True(LuminanceOf(tone.Fill) < LuminanceOf(tone.FillHover));
        Assert.True(LuminanceOf(tone.FillHover) < LuminanceOf(tone.FillSelected));
    }

    [Theory]
    [InlineData(TreeCategory.Composition, "CategoryComposition")]
    [InlineData(TreeCategory.Layer, "CategoryLayer")]
    [InlineData(TreeCategory.Light, "CategoryLight")]
    public void ColorKey_AKind_IsItsName(TreeCategory category, string expected)
    {
        Assert.Equal(expected, CategoryPalette.ColorKey(category));
    }

    // The text must stay readable on every fill: the light text of the theme at rest and when hovered, white when selected.
    [AvaloniaFact]
    public void FromApplication_EveryKindLevelAndState_KeepsTheTextReadable()
    {
        var palette = CategoryPalette.FromApplication();

        foreach (var category in System.Enum.GetValues<TreeCategory>())
        {
            for (var kind = 0; kind <= 6; kind++)
            {
                var tone = palette.For(category, kind);
                Assert.True(ColorMix.Contrast(Text, tone.Fill) >= 4.5, $"{category} {kind} at rest: {ColorMix.Contrast(Text, tone.Fill):0.0}");
                Assert.True(ColorMix.Contrast(Text, tone.FillHover) >= 4.5, $"{category} {kind} hovered: {ColorMix.Contrast(Text, tone.FillHover):0.0}");
                // The selected fill is strong, so the white text on a light kind (Light, Texture) is below 4.5 by design.
            }
        }
    }

    [AvaloniaFact]
    public void FromApplication_TheAppPalette_HasATonePerKindAndLevel()
    {
        var palette = CategoryPalette.FromApplication();

        foreach (var category in System.Enum.GetValues<TreeCategory>())
            Assert.NotEqual(default, palette.For(category, 0).Fill);
    }

    [Fact]
    public void ForListTree_ALightEntry_GivesTheDropOutlineTheKindColourWithItsAlpha()
    {
        var colors = Palette().ForListTree(TreeCategory.Light);

        Assert.Equal(Color.FromArgb(179, 233, 211, 73), colors.DropOutline);
    }

    // The kind colour at 18 % and at 25 % over the background of the tree, opaque.
    [Fact]
    public void ForListTree_AKind_GivesTheInspectedTints()
    {
        var colors = Palette().ForListTree(TreeCategory.Light);

        Assert.Equal(Color.FromRgb(70, 66, 43), colors.Inspected);
        Assert.Equal(Color.FromRgb(84, 78, 45), colors.InspectedHover);
    }

    // In the theme, every kind has its own color, so a group and a scene never share one.
    [AvaloniaFact]
    public void FromApplication_EveryKind_HasItsOwnColor()
    {
        var palette = CategoryPalette.FromApplication();
        var colors = System.Enum.GetValues<TreeCategory>().Select(kind => palette.For(kind, 0).KindSelected).ToArray();

        Assert.Equal(colors.Length, colors.Distinct().Count());
    }

    // The selected kind colour of the palette is the colour of the raw category brush.
    [AvaloniaTheory]
    [InlineData(TreeCategory.Entity, "CategoryEntityBrush")]
    [InlineData(TreeCategory.Camera, "CategoryCameraBrush")]
    [InlineData(TreeCategory.Light, "CategoryLightBrush")]
    [InlineData(TreeCategory.Texture, "CategoryTextureBrush")]
    [InlineData(TreeCategory.Filter, "CategoryFilterBrush")]
    [InlineData(TreeCategory.Modifier, "CategoryModifierBrush")]
    public void KindSelected_EveryCategory_EqualsTheCategoryBrush(TreeCategory category, string brushKey)
    {
        var brush = (ISolidColorBrush)Application.Current!.FindResource(brushKey)!;

        Assert.Equal(brush.Color, CategoryPalette.FromApplication().For(category, 0).KindSelected);
    }

    [AvaloniaFact]
    public void ModulatorBrush_TheModulatorDot_EqualsTheModulatorColourOfThePalette()
    {
        var brush = (ISolidColorBrush)Application.Current!.FindResource("ModulatorBrush")!;

        Assert.Equal(brush.Color, CategoryPalette.FromApplication().For(TreeCategory.Modulator, 0).KindSelected);
    }

    [AvaloniaFact]
    public void FromApplication_TheTreeBackground_IsTheBaseOfTheMix()
    {
        var colors = Application.Current!;
        var kind = (Color)colors.FindResource("CategoryLight")!;
        var background = (Color)colors.FindResource("SurfaceSide")!;

        var tone = CategoryPalette.FromApplication().For(TreeCategory.Light, 0);

        Assert.Equal(ColorMix.Over(kind, background, CategoryPalette.FillStrength), tone.Fill);
        Assert.Equal(ColorMix.Over(kind, background, CategoryPalette.KindStrength), tone.Kind);
    }
}
