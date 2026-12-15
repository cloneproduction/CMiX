// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Curves;
using CMiX.Core.Presets;

namespace CMiX.Core.Texturing.Filters
{
    // The factory presets of ColorCurves: the default, then each tone curve of CurvePresets on Master.
    // A tone curve that is the straight line gives the default again, so it is not in the list.
    public static class ColorCurvesPresets
    {
        public static IReadOnlyList<Preset> All()
        {
            var presets = new List<Preset> { Preset.Named("Default", new ColorCurvesModel()) };
            foreach (var tone in CurvePresets.Tone)
            {
                if (tone.Curve.Equals(Curve.Identity()))
                    continue;

                presets.Add(Preset.Named(tone.Name, new ColorCurvesModel { Master = new GenericValueModel<Curve>(tone.Curve) }));
            }
            return presets;
        }
    }
}
