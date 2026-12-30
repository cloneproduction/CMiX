// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Shell.Networking;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views;
using CMiX.Studio.Avalonia.Views.Shell.Menus;
using CMiX.Studio.Avalonia.Views.Shell.Networking;
using CMiX.Studio.Avalonia.Views.Shell.Windows;
using CMiX.UI.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Networking;

// The title bar of the main window shows the sync state with the control of the Network panel.
// The sync dots have the same colors in the main window, in the Network panel and in Preferences.
public class ButtonSyncStatusTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private static IEnumerable<TextBlock> VisibleTexts(Control view) =>
        view.GetVisualDescendants().OfType<TextBlock>().Where(text => text.IsEffectivelyVisible);

    private static ButtonSyncStatus InTitleBar(MainWindow window) =>
        window.FindControl<Border>("titleBar")!.GetVisualDescendants().OfType<ButtonSyncStatus>().Single();

    // The menu Resolve Sync opens from the title bar too.
    [AvaloniaFact]
    public void Press_OnNotInSyncInTheTitleBar_OpensResolveSyncAndKeepsTheWindow()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();
        var status = InTitleBar(window);
        var button = status.FindControl<Button>("syncButton")!;
        Assert.False(button.IsVisible);

        viewModel.NetworkStatus.CanResolveSync = true;
        TestServiceProviderFactory.Pump();
        Assert.True(button.IsVisible);
        Assert.Equal(Token<double>("ControlHeightMD"), button.Bounds.Height);
        PointerInput.Click(window, BoundsIn(window, button).Center);
        TestServiceProviderFactory.Pump();
        Assert.True(button.Flyout!.IsOpen);

        // The title bar ignores a press in a popup of a button. The popup of a headless window sends it no press, so this checks the link.
        var title = window.GetVisualDescendants().OfType<TextBlock>().Single(text => text.IsEffectivelyVisible && text.Text == "Resolve Sync");
        Assert.Same(button, title.FindLogicalAncestorOfType<Button>());
        Assert.Equal(WindowState.Normal, window.WindowState);

        viewModel.NetworkStatus.CanResolveSync = false;
        TestServiceProviderFactory.Pump();
        Assert.False(button.Flyout.IsOpen);
    }

    [AvaloniaFact]
    public void Show_TheMainWindow_PutsTheSyncStatusLeftOfTheWindowButtons()
    {
        var (_, window, _) = windows.ShowMainWindow();
        var status = BoundsIn(window, InTitleBar(window));
        var menu = BoundsIn(window, window.GetVisualDescendants().OfType<MenuMain>().Single());
        var item = BoundsIn(window, window.GetVisualDescendants().OfType<MenuItem>().First());

        Assert.InRange(status.Center.Y - item.Center.Y, -1, 1);
        var buttons = BoundsIn(window, window.GetVisualDescendants().OfType<ToolbarWindow>().Single());

        Assert.True(status.Left >= menu.Right);
        Assert.Equal(buttons.Left - Token<double>("SpacingSM"), status.Right, 3);
    }

    private static Rect BoundsIn(Window window, Control control) =>
        new(control.TranslatePoint(default, window)!.Value, control.Bounds.Size);

    private static T Token<T>(string key) => (T)Application.Current!.FindResource(key)!;

    // The status says "Not in sync" when the peer is connected and has not joined. The bar must not say it twice.
    [AvaloniaFact]
    public void Show_TheTitleBar_HasOneStatusText()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();

        var shown = VisibleTexts(InTitleBar(window)).Select(text => text.Text).ToList();

        Assert.Equal(new[] { viewModel.NetworkStatus.SyncText }, shown);
    }

    [AvaloniaFact]
    public void Show_TheMainWindow_HasNoNameOfTheProgramOrTheCompany()
    {
        var (_, window, _) = windows.ShowMainWindow();

        var texts = window.GetVisualDescendants().OfType<TextBlock>().Select(text => text.Text).ToList();
        Assert.DoesNotContain("CMiX Studio", texts);
        Assert.DoesNotContain("CloneProduction", texts);
    }

    [AvaloniaFact]
    public void Show_TheDot_FollowsTheConnectionAndTheSyncStateOfThePeer()
    {
        var status = TestServiceProviderFactory.Create().GetRequiredService<NetworkStatus>();
        var peer = status.Peer;
        var button = new ButtonSyncStatus { DataContext = status };
        windows.Add(new Window { Content = button, Width = 300, Height = 100 }).Show();
        Dispatcher.UIThread.RunJobs();
        var dot = button.GetVisualDescendants().OfType<Ellipse>().Single(ellipse => ellipse.IsEffectivelyVisible);

        Assert.Equal(peer.IsConnected, dot.Classes.Contains("connected"));
        Assert.Equal(!peer.IsInSync, dot.Classes.Contains("unsynced"));

        peer.Dispose();
    }

    private Ellipse Dot(string themeKey)
    {
        var dot = new Ellipse
        {
            Width = 10,
            Height = 10,
            Theme = (ControlTheme)Application.Current!.FindResource(themeKey)!
        };
        var window = windows.Add(new Window { Content = dot, Width = 50, Height = 50 });
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return dot;
    }

    // A color of the theme (Colors.axaml).
    private static Color Token(string key) => (Color)Application.Current!.FindResource(key)!;

    private static Color ColorOf(Ellipse dot)
    {
        Dispatcher.UIThread.RunJobs();
        return ((ISolidColorBrush)dot.Fill!).Color;
    }

    [AvaloniaFact]
    public void ConnectionDot_NoConnection_IsRed()
    {
        Assert.Equal(Token("StatusDanger"), ColorOf(Dot("EllipseSyncConnection")));
    }

    [AvaloniaFact]
    public void ConnectionDot_Connected_IsGreen()
    {
        var dot = Dot("EllipseSyncConnection");
        dot.Classes.Add("connected");

        Assert.Equal(Token("StatusSuccess"), ColorOf(dot));
    }

    [AvaloniaFact]
    public void ConnectionDot_IsGrayWhileConnecting_EvenWhenConnected()
    {
        var dot = Dot("EllipseSyncConnection");
        dot.Classes.Add("connected");
        dot.Classes.Add("connecting");

        Assert.Equal(Token("IconMuted"), ColorOf(dot));
    }

    [AvaloniaFact]
    public void ConnectionDot_ConnectedButNotInSync_IsOrange()
    {
        var dot = Dot("EllipseSyncConnection");
        dot.Classes.Add("connected");
        dot.Classes.Add("unsynced");

        Assert.Equal(Token("StatusWarning"), ColorOf(dot));
    }

    [AvaloniaFact]
    public void ConnectionDot_IsRed_WhenNotInSyncAndNotConnected()
    {
        var dot = Dot("EllipseSyncConnection");
        dot.Classes.Add("unsynced");

        Assert.Equal(Token("StatusDanger"), ColorOf(dot));
    }

    [AvaloniaFact]
    public void ConnectionDot_IsGrayWhileConnecting_EvenWhenNotInSync()
    {
        var dot = Dot("EllipseSyncConnection");
        dot.Classes.Add("connected");
        dot.Classes.Add("unsynced");
        dot.Classes.Add("connecting");

        Assert.Equal(Token("IconMuted"), ColorOf(dot));
    }

    // A dot is a small shape with no text: it needs a contrast of 3:1 or more on the window and on the panels.
    [AvaloniaTheory]
    [InlineData("StatusDisconnectedBrush")]
    [InlineData("StatusConnectedBrush")]
    [InlineData("StatusUnsyncedBrush")]
    [InlineData("StatusPendingBrush")]
    public void ADot_OnTheWindowAndOnAPanel_CanBeSeen(string brush)
    {
        var dot = ((ISolidColorBrush)Application.Current!.FindResource(brush)!).Color;

        foreach (var surface in new[] { "SurfaceWindow", "SurfaceSide", "SurfacePanel", "SurfaceCard", "SurfaceToolbar" })
            Assert.True(CMiX.UI.ColorMath.ColorMix.Contrast(dot, Token(surface)) >= 3, $"{brush} on {surface}: {CMiX.UI.ColorMath.ColorMix.Contrast(dot, Token(surface)):0.00}");
    }
}
