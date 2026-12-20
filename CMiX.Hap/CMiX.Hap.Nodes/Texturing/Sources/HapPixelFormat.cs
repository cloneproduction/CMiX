// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Codec;
using Stride.Graphics;

namespace CMiX.Engine.Texturing.Sources;

// The Stride format of each plane, from the color table of the plan.
// The color planes of Hap, Hap Alpha and Hap R are sRGB: the sampler decodes them to linear.
internal static class HapPixelFormat
{
    public static PixelFormat Of(HapFrameLayout layout, int planeIndex)
    {
        var format = layout.PlaneFormat(planeIndex);
        switch (format)
        {
            case HapTextureFormat.BC1:
                return PixelFormat.BC1_UNorm_SRgb;
            case HapTextureFormat.BC3:
                return Bc3Of(layout.ColorMode);
            case HapTextureFormat.BC4:
                return PixelFormat.BC4_UNorm;
            case HapTextureFormat.BC6HUnsigned:
                return PixelFormat.BC6H_Uf16;
            case HapTextureFormat.BC6HSigned:
                return PixelFormat.BC6H_Sf16;
            case HapTextureFormat.BC7:
                return PixelFormat.BC7_UNorm_SRgb;
        }
        throw new ArgumentOutOfRangeException(nameof(planeIndex), format, "Unknown HAP texture format.");
    }

    // Hap Q stores YCoCg in BC3. The shader converts it, so the texture is not sRGB.
    private static PixelFormat Bc3Of(HapColorMode colorMode)
    {
        if (colorMode == HapColorMode.None)
            return PixelFormat.BC3_UNorm_SRgb;
        return PixelFormat.BC3_UNorm;
    }
}
