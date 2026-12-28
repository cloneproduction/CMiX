// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Layout;
using CMiX.UI.Popups.Frames;

namespace CMiX.Studio.Avalonia.Views.Shell.Dialogs;

// The look of every dialog: the frame of the menus, an icon, lines of text and a row of buttons at the right.
public partial class DialogFrame : UserControl
{
    public DialogFrame()
    {
        InitializeComponent();
    }

    public string IconKey
    {
        get => icon.IconKey;
        set => icon.IconKey = value;
    }

    // The title row of the frame. No title, no title row.
    public string? Title
    {
        get => PopupTitle.GetText(popupFrame);
        set => PopupTitle.SetText(popupFrame, value);
    }

    // A title that follows the language.
    public void BindTitle(IBinding title) => popupFrame.Bind(PopupTitle.TextProperty, title);

    // The classes of the row of the icon and the lines. A class of a log level colors the icon.
    public Classes MessageRowClasses => messageRow.Classes;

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
