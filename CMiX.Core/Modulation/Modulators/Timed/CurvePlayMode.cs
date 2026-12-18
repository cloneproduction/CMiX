// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Modulation.Modulators
{
    // How a Curve modulator plays its curve: again on each beat length, or one time after Play.
    public enum CurvePlayMode
    {
        Loop,
        Once
    }
}
