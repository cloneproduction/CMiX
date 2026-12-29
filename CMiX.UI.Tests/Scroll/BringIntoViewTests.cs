// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.Threading;
using CMiX.UI.Scroll;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Scroll;

// The attached property BringIntoView.When: a control scrolls into view when its value becomes true.
public class BringIntoViewTests
{
    private static ScrollViewer ScrollerOf(StackPanel stack)
    {
        var scroller = new ScrollViewer { Height = 100, VerticalAlignment = VerticalAlignment.Top, Content = stack };
        TestWindow.Show(scroller);
        return scroller;
    }

    private static StackPanel TallStack() => new() { Children = { new Border { Height = 1000 } } };

    private static void AssertInView(Control target, ScrollViewer scroller)
    {
        var top = target.TranslatePoint(new Point(0, 0), scroller)!.Value.Y;
        Assert.InRange(top, 0, scroller.Viewport.Height - target.Bounds.Height);
    }

    [AvaloniaFact]
    public void When_BecomesTrue_ScrollsTheControlIntoView()
    {
        var target = new Border { Height = 20 };
        var stack = TallStack();
        stack.Children.Add(target);
        var scroller = ScrollerOf(stack);

        BringIntoView.SetWhen(target, true);
        Dispatcher.UIThread.RunJobs();

        Assert.True(scroller.Offset.Y > 0);
        AssertInView(target, scroller);
    }

    [AvaloniaFact]
    public void When_InAListInsideAPanelThatScrolls_ScrollsBoth()
    {
        var target = new Border { Height = 20 };
        var list = TallStack();
        list.Children.Add(target);
        var inner = new ScrollViewer { Height = 200, Content = list };
        var stack = TallStack();
        stack.Children.Add(inner);
        var outer = ScrollerOf(stack);

        for (var round = 0; round < 2; round++)
        {
            inner.Offset = default;
            outer.Offset = default;
            BringIntoView.SetWhen(target, false);
            Dispatcher.UIThread.RunJobs();

            BringIntoView.SetWhen(target, true);
            Dispatcher.UIThread.RunJobs();

            AssertInView(target, inner);
            AssertInView(target, outer);
        }
    }

    [AvaloniaFact]
    public void When_TrueOnAttach_ScrollsTheControlIntoView()
    {
        var stack = TallStack();
        var scroller = ScrollerOf(stack);
        var target = new Border { Height = 20 };
        BringIntoView.SetWhen(target, true);

        stack.Children.Add(target);
        Dispatcher.UIThread.RunJobs();

        Assert.True(scroller.Offset.Y > 0);
        AssertInView(target, scroller);
    }

    [AvaloniaFact]
    public void When_BecomesFalse_ScrollsNothing()
    {
        var target = new Border { Height = 20 };
        var stack = TallStack();
        stack.Children.Add(target);
        var scroller = ScrollerOf(stack);
        BringIntoView.SetWhen(target, true);
        Dispatcher.UIThread.RunJobs();
        scroller.Offset = new Vector(0, 0);
        Dispatcher.UIThread.RunJobs();

        BringIntoView.SetWhen(target, false);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(0, scroller.Offset.Y);
    }
}
