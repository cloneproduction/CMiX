// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Threading;
using CMiX.Studio.Avalonia.ViewModels;

namespace CMiX.Studio.Avalonia.Views.Menus
{
    public partial class MenuMain : UserControl
    {
        private MainMenu? menu;

        public MenuMain()
        {
            InitializeComponent();
        }

        protected override void OnDataContextChanged(EventArgs e)
        {
            base.OnDataContextChanged(e);
            if (menu != null)
            {
                menu.AboutRequested -= OnAboutRequested;
                menu.Preferences.OpenRequested -= OnPreferencesOpenRequested;
            }
            menu = DataContext as MainMenu;
            if (menu != null)
            {
                menu.AboutRequested += OnAboutRequested;
                menu.Preferences.OpenRequested += OnPreferencesOpenRequested;
            }
        }

        // Posted after the close of the menu, so the menu does not take the focus back from the About screen.
        private void OnAboutRequested(object? sender, EventArgs e) =>
            Dispatcher.UIThread.Post(() => FlyoutBase.ShowAttachedFlyout(this), DispatcherPriority.Background);

        // Posted after the close of the menu, as the About screen.
        private void OnPreferencesOpenRequested(object? sender, EventArgs e) =>
            Dispatcher.UIThread.Post(() => FlyoutBase.ShowAttachedFlyout(preferencesHost), DispatcherPriority.Background);
    }
}
