// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.UI.Controls.ColorRamp
{
    // One color of a gradient: the position from 0 to 1 and the color as #AARRGGBB.
    public sealed record RampStop(float Position, string Color);
}
