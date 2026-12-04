// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;

namespace CMiX.UI.Gallery
{
    public partial class App : Application
    {
        public override void Initialize()
        {
            AvaloniaXamlLoader.Load(this);
            CMiX.UI.Popups.OutsideClick.Install();
            // A TextBox with the focus ends the typing on a press (see CancelOnRightClick).
            CMiX.UI.Interaction.CancelOnRightClick.InstallForEveryTextBox();
            CMiX.UI.Popups.PopupPressDrag.Install();
            CMiX.UI.Popups.PopupMove.Install();
        }

        public override void OnFrameworkInitializationCompleted()
        {
            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
                desktop.MainWindow = new MainWindow();

            base.OnFrameworkInitializationCompleted();
        }
    }
}
