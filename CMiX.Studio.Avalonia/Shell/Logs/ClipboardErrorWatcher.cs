// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Interactivity;
using CMiX.UI.Language;
using CMiX.UI.Values;

namespace CMiX.Studio.Avalonia.Shell.Logs;

// Sends the error of a clipboard that fails to the footer. The event of a control in a popup also reaches its window
// (ClipboardErrorWatcherTests).
public sealed class ClipboardErrorWatcher
{
    private readonly Log log;

    public ClipboardErrorWatcher(Log log)
    {
        this.log = log;
    }

    // The host calls this once for the main window and once for each window that the main window owns.
    public void Attach(TopLevel window) =>
        window.AddHandler(ClipboardText.FailedEvent, OnClipboardFailed, RoutingStrategies.Bubble);

    private void OnClipboardFailed(object? sender, ClipboardFailedEventArgs e) =>
        log.Error(UiText.Format("The clipboard is busy: {0}", e.Error));
}
