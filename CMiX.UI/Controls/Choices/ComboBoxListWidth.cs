// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;

namespace CMiX.UI.Controls.Choices
{
    // The list of a ComboBox is as wide as the box. A theme sets FollowsBoxWidth to false to give the list the width of a popup under a button (see PopupWidth).
    public static class ComboBoxListWidth
    {
        public static readonly AttachedProperty<bool> FollowsBoxWidthProperty =
            AvaloniaProperty.RegisterAttached<ComboBox, bool>("FollowsBoxWidth", typeof(ComboBoxListWidth), true);

        public static bool GetFollowsBoxWidth(ComboBox comboBox) => comboBox.GetValue(FollowsBoxWidthProperty);
        public static void SetFollowsBoxWidth(ComboBox comboBox, bool value) => comboBox.SetValue(FollowsBoxWidthProperty, value);
    }
}
