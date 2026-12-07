// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.ViewModels;
using CMiX.Studio.Avalonia.Views.Dialogs;
using CMiX.Studio.Avalonia.Views.Windows;
using CMiX.UI.Controls.Buttons;
using CMiX.UI.Controls.Parts;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Windows
{
    // The Preferences window: a title bar with the icon Settings, the text Preferences and a Close button, and the pages of Preferences.
    public class WindowPreferencesTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private (Preferences Preferences, WindowPreferences Window) Show()
        {
            var preferences = TestServiceProviderFactory.Create().GetRequiredService<Preferences>();
            var owner = windows.Add(new Window { Width = 1000, Height = 800 });
            owner.Show();
            var window = windows.Add(new WindowPreferences { DataContext = preferences });
            window.Show(owner);
            TestServiceProviderFactory.Pump();
            return (preferences, window);
        }

        private static Border TitleBar(WindowPreferences window) =>
            window.GetVisualDescendants().OfType<Border>().Single(border => border.Name == "titleBar");

        private static bool ClosesOn(WindowPreferences window, Action action)
        {
            var closed = false;
            window.Closed += (_, _) => closed = true;
            action();
            Dispatcher.UIThread.RunJobs();
            return closed;
        }

        [AvaloniaFact]
        public void Show_TheTitleBar_ShowsTheIconSettingsAndTheTextPreferences()
        {
            var (_, window) = Show();

            var title = TitleBar(window).GetVisualDescendants().OfType<ContentIconName>().Single();
            var icon = title.GetVisualDescendants().OfType<AppIcon>().Single();
            var text = title.GetVisualDescendants().OfType<TextBlock>().Single();

            Assert.Equal("Settings", icon.IconKey);
            Assert.Equal("Preferences", text.Text);
            Assert.True(icon.Bounds.Right <= text.Bounds.Left);
            Assert.Equal("Preferences", window.Title);
        }

        [AvaloniaFact]
        public void Click_TheCloseButton_ClosesTheWindow()
        {
            var (_, window) = Show();
            var close = TitleBar(window).GetVisualDescendants().OfType<ButtonIcon>().Single(button => button.Name == "closeWindowButton");

            Assert.Equal("Close", close.IconKey);
            Assert.True(ClosesOn(window, () => PopupMouse.ClickEntry(close)));
        }

        [AvaloniaFact]
        public void Escape_InTheWindow_ClosesTheWindow()
        {
            var (_, window) = Show();

            Assert.True(ClosesOn(window, () => window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None)));
        }

        [AvaloniaFact]
        public void Show_TheWindow_HoldsADialogPreferencesBoundToThePreferences()
        {
            var (preferences, window) = Show();

            var dialog = window.GetVisualDescendants().OfType<DialogPreferences>().Single();

            Assert.Same(preferences, dialog.DataContext);
        }

        [AvaloniaFact]
        public void Show_TheWindow_IsNotInTheTaskbar()
        {
            var (_, window) = Show();

            Assert.False(window.ShowInTaskbar);
        }
    }
}
