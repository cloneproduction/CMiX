// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;

namespace CMiX.UI.Controls.Steps
{
    // One preset pattern of the menu of the step editor.
    public sealed record StepPatternPreset(string Name, IReadOnlyList<float> Values);
}
