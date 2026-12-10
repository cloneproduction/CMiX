// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;

namespace CMiX.Core.Animations
{
    public class Quantize : ControlBase
    {
        public Quantize(GenericValue<bool> isEnabled,
                        GenericValue<int> steps)
        {
            IsEnabled = isEnabled;
            Steps = steps;
        }

        public GenericValue<bool> IsEnabled { get; set; }
        public GenericValue<int> Steps { get; set; }
    }
}
