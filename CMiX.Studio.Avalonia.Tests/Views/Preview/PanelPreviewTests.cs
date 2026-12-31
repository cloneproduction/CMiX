// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Preview;
using CMiX.Studio.Avalonia.Shell.Areas;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views.Preview;
using CMiX.Studio.Avalonia.Views.Shell.Areas;
using CMiX.UI.Entries;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Preview;

// The panel ticks the receiver on each frame while it is in a window. Headless has no GPU interop.
public class PanelPreviewTests : IDisposable
{
    private const uint FormatUnorm = 28;

    private readonly TestWindows windows = new();
    private readonly FakeTimeProvider time = new();
    private readonly string senderName = Guid.NewGuid().ToString();

    public void Dispose() => windows.Dispose();

    private static void RunFrames()
    {
        for (var frame = 0; frame < 5; frame++)
        {
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Dispatcher.UIThread.RunJobs();
        }
    }

    [AvaloniaFact]
    public void Show_ASenderWithFormat28_ShowsTheMessageOfNoGpuPreview()
    {
        using var receiver = new PreviewReceiver(new Log(time), time, new PreviewImage(), senderName);
        using var map = SpoutTestMap.Create(senderName, FormatUnorm);
        var panel = new PanelPreview { DataContext = receiver };
        var window = windows.Add(new Window { Content = panel, Width = 400, Height = 300 });
        window.Show();
        RunFrames();

        var message = panel.FindControl<TextBlock>("message")!;
        Assert.Equal(PreviewProblem.NoGpuPreview, receiver.Problem);
        Assert.Equal("No GPU preview in this rendering mode.", message.Text);
        Assert.True(message.IsVisible);
    }

    [AvaloniaFact]
    public void Language_ChangedTwoTimes_TranslatesTheMessage()
    {
        using var receiver = new PreviewReceiver(new Log(time), time, new PreviewImage(), senderName);
        using var map = SpoutTestMap.Create(senderName, FormatUnorm);
        var panel = new PanelPreview { DataContext = receiver };
        windows.Add(new Window { Content = panel, Width = 400, Height = 300 }).Show();
        RunFrames();
        var message = panel.FindControl<TextBlock>("message")!;

        LanguageScope.ChangeTwoTimes(
            () => Assert.Equal("此渲染模式不支持 GPU 预览。", message.Text),
            () => Assert.Equal("No GPU preview in this rendering mode.", message.Text));
    }

    [AvaloniaFact]
    public void Remove_APanelInAWindow_DetachesItFromTheReceiver()
    {
        using var receiver = new PreviewReceiver(new Log(time), time, new PreviewImage(), senderName);
        var panel = new PanelPreview { DataContext = receiver };
        var window = windows.Add(new Window { Content = panel, Width = 400, Height = 300 });
        window.Show();
        RunFrames();
        Assert.Equal(1, receiver.AttachedCount);

        window.Content = null;
        RunFrames();

        Assert.Equal(0, receiver.AttachedCount);
    }

    // Shows the preview on the right side of the main window, next to the tree. Gives the area of the preview.
    private PanelSide ShowPreview(TreeMainScreen screen)
    {
        TestServiceProviderFactory.ShowChoice(screen.Window, PanelChoice.Preview, PanelSidePosition.Right);
        TestServiceProviderFactory.Pump();
        return TestServiceProviderFactory.PanelSideAt(screen.Window, PanelSidePosition.Right);
    }

    private static string? HeaderText(PanelSide panel) =>
        panel.GetVisualDescendants().OfType<EntryContent>().Single(entry => entry.Name == "headerContent").Text;

    private static void Select(TreeMainScreen screen, TreeNode node)
    {
        screen.Tree.Selection.SelectedNode = node;
        TestServiceProviderFactory.Pump();
    }

    [AvaloniaFact]
    public void Select_ALayer_NamesItInTheHeader()
    {
        var screen = TreeMainScreen.Show(windows, layers: 2);
        var panel = ShowPreview(screen);
        screen.Layer(0).Name.Value = "Front";

        Select(screen, screen.LayerNode(0));

        Assert.Equal(screen.Layer(0).ID, screen.ViewModel.Project.PreviewItem.Value);
        Assert.Equal("Front", HeaderText(panel));
    }

    [AvaloniaFact]
    public void Pin_On_KeepsThePreviewItem()
    {
        var screen = TreeMainScreen.Show(windows, layers: 2);
        var panel = ShowPreview(screen);
        var pin = panel.GetVisualDescendants().OfType<ToggleButton>().Single(toggle => toggle.Name == "pinToggle");
        var preview = screen.ViewModel.Project.PreviewItem;
        Select(screen, screen.LayerNode(0));

        pin.IsChecked = true;
        Select(screen, screen.LayerNode(1));
        Assert.Equal(screen.Layer(0).ID, preview.Value);
        Assert.True(screen.ViewModel.PreviewSelection.IsPinned);

        pin.IsChecked = false;
        Assert.Equal(screen.Layer(1).ID, preview.Value);

        pin.IsChecked = true;
        Select(screen, screen.LayerNode(0));
        Assert.Equal(screen.Layer(1).ID, preview.Value);
        Assert.Equal(screen.Layer(1).Name.Value, HeaderText(panel));
    }

    [AvaloniaFact]
    public void Pin_InTheHeader_IsAtTheRightEnd()
    {
        var screen = TreeMainScreen.Show(windows, layers: 1);
        var panel = ShowPreview(screen);
        var header = panel.GetVisualDescendants().OfType<Border>().Single(border => border.Name == "bar");
        var pin = panel.GetVisualDescendants().OfType<ToggleButton>().Single(toggle => toggle.Name == "pinToggle");

        var right = pin.TranslatePoint(new Point(pin.Bounds.Width, 0), header)!.Value.X;

        Assert.True(header.Bounds.Width - right < pin.Bounds.Width, $"The pin ends at {right} in a header of {header.Bounds.Width}.");
    }

    [AvaloniaFact]
    public void DataContext_ANewReceiver_MovesThePanelToIt()
    {
        using var first = new PreviewReceiver(new Log(time), time, new PreviewImage(), senderName);
        using var second = new PreviewReceiver(new Log(time), time, new PreviewImage(), senderName);
        var panel = new PanelPreview { DataContext = first };
        var window = windows.Add(new Window { Content = panel, Width = 400, Height = 300 });
        window.Show();
        RunFrames();

        panel.DataContext = second;
        RunFrames();

        Assert.Equal(0, first.AttachedCount);
        Assert.Equal(1, second.AttachedCount);
    }
}
