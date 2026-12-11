// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;

namespace CMiX.Core.Tempo
{
    public class Quantize : ControlBase
    {
        public Quantize(PartFactory parts)
        {
            IsEnabled = parts.Value<bool>();
            Steps = parts.Value<int>();
        }

        public GenericValue<bool> IsEnabled { get; set; }
        public GenericValue<int> Steps { get; set; }
    }
}
