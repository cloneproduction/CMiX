// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Popups.Input;

namespace CMiX.Studio.Avalonia.Views.Dialogs
{
    // The Preferences window: a strip of pages and one Close button.
    // It shows in a popup that keeps open on a click (PopupClose.ClosesOnClick false), so Close closes it as a pick.
    public partial class DialogPreferences : UserControl
    {
        public DialogPreferences()
        {
            InitializeComponent();
            AddHandler(InputElement.LostFocusEvent, OnKeyBoxLostFocus, RoutingStrategies.Bubble, handledEventsToo: true);
        }

        private void OnCloseClick(object? sender, RoutedEventArgs e) => PopupClose.RaisePicked(closeButton);

        // The focus goes into the popup, so Escape closes it. It is posted, so the popup is open first.
        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            Dispatcher.UIThread.Post(() => closeButton.Focus());
        }

        // A key box clears the focus after a recording. The Close button takes the focus back, so Escape still closes.
        private void OnKeyBoxLostFocus(object? sender, RoutedEventArgs e)
        {
            if (e.Source is TextBoxKeyGesture)
                Dispatcher.UIThread.Post(FocusCloseWhenNothingHasFocus);
        }

        private void FocusCloseWhenNothingHasFocus()
        {
            var focusManager = TopLevel.GetTopLevel(this)?.FocusManager;
            if (focusManager != null && focusManager.GetFocusedElement() == null)
                closeButton.Focus();
        }
    }
}
