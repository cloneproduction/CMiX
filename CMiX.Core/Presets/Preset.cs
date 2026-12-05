// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Presets
{
    // A named model that a filter is applied from.
    public sealed record Preset(string Name, IControlModel Model);
}
