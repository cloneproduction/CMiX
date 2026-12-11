// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;

namespace CMiX.Core.Modulation.Modulators
{
    // The tracking values of the LISA system: a position and a count.
    public class LISAModulator : TrackingModulatorBase
    {
        public LISAModulator(PartFactory parts) : base(parts)
        {
        }
    }
}
