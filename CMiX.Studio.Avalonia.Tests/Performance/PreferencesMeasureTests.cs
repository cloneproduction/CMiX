// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Shell.Networking;
using CMiX.Studio.Avalonia.Views.Shell.Settings;
using CMiX.Studio.Avalonia.Views.Shell.Windows;
using CMiX.UI.Controls.Choices;
using CMiX.UI.Controls.Texts;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Performance;

// Measures Preferences: the command that opens the window on its page Interface, then a click on the tab of each page, the first time in the
// window and later. Each open makes a new window. The size of the project does not change it.
// The measured part holds the input, the window or the page and its layout, and no drawing of a frame.
public class PreferencesMeasureTests
{
    private const int WarmUpTurns = 3;

    [MeasureFact]
    public Task Open_PreferencesAndItsPages_WritesTheTimes() => UiThread.Run(() =>
    {
        BuiltViews.AssertNoOwnedWindow();
        RunOn(MeasuredProject.Small, measures =>
        {
            foreach (var action in measures.OpenANewWindowAndItsPages("the first time in the process"))
                action.RunWithNoWarmUp(1);
            ActionMeasure.WarmUp(measures.All(), WarmUpTurns);
        });
        RunOn(MeasuredProject.Large, measures => ActionMeasure.RunInTurn(measures.All()));
    });

    private static void RunOn(MeasuredProject project, Action<Measures> run)
    {
        using var screen = MeasuredScreen.Show(project);
        run(new Measures(screen));
    }

    private sealed class Measures(MeasuredScreen screen)
    {
        private Preferences Preferences => screen.ViewModel.Preferences;
        private WindowPreferences Window => TestWindows.PreferencesOf(screen.Window)!;
        private TabControl Pages => Window.GetVisualDescendants().OfType<TabControl>().Single(control => control.Name == "pages");

        // One turn: a new window, the first show of each page, then each page again.
        public IReadOnlyList<ActionMeasure> All() =>
        [
            .. OpenANewWindowAndItsPages("the first time in a window"),
            .. Enum.GetValues<PreferencesPage>().Select(page => ShowPage(page, "after the first time")),
        ];

        // The window opens on the page Interface, so the open is the first show of that page.
        public IReadOnlyList<ActionMeasure> OpenANewWindowAndItsPages(string time) =>
        [
            Open(time),
            .. Enum.GetValues<PreferencesPage>().Where(page => page != PreferencesPage.Interface).Select(page => ShowPage(page, time)),
        ];

        private ActionMeasure Open(string time) => new()
        {
            Project = screen.Project.Name,
            Name = $"Open Preferences on the page {PreferencesPage.Interface}, {time}",
            Prepare = _ =>
            {
                CloseTheWindow();
                Preferences.Page = PreferencesPage.Interface;
                screen.Settle();
                TestWindows.StopPendingTimers();
            },
            Act = _ => screen.Run(Preferences.OpenCommand),
            Check = _ => AssertShows(PreferencesPage.Interface),
        };

        private ActionMeasure ShowPage(PreferencesPage page, string time)
        {
            Action click = null!;
            return new ActionMeasure
            {
                Project = screen.Project.Name,
                Name = $"Show the page {page} of Preferences, {time}",
                Prepare = _ =>
                {
                    Assert.NotEqual(page, Preferences.Page);
                    click = AimAtTabOf(page);
                },
                Act = _ => click(),
                Check = _ => AssertShows(page),
            };
        }

        // The pointer goes to the tab and the window is at rest. Gives the click.
        private Action AimAtTabOf(PreferencesPage page)
        {
            var input = new MeasuredInput(Window);
            Settle();
            var point = Window.CenterOf((Control)Pages.Items[(int)page]!);
            input.Move(point);
            TestServiceProviderFactory.Pump();
            Settle();
            return () =>
            {
                input.Click(point);
                TestServiceProviderFactory.Pump();
            };
        }

        private void Settle()
        {
            TreeDragMouse.Render(Window);
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            TestWindows.StopPendingTimers();
        }

        private void CloseTheWindow()
        {
            if (TestWindows.PreferencesOf(screen.Window) is not { } window)
                return;

            TestWindows.Close(window);
            TestServiceProviderFactory.Pump();
            Assert.Null(TestWindows.PreferencesOf(screen.Window));
        }

        private void AssertShows(PreferencesPage page)
        {
            Assert.True(Window.IsVisible);
            Assert.Equal(page, Preferences.Page);
            Assert.Equal((int)page, Pages.SelectedIndex);
            Assert.True(ShowsTheEntriesOf(page), $"The page {page} shows no entry.");
        }

        private bool ShowsTheEntriesOf(PreferencesPage page) => page switch
        {
            PreferencesPage.Interface => Shows<ComboBoxCaptioned>(),
            PreferencesPage.SaveLoad => Shows<SettingsAutoSave>(),
            PreferencesPage.Keymap => Shows<PanelShortcutKeyboard>() && Shows<TextBoxKeyGesture>(),
            PreferencesPage.Sync => Shows<SettingsSyncStatus>() && Shows<SettingsSyncConnection>(),
            _ => throw new ArgumentOutOfRangeException(nameof(page)),
        };

        private bool Shows<T>() where T : Control => Pages.GetVisualDescendants().OfType<T>().Any(MeasuredInspector.IsShown);
    }
}
