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
        public void Show_TheFooter_StandsAtTheBottomUnderTheAreasWithTheNoticeAtTheRightEnd()
        {
            var (_, window, viewModel) = windows.ShowMainWindow();
            viewModel.Notices.Warning("The file is missing.");
            window.Settle();
            var panel = PanelOf(window);
            var footer = (Border)panel.GetVisualParent()!.GetVisualParent()!;
            var areas = window.GetVisualDescendants().OfType<PanelAreas>().Single();
            var padding = (Thickness)window.FindResource("PaddingContent")!;

            // The footer Border has the whole width of the window, at its bottom.
            var footerTop = footer.TranslatePoint(new Point(0, 0), window)!.Value;
            Assert.Equal(0, footerTop.X, 1);
            Assert.Equal(window.Bounds.Width, footer.Bounds.Width, 1);
            Assert.Equal(window.Bounds.Height, footerTop.Y + footer.Bounds.Height, 1);
            Assert.Equal((double)window.FindResource("ControlHeightMD")! + padding.Top + padding.Bottom, footer.Bounds.Height, 1);

            // The notice ends at the right end of the footer, inside its padding.
            var noticeRight = panel.TranslatePoint(new Point(panel.Bounds.Width, 0), window)!.Value.X;
            Assert.Equal(window.Bounds.Width - padding.Right, noticeRight, 1);
            var text = Find<Control>(window, "latestNotice");
            Assert.Equal(noticeRight, text.TranslatePoint(new Point(text.Bounds.Width, 0), window)!.Value.X, 1);
            Assert.True(panel.Bounds.Width < footer.Bounds.Width / 2, "The notice takes more than its own width.");

            var areasBottom = areas.TranslatePoint(new Point(0, areas.Bounds.Height), window)!.Value.Y;
            Assert.True(areasBottom <= footerTop.Y, "The areas do not end above the footer.");
        }

        [AvaloniaFact]
        public void Show_AnEmptyLog_ShowsNothing()
        {
            var (_, window, _) = windows.ShowMainWindow();
            window.Settle();

            Assert.False(Find<Control>(window, "latestNotice").IsVisible);
        }

        [AvaloniaFact]
        public void Add_ANotice_ShowsItsTextAndItsCount()
        {
            var (_, window, viewModel) = windows.ShowMainWindow();

            viewModel.Notices.Warning("The file is missing.");
            viewModel.Notices.Warning("The file is missing.");
            window.Settle();

            Assert.True(Find<Control>(window, "latestNotice").IsVisible);
            Assert.Equal("The file is missing.", Find<TextBlockTrimmed>(window, "latestText").Text);
            var count = Find<TextBlock>(window, "countText");
            Assert.True(count.IsVisible);
            Assert.Equal("× 2", count.Text);
        }

        [AvaloniaFact]
        public void Add_ANoticeOfThreeLines_ShowsOneLineAndTheFullTextOnHover()
        {
            var (_, window, viewModel) = windows.ShowMainWindow();
            const string text = "The item cannot move.\nThe target is a child.\r\nPick another target.";

            viewModel.Notices.Warning(text);
            window.Settle();

            var latestText = Find<TextBlockTrimmed>(window, "latestText");
            Assert.Equal("The item cannot move. The target is a child. Pick another target.", latestText.Text);
            Assert.Equal(text, ToolTip.GetTip(latestText));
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
            Assert.Equal(ColorOf(Find<TextBlockTrimmed>(window, "latestText").Foreground), ColorOf(icon.Foreground));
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
