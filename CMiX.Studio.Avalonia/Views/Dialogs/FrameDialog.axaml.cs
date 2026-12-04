// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Layout;

namespace CMiX.Studio.Avalonia.Views.Dialogs
{
    // The look of every dialog: the frame of the menus, an icon, lines of text and a row of buttons at the right.
    public partial class FrameDialog : UserControl
    {
        public FrameDialog()
        {
            InitializeComponent();
        }

        public string IconKey
        {
            get => icon.IconKey;
            set => icon.IconKey = value;
        }

        // The lines of text beside the icon, from top to bottom.
        public global::Avalonia.Controls.Controls Lines => linePanel.Children;

        public Button AddButton(string name, string caption)
        {
            var button = new Button
            {
                Name = name,
                Content = caption,
                MinWidth = 100,
                HorizontalContentAlignment = HorizontalAlignment.Center
            };
            buttonRow.Children.Add(button);
            return button;
        }
    }
}
