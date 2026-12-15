// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Curves
{
    // The texels of the strip that the Curves filter reads: one row of width texels, R G B A floats each.
    // Master acts first on R, G and B. Alpha has its own curve only.
    public static class CurveStrip
    {
        public static IReadOnlyList<float> Floats(Curve master, Curve red, Curve green, Curve blue, Curve alpha, int width)
        {
            var floats = new float[width * 4];
            for (var i = 0; i < width; i++)
            {
                var x = 0f;
                if (width > 1)
                    x = i / (float)(width - 1);

                var tone = CurveMath.ToneAt(master, x);
                floats[i * 4] = CurveMath.ToneAt(red, tone);
                floats[i * 4 + 1] = CurveMath.ToneAt(green, tone);
                floats[i * 4 + 2] = CurveMath.ToneAt(blue, tone);
                floats[i * 4 + 3] = CurveMath.ToneAt(alpha, x);
            }

            return floats;
        }
    }
}
