// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Networking;

namespace CMiX.Studio.Avalonia.Views.Networking
{
    // The Redis connection of the sync peer: the edit boxes, Connect and Revert.
    // The first show loads the saved values. A later show keeps the typed values.
    public partial class SettingsSyncConnection : UserControl
    {
        public SettingsSyncConnection()
        {
            InitializeComponent();
        }

        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            LoadOnceWhenShown();
        }

        protected override void OnDataContextChanged(EventArgs e)
        {
            base.OnDataContextChanged(e);
            LoadOnceWhenShown();
        }

        private void LoadOnceWhenShown()
        {
            if (this.IsAttachedToVisualTree() && DataContext is SyncSetup setup)
                setup.LoadConnectionOnce();
        }
    }
}
