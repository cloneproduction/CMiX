// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using Avalonia.Controls;
using CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;
using CMiX.UI.KeyHints;

namespace CMiX.Studio.Avalonia.Views.Preview;

// The key hints of a control that shows the preview. They follow the shortcut map until Dispose, and the control keeps its last hints.
public sealed class PreviewKeyHints : IDisposable
{
    private readonly Control control;
    private readonly ShortcutMap shortcuts;

    public PreviewKeyHints(Control control, ShortcutMap shortcuts)
    {
        this.control = control;
        this.shortcuts = shortcuts;
        shortcuts.PropertyChanged += OnShortcutsChanged;
        SetHints();
    }

    public void Dispose() => shortcuts.PropertyChanged -= OnShortcutsChanged;

    private void OnShortcutsChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ShortcutMap.Gestures))
            SetHints();
    }

    private void SetHints() => KeyHintSource.SetHints(control, CreateHints());

    // Only what fits one line of a panel of the usual width.
    private IReadOnlyList<KeyHint> CreateHints()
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
