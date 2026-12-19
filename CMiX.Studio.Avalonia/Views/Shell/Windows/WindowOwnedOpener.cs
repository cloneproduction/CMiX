// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia.Controls;
using Avalonia.Threading;

namespace CMiX.Studio.Avalonia.Views.Shell.Windows;

// Shows one owned window of a kind. When it is open, it comes to the front.
public sealed class WindowOwnedOpener
{
    private WindowOwned? window;

    // Posted after the close of a menu, so the menu does not take the focus back from the window.
    // The factory gives no window when there is nothing to show.
    public void Open(Window owner, Func<WindowOwned?> create) =>
        Dispatcher.UIThread.Post(() => Show(owner, create), DispatcherPriority.Background);

    private void Show(Window owner, Func<WindowOwned?> create)
    {
        if (window is not null)
        {
            window.Activate();
            return;
        }

        window = create();
        if (window is null)
            return;

        window.Closed += OnClosed;
        window.Show(owner);
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        if (window is not null)
            window.Closed -= OnClosed;
        window = null;
    }
}
