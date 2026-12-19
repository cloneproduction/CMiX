// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Windows;
using CMiX.UI.Controls.Buttons;
using CMiX.UI.Controls.Parts;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Windows;

// A window that the main window owns: the title bar with its icon, its title and a Close button, and the content at its first size.
public class WindowOwnedTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private static double Token(string key) => (double)Application.Current!.FindResource(key)!;

    private Window ShowOwner()
    {
        var owner = windows.Add(new Window { Width = 1000, Height = 800 });
        owner.Show();
        return owner;
    }

    private WindowOwned Show(Control content)
    {
        var owner = ShowOwner();
        var window = windows.Add(new WindowOwned { IconKey = "Info", Title = "Notices", Content = content });
        window.Show(owner);
        TestServiceProviderFactory.Pump();
        return window;
    }

    private static Border TitleBar(WindowOwned window) =>
        window.GetVisualDescendants().OfType<Border>().Single(border => border.Name == "titleBar");

    private static bool ClosesOn(WindowOwned window, Action action)
    {
        var closed = false;
        window.Closed += (_, _) => closed = true;
        action();
        Dispatcher.UIThread.RunJobs();
        return closed;
    }

    [AvaloniaFact]
    public void Show_AnOwnedWindow_ShowsItsIconAndTitle()
    {
        var window = Show(new Border());

        var title = TitleBar(window).GetVisualDescendants().OfType<ContentIconName>().Single(part => part.Name == "titleContent");
        var icon = title.GetVisualDescendants().OfType<AppIcon>().Single();
        var text = title.GetVisualDescendants().OfType<TextBlock>().Single();

        Assert.Equal("Info", icon.IconKey);
        Assert.Equal("Notices", text.Text);
        Assert.False(window.ShowInTaskbar);
    }

    [AvaloniaFact]
    public void Escape_InAnOwnedWindow_ClosesIt()
    {
        var window = Show(new Border());

        Assert.True(ClosesOn(window, () => window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None)));
    }

    [AvaloniaFact]
    public void Click_TheCloseButton_ClosesTheWindow()
    {
        var window = Show(new Border());
        var close = TitleBar(window).GetVisualDescendants().OfType<ButtonIcon>().Single(button => button.Name == "closeWindowButton");

        Assert.Equal("Close", close.IconKey);
        Assert.True(ClosesOn(window, () => PopupMouse.ClickEntry(close)));
    }

    [AvaloniaFact]
    public void Open_TwiceTheSameWindow_KeepsOneWindow()
    {
        var owner = ShowOwner();
        var opener = new WindowOwnedOpener();
        var created = 0;
        WindowOwned Create()
        {
            created++;
            return windows.Add(new WindowOwned { Content = new Border() });
        }

        opener.Open(owner, Create);
        TestServiceProviderFactory.Pump();
        var window = Assert.Single(owner.OwnedWindows);
        var activations = 0;
        window.Activated += (_, _) => activations++;

        opener.Open(owner, Create);
        TestServiceProviderFactory.Pump();

        Assert.Same(window, Assert.Single(owner.OwnedWindows));
        Assert.Equal(1, created);
        Assert.Equal(1, activations);
    }

    [AvaloniaFact]
    public void Show_AnOwnedWindow_GivesItsContentTheFirstSize()
    {
        var content = new Border();
        Show(content);

        Assert.Equal(Token("WindowOwnedWidth"), content.Bounds.Width);
        Assert.Equal(Token("WindowOwnedHeight"), content.Bounds.Height);
    }

    [AvaloniaFact]
    public void Resize_AnOwnedWindowLarger_GrowsItsContent()
    {
        var content = new Border();
        var window = Show(content);

        window.Width = 1000;
        window.Height = 700;
        TestServiceProviderFactory.Pump();

        Assert.True(content.Bounds.Width > Token("WindowOwnedWidth"));
        Assert.True(content.Bounds.Height > Token("WindowOwnedHeight"));
    }

    [AvaloniaFact]
    public void Open_AnOwnedWindow_KeepsItsFirstSizeAsItsLeastSize()
    {
        var window = Show(new Border());

        Assert.True(window.ClientSize.Width > Token("WindowOwnedWidth"), "The window is not at its first size.");
        Assert.True(window.ClientSize.Height > Token("WindowOwnedHeight"), "The window is not at its first size.");
        Assert.Equal(window.ClientSize.Width, window.MinWidth);
        Assert.Equal(window.ClientSize.Height, window.MinHeight);
    }

    [AvaloniaFact]
    public void Resize_AnOwnedWindowSmaller_StopsAtItsLeastSize()
    {
        var content = new Border();
        var window = Show(content);

        window.Width = 300;
        window.Height = 200;
        TestServiceProviderFactory.Pump();

        Assert.Equal(window.MinWidth, window.Bounds.Width);
        Assert.Equal(window.MinHeight, window.Bounds.Height);
        Assert.Equal(Token("WindowOwnedWidth"), content.Bounds.Width);
        Assert.Equal(Token("WindowOwnedHeight"), content.Bounds.Height);
    }
}
