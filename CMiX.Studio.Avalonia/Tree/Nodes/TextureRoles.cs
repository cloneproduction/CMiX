// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Texturing.Filters;

namespace CMiX.Studio.Avalonia.Tree.Nodes;

// What a texture input is for, in the words of the user. The inspector and the tree read the words here.
public static class TextureRoles
{
    public const string Glyphs = "Glyphs";
    public const string Background = "Background";
    public const string Map = "Map";
    public const string HeightMap = "Height Map";
    public const string NoiseMap = "Noise Map";
    public const string Hatch = "Hatch";
    public const string FlowMap = "Flow Map";
    public const string Alpha = "Alpha";
    public const string Match = "Match";
    public const string Other = "Other";
    public const string Mask = "Mask";
    public const string ExplodeMap = "Explode Map";
    public const string DisplacementMap = "Displacement Map";

    // The role of a filter that this table does not know.
    public const string Texture = "Texture";

    // The role of one selector of a filter.
    public static string OfSelector(TextureFilterBase filter, PrefabManager selector)
    {
        if (filter is SiftHSV sift && ReferenceEquals(selector, sift.OtherSelector))
            return Other;

        return filter switch
        {
            Ascii => Glyphs,
            BackgroundSubtraction => Background,
            Displace => Map,
            Emboss => HeightMap,
            Frost => NoiseMap,
            HatchFromTexture => Hatch,
            Kaleidoscope => Map,
            MapColor2D => Map,
            Motion => FlowMap,
            SetAlpha => Alpha,
            SiftHSV => Match,
            _ => Texture
        };
    }
}
