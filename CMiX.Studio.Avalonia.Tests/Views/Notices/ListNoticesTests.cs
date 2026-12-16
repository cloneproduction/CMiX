// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Notices;
using CMiX.UI.Controls.Toggles;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Notices
{
    // A click on the footer opens the log of the notices above it. The log shows the newest notice first. Clear empties it.
    public class ListNoticesTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        [AvaloniaFact]
        public void Click_TheFooter_OpensTheLogAndClearsTheLatestNotice()
        {
            var (_, window, viewModel) = windows.ShowMainWindow();
            viewModel.Notices.Error("The project does not save.");
            window.Settle();
            var toggle = ToggleOf(window);

            PopupMouse.Click(window, toggle, MouseButton.Left);

            Assert.True(toggle.IsChecked);
            Assert.True(ListOf(window).IsEffectivelyVisible);
            Assert.Null(viewModel.Notices.Latest);
            Assert.Single(viewModel.Notices.Notices);
        }

        [AvaloniaFact]
        public void Open_ThreeNotices_ShowsTheNewestFirst()
        {
            var (_, window, viewModel) = windows.ShowMainWindow();
            viewModel.Notices.Info("one");
            viewModel.Notices.Warning("two");
            viewModel.Notices.Error("three");
            window.Settle();

            ToggleOf(window).Open();
            window.Settle();

            var texts = ListOf(window).FindControl<ItemsControl>("entries")!
                .GetVisualDescendants().OfType<TextBlock>()
                .Where(block => block.IsEffectivelyVisible && block.Text is "one" or "two" or "three")
                .Select(block => block.Text);
            Assert.Equal(new[] { "three", "two", "one" }, texts);
        }

        [AvaloniaFact]
        public void Click_Clear_EmptiesTheLogAndClosesThePopup()
        {
            var (_, window, viewModel) = windows.ShowMainWindow();
            viewModel.Notices.Warning("The file is missing.");
            window.Settle();
            var toggle = ToggleOf(window);
            PopupMouse.Click(window, toggle, MouseButton.Left);

            PopupMouse.ClickEntry(ListOf(window).FindControl<Button>("buttonClear")!);
            window.Settle();

            Assert.Empty(viewModel.Notices.Notices);
            Assert.False(toggle.IsChecked);
            Assert.False(toggle.IsVisible);
        }

        private static PanelNotices PanelOf(Window window) => window.GetVisualDescendants().OfType<PanelNotices>().Single();

        private static ToggleButtonPopup ToggleOf(Window window) => PanelOf(window).FindControl<ToggleButtonPopup>("toggleLatest")!;

        private static ListNotices ListOf(Window window) => PanelOf(window).FindControl<ListNotices>("listNotices")!;
    }
}
