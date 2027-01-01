// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Layout;
using CMiX.Studio.Avalonia.Views.Tree;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Tree;

public class TreeEntryScrollTests : IDisposable
{
    private readonly Border content = new() { Height = 2000 };
    private readonly ScrollViewer scroller;
    private readonly Window window;
    private readonly TreeEntryScroll scroll;
    private int scrolls;

    public TreeEntryScrollTests()
    {
        scroller = new ScrollViewer { Content = content };
        window = new Window { Content = scroller, Width = 200, Height = 300 };
        window.Show();
        window.Settle();
        scroll = new TreeEntryScroll(content, () => scrolls++);
    }

    public void Dispose() => window.Close();

    private void ScrollTo(double top)
    {
        scroller.Offset = new Vector(0, top);
        window.Settle();
    }

    [AvaloniaFact]
    public void Detach_ThenAScroll_HearsNothing()
    {
        scroll.Attach();
        ScrollTo(100);
        Assert.Equal(1, scrolls);

        scroll.Detach();
        ScrollTo(200);

        Assert.Equal(1, scrolls);
        Assert.Equal(TreeEntryWindow.All, scroll.Window);
    }

    [AvaloniaFact]
    public void Attach_AgainAfterADetach_HearsEachScrollOneTime()
    {
        scroll.Attach();
        scroll.Detach();
        scroll.Attach();

        ScrollTo(100);

        Assert.Equal(1, scrolls);
        Assert.NotEqual(TreeEntryWindow.All, scroll.Window);
    }
}
