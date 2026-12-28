// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Input;

namespace CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;

// The modifiers of one more shortcut of a drawn key.
public sealed record ShortcutMark(bool HasControl, bool HasShift, bool HasAlt)
{
    public static ShortcutMark Of(KeyModifiers modifiers) =>
        new(modifiers.HasFlag(KeyModifiers.Control), modifiers.HasFlag(KeyModifiers.Shift), modifiers.HasFlag(KeyModifiers.Alt));
}
