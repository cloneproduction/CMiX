// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Specialized;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using CMiX.Studio.Avalonia.Shell.Logs;

namespace CMiX.Studio.Avalonia.Views.Shell.Logs;

// The list of all the entries of a Log. It scrolls to the newest when it opens and when an entry is added.
public partial class ListLog : UserControl
{
    private INotifyCollectionChanged? watched;

    public ListLog()
    {
        InitializeComponent();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        Watch();
        ScrollToNewest();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        StopWatch();
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (VisualRoot is null)
            return;

        StopWatch();
        Watch();
        ScrollToNewest();
    }

    private void Watch()
    {
        if (DataContext is not Log log)
            return;

        watched = log.All;
        watched.CollectionChanged += OnEntriesChanged;
    }

    private void StopWatch()
    {
        if (watched is not null)
            watched.CollectionChanged -= OnEntriesChanged;
        watched = null;
    }

    private void OnEntriesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action == NotifyCollectionChangedAction.Add)
            ScrollToNewest();
    }

    // The scroll runs after the layout, when the extent holds the new rows.
    private void ScrollToNewest() => Dispatcher.UIThread.Post(scrollLog.ScrollToEnd, DispatcherPriority.Background);

    private async void OnCopyClick(object? sender, RoutedEventArgs e)
    {
        if (sender is not Control { DataContext: LogEntry entry })
            return;

        if (TopLevel.GetTopLevel(this)?.Clipboard is { } clipboard)
            await clipboard.SetTextAsync(entry.Text);
    }
}
