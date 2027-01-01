// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Headless.XUnit;
using CMiX.Core;
using CMiX.Core.Assets.Mesh;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Rendering.Lights;
using CMiX.Core.Text;
using CMiX.Core.Texturing;
using CMiX.Hap.Playback;
using CMiX.Studio.Avalonia.Preview.Guides;
using CMiX.Studio.Avalonia.Shell.Themes;
using CMiX.UI.Themes;
using VL.Lib.Mathematics;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Themes;

public class StudioIconsTests
{
    [AvaloniaFact]
    public void Register_EveryValueOfTextHorizontalAlignment_HasARegisteredIcon()
    {
        AssertEveryValueHasAnIcon<TextHorizontalAlignment>();
    }

    [AvaloniaFact]
    public void Register_EveryValueOfTextAlignment_HasARegisteredIcon()
    {
        AssertEveryValueHasAnIcon<TextAlignment>();
    }

    [AvaloniaFact]
    public void Register_EveryValueOfParagraphAlignment_HasARegisteredIcon()
    {
        AssertEveryValueHasAnIcon<ParagraphAlignment>();
    }

    [AvaloniaFact]
    public void Register_EveryValueOfTextAnchor_HasARegisteredIcon()
    {
        AssertEveryValueHasAnIcon<TextAnchor>();
    }

    [AvaloniaFact]
    public void Register_EveryValueOfMeshType_HasARegisteredIcon()
    {
        AssertEveryValueHasAnIcon<MeshType>();
    }

    [AvaloniaFact]
    public void Register_EveryValueOfStepDirection_HasARegisteredIcon()
    {
        AssertEveryValueHasAnIcon<StepDirection>();
    }

    [AvaloniaFact]
    public void Register_EveryValueOfPreviewGuide_HasARegisteredIcon()
    {
        AssertEveryValueHasAnIcon<PreviewGuide>();
    }

    [AvaloniaFact]
    public void Register_EveryValueOfTweenerTransition_HasItsOwnPathInTheLiveArea()
    {
        AssertEveryValueHasItsOwnPath<TweenerTransition>();
    }

    [AvaloniaFact]
    public void Register_EveryValueOfTweenerMode_HasItsOwnPathInTheLiveArea()
    {
        AssertEveryValueHasItsOwnPath<TweenerMode>();
    }

    [AvaloniaFact]
    public void Register_EveryValueOfWaveType_HasARegisteredIcon()
    {
        AssertEveryValueHasAnIcon<WaveType>();
    }

    [AvaloniaFact]
    public void Register_EveryValueOfLightType_HasARegisteredIcon()
    {
        AssertEveryValueHasAnIcon<LightType>();
    }

    [AvaloniaFact]
    public void Register_EveryValueOfPlayMode_HasARegisteredIcon()
    {
        AssertEveryValueHasAnIcon<PlayMode>();
    }

    [AvaloniaFact]
    public void Register_EveryValueOfPlayDirection_HasARegisteredIcon()
    {
        AssertEveryValueHasAnIcon<PlayDirection>();
    }

    [AvaloniaFact]
    public void Register_EveryValueOfTextureAddressMode_HasItsOwnPathInTheLiveArea()
    {
        AssertEveryValueHasItsOwnPath<TextureAddressMode>();
    }

    // The middle of a line is filled, and the opening beside it is not.
    [AvaloniaTheory]
    [InlineData(PreviewGuide.GoldenRatio, 10, 6, 6, 6)]
    [InlineData(PreviewGuide.InnerSquares, 10, 12, 6, 12)]
    [InlineData(PreviewGuide.Diagonals, 12, 12, 12, 7)]
    [InlineData(PreviewGuide.DynamicSymmetry, 3, 12, 12, 8)]
    [InlineData(PreviewGuide.Radial, 12, 7, 17, 12)]
    public void Register_AGuideWithAPath_FillsItsLinesAndNotItsOpenings(PreviewGuide guide, double lineX, double lineY, double openX, double openY)
    {
        StudioIcons.Register();

        var geometry = Icons.GeometryOf(Icons.KeyOfValue(guide));

        Assert.True(geometry.FillContains(new Point(lineX, lineY)));
        Assert.False(geometry.FillContains(new Point(openX, openY)));
        AssertInTheLiveArea(guide);
    }

    private static void AssertInTheLiveArea(Enum value)
    {
        var bounds = Icons.GeometryOf(Icons.KeyOfValue(value)).Bounds;
        Assert.True(new Rect(1.9, 1.9, 20.2, 20.2).Contains(bounds), $"{value} is outside the live area: {bounds}.");
    }

    private static void AssertEveryValueHasItsOwnPath<T>() where T : struct, Enum
    {
        AssertEveryValueHasAnIcon<T>();

        var values = Enum.GetValues<T>();
        Assert.All(values, value => AssertInTheLiveArea(value));
        Assert.Equal(values.Length, values.Select(value => Icons.Geometries[Icons.KeyOfValue(value)]).Distinct().Count());
    }

    private static void AssertEveryValueHasAnIcon<T>() where T : struct, Enum
    {
        StudioIcons.Register();

        foreach (var value in Enum.GetValues<T>())
        {
            Assert.True(Icons.HasValueIcon(value), $"{typeof(T).Name}.{value} has no icon.");
            Assert.True(Icons.Contains(Icons.KeyOfValue(value)), $"{typeof(T).Name}.{value} has an unknown key.");
        }
    }
}
