// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using CMiX.UI.Language;

namespace CMiX.Studio.Avalonia.Views.Shell.Dialogs;

// The error of a user action: the title Error, the error icon and the full text. No button: it closes as every popup.
public partial class DialogError : UserControl
{
    public DialogError()
    {
        InitializeComponent();
        frame.BindTitle(UiText.Binding("Error"));
        frame.MessageRowClasses.Add("level-error");
    }

    public string? Text
    {
        get => messageText.Text;
        set => messageText.Text = value;
    }
}
