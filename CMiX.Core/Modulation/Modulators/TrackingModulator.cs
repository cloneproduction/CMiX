// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;

namespace CMiX.Core.Modulation.Modulators
{
    public class TrackingModulator : TrackingModulatorBase
    {
        public TrackingModulator(GenericValue<int> count,
                                 GenericValue<float> x,
                                 GenericValue<float> y,
                                 FloatRange xRange,
                                 FloatRange yRange)
            : base(count, x, y, xRange, yRange)
        {
        }
    }
}
