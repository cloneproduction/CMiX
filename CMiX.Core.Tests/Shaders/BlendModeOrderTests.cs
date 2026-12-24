// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Shaders;
using Xunit;

namespace CMiX.Core.Tests.Shaders;

public class BlendModeOrderTests
{
    private static readonly BlendMode[] PhotoshopModes =
    [
        BlendMode.Normal,
        BlendMode.Darken, BlendMode.Multiply, BlendMode.ColorBurn, BlendMode.LinearBurn, BlendMode.DarkerColor,
        BlendMode.Lighten, BlendMode.Screen, BlendMode.ColorDodge, BlendMode.Add, BlendMode.LighterColor,
        BlendMode.Overlay, BlendMode.SoftLight, BlendMode.HardLight, BlendMode.VividLight, BlendMode.LinearLight, BlendMode.PinLight, BlendMode.HardMix,
        BlendMode.Difference, BlendMode.Exclusion, BlendMode.Subtract, BlendMode.Divide,
        BlendMode.Hue, BlendMode.Saturation, BlendMode.Color, BlendMode.Lightness,
    ];

    private static readonly BlendMode[] OtherModes =
    [
        BlendMode.Average, BlendMode.Interpolation, BlendMode.GeometricMean, BlendMode.GrainExtract, BlendMode.GrainMerge,
        BlendMode.EasyDodge, BlendMode.EasyBurn, BlendMode.PNormA, BlendMode.SuperLight,
        BlendMode.Reflect, BlendMode.Glow, BlendMode.Freeze, BlendMode.Heat,
        BlendMode.Negation, BlendMode.AdditiveSubtractive, BlendMode.Phoenix, BlendMode.ModuloShift,
        BlendMode.Value, BlendMode.Red, BlendMode.Green, BlendMode.Blue, BlendMode.Cyan, BlendMode.Magenta, BlendMode.Yellow, BlendMode.Black,
    ];

    [Fact]
    public void All_EveryBlendMode_IsInTheOrderOnce()
    {
        Assert.Equal(Enum.GetValues<BlendMode>(), BlendModeOrder.All.Order());
    }

    [Fact]
    public void All_TheFirstModes_AreInTheOrderOfPhotoshop()
    {
        Assert.Equal(26, PhotoshopModes.Length);
        Assert.Equal(PhotoshopModes, BlendModeOrder.All.Take(PhotoshopModes.Length));
    }

    [Fact]
    public void All_TheOtherModes_ComeAfterThoseOfPhotoshop()
    {
        Assert.Equal(OtherModes, BlendModeOrder.All.Skip(PhotoshopModes.Length));
    }

    [Fact]
    public void All_TheGroupsJoined_IsTheSameOrder()
    {
        Assert.Equal(11, BlendModeOrder.Groups.Count);
        Assert.Equal(BlendModeOrder.Groups.SelectMany(group => group), BlendModeOrder.All);
    }

    [Fact]
    public void Groups_TheFirstGroup_IsNormalAlone()
    {
        Assert.Equal([BlendMode.Normal], BlendModeOrder.Groups[0]);
    }

    [Fact]
    public void Groups_TheFirstSix_AreTheGroupsOfPhotoshop()
    {
        Assert.Equal([1, 5, 5, 7, 4, 4], BlendModeOrder.Groups.Take(6).Select(group => group.Count));
        Assert.Equal(PhotoshopModes, BlendModeOrder.Groups.Take(6).SelectMany(group => group));
    }

    [Fact]
    public void GroupStarts_EveryGroupButTheFirst_GivesItsFirstMode()
    {
        Assert.Equal(
            [
                BlendMode.Darken, BlendMode.Lighten, BlendMode.Overlay, BlendMode.Difference, BlendMode.Hue,
                BlendMode.Average, BlendMode.EasyDodge, BlendMode.Reflect, BlendMode.Negation, BlendMode.Value,
            ],
            BlendModeOrder.GroupStarts);
    }
}
