// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.UI.Controls.Curves
{
    // What a press does in the Time axis. Point adds, selects and moves points. The other tools stamp their shape into a grid cell.
    public enum CurveTool
    {
        Point,
        Hold,
        RampUp,
        RampDown,
        Triangle,
    }
}
