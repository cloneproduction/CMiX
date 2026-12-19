// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Threading;
using CMiX.Studio.Avalonia.Notices;

namespace CMiX.Studio.Avalonia.Views.Notices;

public partial class PanelNotices : UserControl
{
    private NoticeLog? log;

    public PanelNotices()
    {
        InitializeComponent();
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (log is not null)
            log.ErrorOfActionAdded -= OnErrorOfActionAdded;
        log = DataContext as NoticeLog;
        if (log is not null)
            log.ErrorOfActionAdded += OnErrorOfActionAdded;
    }

    // Posted after the close of a file dialog or a menu, so they do not take the focus back from the error.
    private void OnErrorOfActionAdded(object? sender, Notice notice) =>
        Dispatcher.UIThread.Post(() => ShowError(notice), DispatcherPriority.Background);

    // A new error replaces the text of an open error. The popup does not open again, so it stays where it is.
    private void ShowError(Notice notice)
    {
        dialogError.Text = notice.Text;
        if (FlyoutBase.GetAttachedFlyout(this) is { IsOpen: false })
            FlyoutBase.ShowAttachedFlyout(this);
    }
}
