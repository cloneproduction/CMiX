// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Shell.Menus;
using CMiX.Studio.Avalonia.Views.Shell.Networking;
using CMiX.Studio.Avalonia.Views.Shell.Windows;
using CMiX.UI.Controls.Buttons;
using CMiX.UI.Controls.Texts;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Windows;

// The title bar of the main window: one line, its double click and its buttons.
public class MainWindowTitleBarTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private MainWindow Show(double width)
    {
        var (_, window, _) = windows.ShowMainWindow();
        window.Width = width;
        TestServiceProviderFactory.Pump();
        return window;
    }

    private static T Part<T>(Window window) where T : Control => window.GetVisualDescendants().OfType<T>().First();

    private static Rect BoundsIn(Window window, Control control) =>
        new(control.TranslatePoint(default, window)!.Value, control.Bounds.Size);

    private static double Token(string key) => (double)Application.Current!.FindResource(key)!;

    private static void DoubleClick(Window window, Point point)
    {
        for (var i = 0; i < 2; i++)
        {
            window.MouseDown(point, MouseButton.Left);
            window.MouseUp(point, MouseButton.Left);
        }
        TestServiceProviderFactory.Pump();
    }

    [AvaloniaFact]
    public void Show_TheTitleBar_IsOneLineOfTitleBarHeight()
    {
        var window = Show(908);
        var bar = BoundsIn(window, window.FindControl<Border>("titleBar")!);
        var name = BoundsIn(window, window.FindControl<TextBlockTrimmed>("projectName")!);

        Assert.Equal(Token("TitleBarHeight"), bar.Height);
        Assert.Equal(bar.Center.Y, BoundsIn(window, Part<MenuMain>(window)).Center.Y, 1.0);
        Assert.Equal(bar.Center.Y, BoundsIn(window, Part<ButtonSyncStatus>(window)).Center.Y, 1.0);
        Assert.Equal(bar.Center.Y, name.Center.Y, 1.0);
        Assert.Equal(bar.Center.X, name.Center.X, 1.0);
    }

    [AvaloniaFact]
    public void Show_TheWindowButtons_FillTheCornerOfTheWindow()
    {
        var window = Show(908);
        var buttons = Part<ToolbarWindow>(window).GetVisualDescendants().OfType<ButtonIcon>().ToList();

        Assert.Equal(3, buttons.Count);
        Assert.All(buttons, button => Assert.Equal(new Size(Token("TitleBarButtonWidth"), Token("TitleBarHeight")), button.Bounds.Size));
        var close = BoundsIn(window, buttons.Single(button => button.IconKey == "Close"));
        Assert.Equal(new Point(window.ClientSize.Width, 0), close.TopRight);
    }

    [AvaloniaFact]
    public void DoubleClick_TheProjectName_MaximizesThenRestoresTheWindow()
    {
        var window = Show(908);
        var maximize = Part<ToolbarWindow>(window).FindControl<ButtonIcon>("maximizeButton")!;
        Assert.Equal("Maximize", maximize.IconKey);

        DoubleClick(window, BoundsIn(window, window.FindControl<TextBlockTrimmed>("projectName")!).Center);
        Assert.Equal(WindowState.Maximized, window.WindowState);
        Assert.Equal("Restore", maximize.IconKey);

        DoubleClick(window, BoundsIn(window, window.FindControl<TextBlockTrimmed>("projectName")!).Center);
        Assert.Equal(WindowState.Normal, window.WindowState);
        Assert.Equal("Maximize", maximize.IconKey);
    }

    [AvaloniaFact]
    public void DoubleClick_TheEmptyPartOfTheBar_MaximizesTheWindow()
    {
        var window = Show(908);
        var menu = BoundsIn(window, Part<MenuMain>(window));

        DoubleClick(window, new Point(menu.Right + 5, menu.Center.Y));

        Assert.Equal(WindowState.Maximized, window.WindowState);
    }

    [AvaloniaFact]
    public void DoubleClick_AMenuOfTheBar_KeepsTheWindowState()
    {
        var window = Show(908);

        DoubleClick(window, BoundsIn(window, MenuMainEntries.TopItem(window, "File")).Center);

        Assert.Equal(WindowState.Normal, window.WindowState);
    }

    [AvaloniaFact]
    public void Language_ChangedTwoTimes_TranslatesTheTitleAndTheSyncStatus()
    {
        var (provider, window, viewModel) = windows.ShowMainWindow();
        var name = window.FindControl<TextBlockTrimmed>("projectName")!;
        var status = SyncTextOf(window);
        viewModel.NetworkStatus.Attach();

        LanguageScope.ChangeTwoTimes(provider.GetRequiredService<InterfaceState>(),
            () =>
            {
                Assert.Equal("（未保存）", name.Text);
                Assert.Equal("未启动", status.Text);
            },
            () =>
            {
                Assert.Equal("(Unsaved)", name.Text);
                Assert.Equal("Not started", status.Text);
            });

        viewModel.ProjectFile.ProjectPath = "D:/Shows/Remove.cmix";
        LanguageScope.ChangeTwoTimes(provider.GetRequiredService<InterfaceState>(),
            () => Assert.Equal("Remove.cmix", name.Text), () => Assert.Equal("Remove.cmix", name.Text));
    }

    [AvaloniaTheory]
    [InlineData(908, true)]
    [InlineData(500, false)]
    public void Show_AWidth_ShowsTheSyncTextOnlyWhenThereIsRoom(double width, bool shown)
    {
        var window = Show(width);

        Assert.Equal(shown, SyncTextOf(window).IsEffectivelyVisible);
    }

    private static TextBlock SyncTextOf(MainWindow window) =>
        Part<ButtonSyncStatus>(window).FindControl<ContentControl>("syncState")!.GetVisualDescendants().OfType<TextBlock>().Single();
}
