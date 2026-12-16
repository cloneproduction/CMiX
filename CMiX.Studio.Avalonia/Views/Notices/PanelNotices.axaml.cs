// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Interactivity;
using CMiX.Studio.Avalonia.Notices;

namespace CMiX.Studio.Avalonia.Views.Notices
{
    public partial class PanelNotices : UserControl
    {
        public PanelNotices()
        {
            InitializeComponent();
            toggleLatest.IsCheckedChanged += OnLatestToggled;
        }

        // The user opened the log: the footer shows no latest notice.
        private void OnLatestToggled(object? sender, RoutedEventArgs e)
        {
            if (toggleLatest.IsChecked == true && DataContext is NoticeLog log)
                log.ClearLatest();
        }
    }
}
