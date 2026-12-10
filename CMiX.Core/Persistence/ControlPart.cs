// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Persistence
{
    // A value, a list or a group of values that a control contains, with its name.
    public readonly record struct ControlPart(string Name, IControl Control);
}
