// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using CMiX.UI.Language;

namespace CMiX.Studio.Avalonia.Views.Shell.Dialogs;

// The About screen: the name and the version of CMiX, the credits and one Close button.
// It shows in a popup, so a click on Close closes the popup (see PopupClose).
public partial class DialogAbout : UserControl
{
    private readonly Button closeButton;

    public DialogAbout()
    {
        InitializeComponent();
        versionRun.Text = VersionOf(typeof(DialogAbout).Assembly);
        closeButton = frame.AddButton("CloseButton", "Close");
        closeButton.Bind(ContentControl.ContentProperty, UiText.Binding("Close"));
    }

    // The version without the build metadata, for example v1.0.0.
    public static string VersionOf(Assembly assembly)
    {
        var informational = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (!string.IsNullOrEmpty(informational))
            return "v" + informational.Split('+')[0];

        return "v" + assembly.GetName().Version?.ToString(3);
    }

    // The focus goes into the popup, so Escape closes it. It is posted, so the popup is open first.
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        Dispatcher.UIThread.Post(() => closeButton.Focus());
    }
}
