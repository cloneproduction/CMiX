// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Codec;

// Maps the four character codec tag of a video track to its HAP type.
internal static class HapCodecTag
{
    public static bool TryParse(string tag, out HapType type)
    {
        switch (tag)
        {
            case "Hap1":
                type = HapType.Hap;
                return true;
            case "Hap5":
                type = HapType.HapAlpha;
                return true;
            case "HapY":
                type = HapType.HapQ;
                return true;
            case "HapM":
                type = HapType.HapQAlpha;
                return true;
            case "HapA":
                type = HapType.HapAlphaOnly;
                return true;
            case "Hap7":
                type = HapType.HapR;
                return true;
            case "HapH":
                type = HapType.HapHdr;
                return true;
        }
        type = default;
        return false;
    }
}
