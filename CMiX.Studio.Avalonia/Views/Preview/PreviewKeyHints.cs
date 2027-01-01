// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;
using CMiX.UI.KeyHints;

namespace CMiX.Studio.Avalonia.Views.Preview;

// A gesture comes from the shortcut map, so a changed key shows correctly. Only what fits one line of a panel of the usual width.
public static class PreviewKeyHints
{
    public static IReadOnlyList<KeyHint> For(ShortcutMap shortcuts)
    {
        KeyHint?[] hints =
        [
            KeyHint.Of("fit", shortcuts[ShortcutCommands.PreviewFit]),
            KeyHint.Of("fill", shortcuts[ShortcutCommands.PreviewFill]),
            KeyHint.Of("zoom", shortcuts[ShortcutCommands.PreviewZoomIn], shortcuts[ShortcutCommands.PreviewZoomOut]),
            KeyHint.Of("preview", shortcuts[ShortcutCommands.PreviewShowPreview]),
            KeyHint.Of("output 1", shortcuts[ShortcutCommands.PreviewShowOutput(1)])
        ];

        return hints.OfType<KeyHint>().ToList();
    }
}
