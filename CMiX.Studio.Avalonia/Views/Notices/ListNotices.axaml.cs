// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Specialized;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using CMiX.Studio.Avalonia.Notices;

namespace CMiX.Studio.Avalonia.Views.Notices;

// The list of all the notices of a NoticeLog. It scrolls to the newest when it opens and when a notice is added.
public partial class ListNotices : UserControl
{
    private INotifyCollectionChanged? watched;

    public ListNotices()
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
        if (DataContext is not NoticeLog log)
            return;

        watched = log.All;
        watched.CollectionChanged += OnNoticesChanged;
    }

    private void StopWatch()
    {
        if (watched is not null)
            watched.CollectionChanged -= OnNoticesChanged;
        watched = null;
    }

    private void OnNoticesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action == NotifyCollectionChangedAction.Add)
            ScrollToNewest();
    }

    // The scroll runs after the layout, when the extent holds the new rows.
    private void ScrollToNewest() => Dispatcher.UIThread.Post(scrollNotices.ScrollToEnd, DispatcherPriority.Background);

    private async void OnCopyClick(object? sender, RoutedEventArgs e)
    {
        if (sender is not Control { DataContext: Notice notice })
            return;

        if (TopLevel.GetTopLevel(this)?.Clipboard is { } clipboard)
            await clipboard.SetTextAsync(notice.Text);
    }
}
