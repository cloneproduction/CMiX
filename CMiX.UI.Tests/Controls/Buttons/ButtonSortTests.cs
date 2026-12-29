// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Buttons;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Tests.Support;
using CommunityToolkit.Mvvm.Input;
using Xunit;

namespace CMiX.UI.Tests.Controls.Buttons;

// A column name: a muted text, and the text color with an arrow when the column sorts the list.
public class ButtonSortTests
{
    private const double ColumnWidth = 120;

    private static ButtonSort Show(SortDirection direction, HorizontalAlignment side = HorizontalAlignment.Right)
    {
        var button = new ButtonSort { Caption = "FPS", Width = ColumnWidth, Direction = direction, HorizontalContentAlignment = side };
        TestWindow.Show(button, 300, 100);
        return button;
    }

    private static TextBlock CaptionOf(ButtonSort button) => Support.Parts.Find<TextBlock>(button, "caption");

    private static AppIcon ArrowOf(ButtonSort button) => Support.Parts.Find<AppIcon>(button, "arrow");

    private static Rect BoxOf(Visual part, ButtonSort button) =>
        new Rect(part.Bounds.Size).TransformToAABB(part.TransformToVisual(button)!.Value);

    private static Color ColorOf(IBrush? brush) => Assert.IsAssignableFrom<ISolidColorBrush>(brush).Color;

    [AvaloniaFact]
    public void Show_AColumnThatDoesNotSort_IsAMutedTextWithNoArrow()
    {
        var button = Show(SortDirection.None);

        Assert.Equal("FPS", CaptionOf(button).Text);
        Assert.False(ArrowOf(button).IsVisible);
        Assert.Equal(Tokens.Color("TextMutedBrush"), ColorOf(CaptionOf(button).Foreground));
        Assert.Equal(Tokens.Get<double>("ControlHeightMD"), button.Bounds.Height);
    }

    [AvaloniaTheory]
    [InlineData(SortDirection.Down, "ArrowDown")]
    [InlineData(SortDirection.Up, "ArrowUp")]
    public void Show_TheSortedColumn_HasTheTextColorAndItsArrow(SortDirection direction, string iconKey)
    {
        var button = Show(direction);

        Assert.True(ArrowOf(button).IsVisible);
        Assert.Equal(iconKey, ArrowOf(button).IconKey);
        Assert.Equal(Tokens.Color("TextBrush"), ColorOf(CaptionOf(button).Foreground));
        Assert.Equal(Tokens.Color("TextBrush"), ColorOf(ArrowOf(button).Foreground));
    }

    [AvaloniaFact]
    public void Direction_Changes_ChangesTheArrowAndTheColor()
    {
        var button = Show(SortDirection.None);

        for (var time = 0; time < 2; time++)
        {
            button.Direction = SortDirection.Down;
            Assert.Equal("ArrowDown", ArrowOf(button).IconKey);
            button.Direction = SortDirection.Up;
            Assert.Equal("ArrowUp", ArrowOf(button).IconKey);
            Assert.True(ArrowOf(button).IsVisible);

            button.Direction = SortDirection.None;
            Assert.False(ArrowOf(button).IsVisible);
            Assert.Equal(Tokens.Color("TextMutedBrush"), ColorOf(CaptionOf(button).Foreground));
        }
    }

    [AvaloniaFact]
    public void PointerOver_AColumnThatDoesNotSort_HasTheTextColor()
    {
        var button = Show(SortDirection.None);

        PseudoClassInput.Force(button, ":pointerover");

        Assert.Equal(Tokens.Color("TextBrush"), ColorOf(CaptionOf(button).Foreground));
        Assert.False(ArrowOf(button).IsVisible);
    }

    [AvaloniaTheory]
    [InlineData(SortDirection.None)]
    [InlineData(SortDirection.Down)]
    [InlineData(SortDirection.Up)]
    public void Show_AColumnAtTheRight_KeepsItsTextAtTheRightEdge(SortDirection direction)
    {
        var button = Show(direction);

        Assert.Equal(ColumnWidth, BoxOf(CaptionOf(button), button).Right);
    }

    [AvaloniaTheory]
    [InlineData(SortDirection.None)]
    [InlineData(SortDirection.Down)]
    [InlineData(SortDirection.Up)]
    public void Show_AColumnAtTheLeft_KeepsItsTextAtTheLeftEdge(SortDirection direction)
    {
        var button = Show(direction, HorizontalAlignment.Left);

        Assert.Equal(0, BoxOf(CaptionOf(button), button).Left);
    }

    [AvaloniaFact]
    public void Show_TheArrow_IsBesideTheTextAwayFromItsEdge()
    {
        var gap = Tokens.Get<double>("SpacingContent");
        var right = Show(SortDirection.Down);
        var left = Show(SortDirection.Down, HorizontalAlignment.Left);

        Assert.Equal(BoxOf(CaptionOf(right), right).Left - gap, BoxOf(ArrowOf(right), right).Right, 3);
        Assert.Equal(BoxOf(CaptionOf(left), left).Right + gap, BoxOf(ArrowOf(left), left).Left, 3);
    }

    // The arrow takes only the room that the text leaves.
    [AvaloniaFact]
    public void Show_ANarrowColumn_KeepsItsWholeText()
    {
        var wide = Show(SortDirection.Down);
        var textWidth = CaptionOf(wide).Bounds.Width;

        wide.Width = textWidth + 2;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(textWidth, CaptionOf(wide).Bounds.Width);
        Assert.Equal(wide.Width, BoxOf(CaptionOf(wide), wide).Right);
    }

    // The empty side of the column takes the press too.
    [AvaloniaFact]
    public void Click_BesideTheText_RunsTheCommandAndTakesNoFocus()
    {
        var count = 0;
        var button = new ButtonSort { Caption = "FPS", Width = ColumnWidth, Command = new RelayCommand(() => count++) };
        var window = TestWindow.ShowWithoutClips(button, 300, 100);
        TestWindow.Render();
        var at = button.TranslatePoint(new Point(5, button.Bounds.Height / 2), window)!.Value;

        PointerInput.Click(window, at, MouseButton.Left);
        PointerInput.Click(window, at, MouseButton.Left);

        Assert.Equal(2, count);
        Assert.Equal(SortDirection.None, button.Direction);
        Assert.False(button.Focusable);
        Assert.False(button.IsFocused);
        Assert.Null(ToolTip.GetTip(button));
    }

    [AvaloniaFact]
    public void Caption_LanguageChangedTwoTimes_FollowsTheLanguage()
    {
        var button = Show(SortDirection.Down);

        for (var time = 0; time < 2; time++)
        {
            LanguageScope.Run(new Dictionary<string, string> { ["FPS"] = "帧率" }, () => Assert.Equal("帧率", CaptionOf(button).Text));
            Assert.Equal("FPS", CaptionOf(button).Text);
        }
    }
}
