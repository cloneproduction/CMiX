// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using CMiX.UI.Controls.Parts;

namespace CMiX.UI.Controls.Enum
{
    public partial class ListBoxCaptioned : SelectorCaptioned
    {
        public ListBoxCaptioned()
        {
            InitializeComponent();
            var innerListBox = this.FindControl<ListBox>("innerListBox");

            innerListBox?.AddHandler(PointerPressedEvent, OnInnerPointerPressed, RoutingStrategies.Tunnel);
            Follow(innerListBox);
        }

        // A ListBoxItem selects on a right press. The right press opens the Reset menu and keeps the selection.
        private void OnInnerPointerPressed(object? sender, PointerPressedEventArgs e)
        {
            if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
                e.Handled = true;
        }
    }
}
