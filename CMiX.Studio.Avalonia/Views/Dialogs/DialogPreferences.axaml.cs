// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;

namespace CMiX.Studio.Avalonia.Views.Dialogs
{
    // The Preferences window: a strip of pages and one Close button.
    // It shows in a popup, so a click on Close closes the popup (see PopupClose).
    public partial class DialogPreferences : UserControl
    {
        public DialogPreferences()
        {
            InitializeComponent();
        }

        // The focus goes into the popup, so Escape closes it. It is posted, so the popup is open first.
        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            Dispatcher.UIThread.Post(() => closeButton.Focus());
        }
    }
}
