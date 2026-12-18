// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;

namespace CMiX.Studio.Avalonia.Views.Windows
{
    // The Preferences window: a title bar and the pages of Preferences. Its data context is Preferences.
    public partial class WindowPreferences : Window
    {
        public WindowPreferences()
        {
            InitializeComponent();
        }

        private void OnCloseWindowClick(object? sender, RoutedEventArgs e) => Close();

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.Key != Key.Escape)
                return;

            Close();
            e.Handled = true;
        }

        private void TitleBar_PointerPressed(object? sender, PointerPressedEventArgs e)
        {
            if (e.Source is ILogical source && source.FindLogicalAncestorOfType<Button>(true) is not null)
                return;

            if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
                BeginMoveDrag(e);
        }
    }
}
