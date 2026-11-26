// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Threading;

namespace CMiX.Studio.Avalonia.Views
{
    public partial class TabSettings : UserControl
    {
        public TabSettings()
        {
            InitializeComponent();
        }

        // The Shortcuts section opens. It comes into view after the layout, when the tab and the section have their size.
        public void ShowShortcuts()
        {
            shortcutsExpander.IsExpanded = true;
            Dispatcher.UIThread.Post(() => shortcutsExpander.BringIntoView(), DispatcherPriority.Background);
        }
    }
}
