// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Notices;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Notices;
using CMiX.UI.Areas;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Controls.Toggles;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Notices
{
    // The footer of the main window shows the latest notice of the NoticeLog, with the icon and the color of its level.
    public class PanelNoticesTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        [AvaloniaFact]
        public void Show_TheMainWindow_BindsTheFooterToTheLog()
        {
            var (provider, window, viewModel) = windows.ShowMainWindow();

            Assert.Same(provider.GetRequiredService<NoticeLog>(), viewModel.Notices);
            Assert.Same(viewModel.Notices, PanelOf(window).DataContext);
        }

        [AvaloniaFact]
        public void Show_TheFooter_StandsAtTheBottomOverTheWholeWidthUnderTheAreas()
        {
            var (_, window, _) = windows.ShowMainWindow();
            window.Settle();
            var panel = PanelOf(window);
            var areas = window.GetVisualDescendants().OfType<PanelAreas>().Single();
            var padding = (Thickness)window.FindResource("PaddingContent")!;

            var top = panel.TranslatePoint(new Point(0, 0), window)!.Value;
            Assert.Equal(window.Bounds.Height - padding.Bottom, top.Y + panel.Bounds.Height, 1);
            Assert.Equal(window.Bounds.Width - padding.Left - padding.Right, panel.Bounds.Width, 1);
            Assert.Equal((double)window.FindResource("ControlHeightMD")!, panel.Bounds.Height, 1);

            var areasBottom = areas.TranslatePoint(new Point(0, areas.Bounds.Height), window)!.Value.Y;
            Assert.True(areasBottom <= top.Y, "The areas do not end above the footer.");
        }

        [AvaloniaFact]
        public void Show_AnEmptyLog_HidesAndDisablesTheToggle()
        {
            var (_, window, _) = windows.ShowMainWindow();
            window.Settle();
            var toggle = Find<ToggleButtonPopup>(window, "toggleLatest");

            Assert.False(toggle.IsVisible);
            Assert.False(toggle.IsEnabled);
        }

        [AvaloniaFact]
        public void Add_ANotice_ShowsItsTextAndItsCount()
        {
            var (_, window, viewModel) = windows.ShowMainWindow();

            viewModel.Notices.Warning("The file is missing.");
            viewModel.Notices.Warning("The file is missing.");
            window.Settle();

            Assert.True(Find<ToggleButtonPopup>(window, "toggleLatest").IsEffectivelyEnabled);
            Assert.Equal("The file is missing.", Find<TextBlockTrimmed>(window, "latestText").Text);
            var count = Find<TextBlock>(window, "countText");
            Assert.True(count.IsVisible);
            Assert.Equal("× 2", count.Text);
        }

        [AvaloniaFact]
        public void ClearLatest_WithNoticesInTheLog_ShowsTheIconOnly()
        {
            var (_, window, viewModel) = windows.ShowMainWindow();

            viewModel.Notices.Error("The project does not save.");
            viewModel.Notices.ClearLatest();
            window.Settle();

            Assert.True(Find<ToggleButtonPopup>(window, "toggleLatest").IsVisible);
            Assert.True(Find<AppIcon>(window, "levelIcon").IsVisible);
            Assert.False(Find<TextBlockTrimmed>(window, "latestText").IsVisible);
            Assert.False(Find<TextBlock>(window, "countText").IsVisible);
        }

        [AvaloniaTheory]
        [InlineData(NoticeLevel.Warning, "StatusWarningBrush")]
        [InlineData(NoticeLevel.Error, "StatusDangerBrush")]
        public void Add_AWarningOrAnError_ColorsTheIconOfItsLevel(NoticeLevel level, string brushKey)
        {
            var (_, window, viewModel) = windows.ShowMainWindow();

            Add(viewModel.Notices, level);
            window.Settle();

            var icon = Find<AppIcon>(window, "levelIcon");
            Assert.Equal(level.ToString(), icon.IconKey);
            Assert.Equal(ColorOf(window.FindResource(brushKey)), ColorOf(icon.Foreground));
        }

        [AvaloniaFact]
        public void Add_AnInfo_KeepsTheColorOfTheText()
        {
            var (_, window, viewModel) = windows.ShowMainWindow();

            viewModel.Notices.Info("The project is saved.");
            window.Settle();

            var icon = Find<AppIcon>(window, "levelIcon");
            Assert.Equal("Info", icon.IconKey);
            Assert.Equal(ColorOf(Find<ToggleButtonPopup>(window, "toggleLatest").Foreground), ColorOf(icon.Foreground));
            Assert.NotEqual(ColorOf(window.FindResource("StatusWarningBrush")), ColorOf(icon.Foreground));
            Assert.NotEqual(ColorOf(window.FindResource("StatusDangerBrush")), ColorOf(icon.Foreground));
        }

        private static void Add(NoticeLog log, NoticeLevel level)
        {
            if (level == NoticeLevel.Warning)
                log.Warning("A warning.");
            else
                log.Error("An error.");
        }

        private static PanelNotices PanelOf(Window window) => window.GetVisualDescendants().OfType<PanelNotices>().Single();

        private static T Find<T>(Window window, string name) where T : Control => PanelOf(window).FindControl<T>(name)!;

        private static Color? ColorOf(object? brush) => (brush as ISolidColorBrush)?.Color;
    }
}
