// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Input;

namespace CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;

// One key of the drawn keyboard. X and Units are in units of one letter key. Row 0 is the row of Escape.
public sealed record KeyboardKey(Key Key, string Text, double X, int Row, double Units)
{
    // Shift, Control or Alt for a modifier key, else None.
    public KeyModifiers Modifier { get; init; }

    // The height of the key in rows. The Enter key of a European keyboard has two.
    public int Rows { get; init; } = 1;
}
