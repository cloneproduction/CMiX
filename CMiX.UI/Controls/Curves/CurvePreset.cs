// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;

namespace CMiX.UI.Controls.Curves
{
    // One preset curve of the menu of the editor.
    public sealed record CurvePreset(string Name, IReadOnlyList<CurvePoint> Points);
}
