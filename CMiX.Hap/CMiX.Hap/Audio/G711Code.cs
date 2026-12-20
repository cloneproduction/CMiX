// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Audio;

// The float value of a G.711 code, A-law and mu-law, from -1 to 1. The value is computed at each call: no table.
internal static class G711Code
{
    private const float Scale = 1f / 32768f;

    public static float ALawToFloat(byte code) => ALawToLinear(code) * Scale;

    public static float MuLawToFloat(byte code) => MuLawToLinear(code) * Scale;

    // ITU-T G.711 A-law to 16 bit linear.
    private static int ALawToLinear(int code)
    {
        var value = code ^ 0x55;
        var linear = (value & 0x0F) << 4;
        var segment = (value & 0x70) >> 4;
        if (segment == 0)
            linear += 8;
        else
            linear = (linear + 0x108) << (segment - 1);
        if ((value & 0x80) != 0)
            return linear;
        return -linear;
    }

    // ITU-T G.711 mu-law to 16 bit linear.
    private static int MuLawToLinear(int code)
    {
        var value = ~code;
        var linear = (((value & 0x0F) << 3) + 0x84) << ((value & 0x70) >> 4);
        if ((value & 0x80) != 0)
            return 0x84 - linear;
        return linear - 0x84;
    }
}
