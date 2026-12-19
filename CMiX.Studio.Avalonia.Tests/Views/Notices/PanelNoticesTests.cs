// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Notices;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Notices;
using CMiX.Studio.Avalonia.Views.Windows;
using CMiX.UI.Areas;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Positioning;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Notices;

// The footer of the main window shows the latest notice of the NoticeLog after the key hints, with the icon and the color of its level.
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
    public void Show_TheFooter_StandsAtTheBottomUnderTheAreas()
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

        // The notice stays inside the padding of the footer and takes only its own width.
        var noticeRight = panel.TranslatePoint(new Point(panel.Bounds.Width, 0), window)!.Value.X;
        Assert.True(noticeRight <= window.Bounds.Width - padding.Right + 0.5, "The notice ends in the padding of the footer.");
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
    public void Add_ANoticeOfThreeLines_ShowsOneLineAndTheFullTextInTheWindow()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();
        const string text = "The item cannot move.\nThe target is a child.\r\nPick another target.";

        viewModel.Notices.Warning(text);
        window.Settle();

        var latestText = Find<TextBlockTrimmed>(window, "latestText");
        Assert.Equal("The item cannot move. The target is a child. Pick another target.", latestText.Text);

        PopupMouse.Click(window, Find<Button>(window, "latestNotice"), MouseButton.Left);
        TestServiceProviderFactory.Pump();

        var notices = Assert.Single(window.OwnedWindows.OfType<WindowNotices>());
        notices.Settle();
        Assert.Single(notices.GetVisualDescendants().OfType<TextBlock>(), block => block.Text == text && block.IsEffectivelyVisible);
    }

    [AvaloniaFact]
    public void Hover_TheCutText_ShowsTheTipOfTheButton()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();
        viewModel.Notices.Warning(string.Concat(Enumerable.Repeat("The file is missing. ", 80)));
        window.Settle();
        var notice = Find<Button>(window, "latestNotice");
        var latestText = Find<TextBlockTrimmed>(window, "latestText");
        Assert.True(latestText.Bounds.Width < (double)window.FindResource("NoticeMaxWidth")!, "The text is not cut.");
        ToolTip.SetShowDelay(latestText, 0);

        window.Hover(latestText);

        Assert.Equal("Show the notices", ToolTip.GetTip(notice));
        Assert.Equal(ToolTip.GetTip(notice), ToolTip.GetTip(latestText));
        Assert.True(ToolTip.GetIsOpen(latestText));
        ToolTip.SetIsOpen(latestText, false);
    }

    [AvaloniaTheory]
    [InlineData(NoticeLevel.Warning, "StatusWarningBrush")]
    [InlineData(NoticeLevel.Error, "StatusDangerBrush")]
    public void Add_AWarningOrAnError_PaintsTheIconInTheActiveTextOnTheBox(NoticeLevel level, string brushKey)
    {
        var (_, window, viewModel) = windows.ShowMainWindow();

        Add(viewModel.Notices, level);
        window.Settle();

        var icon = Find<AppIcon>(window, "levelIcon");
        Assert.Equal(level.ToString(), icon.IconKey);
        Assert.Equal(ColorOf(window.FindResource("ActiveForegroundBrush")), ColorOf(icon.Foreground));
        Assert.Same(Find<BorderPositioned>(window, "levelBox"), icon.GetVisualParent());
        Assert.NotEqual(ColorOf(window.FindResource(brushKey)), ColorOf(icon.Foreground));
    }

    [AvaloniaTheory]
    [InlineData(NoticeLevel.Warning, "StatusWarningBrush")]
    [InlineData(NoticeLevel.Error, "StatusDangerBrush")]
    public void Add_AWarningOrAnError_PaintsTheIconBoxAndTheTextBandOfItsLevel(NoticeLevel level, string brushKey)
    {
        var (_, window, viewModel) = windows.ShowMainWindow();

        Add(viewModel.Notices, level);
        window.Settle();

        var levelColor = ColorOf(window.FindResource(brushKey));
        var levelBox = Find<BorderPositioned>(window, "levelBox");
        var textBand = Find<BorderPositioned>(window, "textBand");
        Assert.Equal(levelColor, ColorOf(levelBox.Background));
        Assert.Equal(1, levelBox.Opacity);
        Assert.Equal(levelColor, ColorOf(textBand.Background));
        Assert.Equal((double)window.FindResource("OpacityLow")!, textBand.Opacity);

        // The band lies under the text: the count and the text keep the full opacity.
        foreach (var text in new Control[] { Find<TextBlock>(window, "countText"), Find<TextBlockTrimmed>(window, "latestText") })
        {
            Assert.DoesNotContain(textBand, text.GetVisualAncestors());
            Assert.All(text.GetSelfAndVisualAncestors().OfType<Visual>(), visual => Assert.Equal(1, visual.Opacity));
        }
    }

    [AvaloniaFact]
    public void Add_AnInfo_PaintsNoBox()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();

        viewModel.Notices.Info("The project is saved.");
        window.Settle();

        Assert.Null(Find<BorderPositioned>(window, "levelBox").Background);
        Assert.Null(Find<BorderPositioned>(window, "textBand").Background);
    }

    [AvaloniaFact]
    public void Show_TheNotice_RoundsOnlyTheOuterCorners()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();

        viewModel.Notices.Error("An error.");
        window.Settle();

        var radius = ((CornerRadius)window.FindResource("CornerRadiusAll")!).TopLeft;
        Assert.True(radius > 0, "The radius token is not round.");
        Assert.Equal(new CornerRadius(radius, 0, 0, radius), Find<BorderPositioned>(window, "levelBox").CornerRadius);
        Assert.Equal(new CornerRadius(0, radius, radius, 0), Find<BorderPositioned>(window, "textBand").CornerRadius);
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
