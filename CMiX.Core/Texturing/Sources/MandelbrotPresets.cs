// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Presets;

namespace CMiX.Core.Texturing.Sources
{
    // The factory presets of Mandelbrot. The one preset has the name of the old node. Zoom 10 is the old default Zoom 0.5.
    public static class MandelbrotPresets
    {
        public static IReadOnlyList<Preset> All() => new[]
        {
            Preset.Named("AddonMandelbrot", new MandelbrotModel()),
        };
    }
}
