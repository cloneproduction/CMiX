// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Curves;
using CMiX.Core.Presets;

namespace CMiX.Core.Texturing.Filters
{
    // The factory presets of ColorCurves: the default, then each tone curve of CurvePresets on Master.
    public static class ColorCurvesPresets
    {
        public static IReadOnlyList<Preset> All()
        {
            var presets = new List<Preset> { Preset.Named("Default", new ColorCurvesModel()) };
            foreach (var tone in CurvePresets.Tone)
                presets.Add(Preset.Named(tone.Name, new ColorCurvesModel { Master = new GenericValueModel<Curve>(tone.Curve) }));
            return presets;
        }
    }
}
