// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Scroll;

// The scroll offset of a viewer with the theme ScrollViewerPanel, when its content changes its height.
public class ScrollViewerPanelTests
{
    private readonly Border _above = new() { Height = 200 };
    private readonly Border _below = new() { Height = 1800 };
    private readonly ScrollViewer _viewer;

    public ScrollViewerPanelTests()
    {
        _viewer = new ScrollViewer
        {
            Theme = Tokens.Theme("ScrollViewerPanel"),
            Content = new StackPanel { Children = { _above, _below } },
        };
        TestWindow.Show(_viewer, 300, 200);
        ScrollTo(700);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(2000, _viewer.Extent.Height);
        Assert.Equal(700, _viewer.Offset.Y);
    }

    private void ScrollTo(double offset) => _viewer.Offset = new Vector(0, offset);

    [AvaloniaFact]
    public void Offset_ContentGrowsBelow_Stays()
    {
        _below.Height += 500;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(2500, _viewer.Extent.Height);
        Assert.Equal(700, _viewer.Offset.Y);
    }

    [AvaloniaFact]
    public void Offset_ContentGrowsAbove_Stays()
    {
        _above.Height += 500;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(2500, _viewer.Extent.Height);
        Assert.Equal(700, _viewer.Offset.Y);
    }

    [AvaloniaFact]
    public void Offset_UserScrollsAndContentGrowsInTheSameFrame_IsThePlaceOfTheUser()
    {
        ScrollTo(900);
        _below.Height += 500;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(2500, _viewer.Extent.Height);
        Assert.Equal(900, _viewer.Offset.Y);
    }

    [AvaloniaFact]
    public void Offset_ContentGetsShortThenLongAgain_IsTheEndOfTheShortContent()
    {
        var height = _below.Height;

        _below.Height = 300 + _viewer.Viewport.Height - _above.Height;
        Dispatcher.UIThread.RunJobs();
        _below.Height = height;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(2000, _viewer.Extent.Height);
        Assert.Equal(300, _viewer.Offset.Y);
    }
}
