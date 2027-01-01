// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Preview;
using CMiX.Studio.Avalonia.Preview.Guides;
using CMiX.Studio.Avalonia.Shell.Areas;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views.Preview;
using CMiX.Studio.Avalonia.Views.Shell.Areas;
using CMiX.Studio.Avalonia.Views.Shell.Windows;
using CMiX.UI.Entries;
using CMiX.UI.KeyHints;
using Microsoft.Extensions.DependencyInjection;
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

    [AvaloniaFact]
    public void Remove_ThenAddThePanelTwoTimes_LeavesNoPanelOnTheReceiver()
    {
        using var receiver = new PreviewReceiver(new Log(time), time, new PreviewImage(), senderName);
        var panel = new PanelPreview { DataContext = receiver };
        var window = windows.Add(new Window { Width = 400, Height = 300 });
        window.Show();

        for (var round = 0; round < 2; round++)
        {
            window.Content = panel;
            RunFrames();
            Assert.Equal(1, receiver.AttachedCount);

            window.Content = null;
            RunFrames();
            Assert.Equal(0, receiver.AttachedCount);
        }
    }

    // The receiver reads the clock one time in each tick.
    private sealed class TickCounter : TimeProvider
    {
        public int Count { get; private set; }

        public override long GetTimestamp() => ++Count;
    }

    [AvaloniaFact]
    public void DataContext_RemovedThenSetAgain_TicksOneTimeOnEachFrame()
    {
        var ticks = new TickCounter();
        using var receiver = new PreviewReceiver(new Log(time), ticks, new PreviewImage(), senderName);
        var panel = new PanelPreview { DataContext = receiver };
        var window = windows.Add(new Window { Content = panel, Width = 400, Height = 300 });
        window.Show();
        AnimationFrames.RunUntil(() => ticks.Count > 0);

        panel.DataContext = null;
        panel.DataContext = receiver;
        var ticksBefore = ticks.Count;
        var frames = 0;
        window.RequestAnimationFrame(CountFrame);
        AnimationFrames.RunUntil(() => frames >= 5);

        Assert.InRange(frames, 5, int.MaxValue);
        Assert.Equal(frames, ticks.Count - ticksBefore);

        void CountFrame(TimeSpan now)
        {
            frames++;
            window.RequestAnimationFrame(CountFrame);
        }
    }

    private static string KeyOfFit(PanelPreview panel) =>
        KeyHintSource.GetHints(panel)!.Single(hint => hint.Words == "fit").Keys.Single();

    [AvaloniaFact]
    public void Remove_ThenAddThePanelTwoTimes_FollowsTheShortcutsOnlyInTheWindow()
    {
        var context = TestServiceProviderFactory.Create().GetRequiredService<WindowContext>();
        var panel = new PanelPreview();
        var window = windows.Add(new Window { Width = 400, Height = 300 });
        WindowContext.SetContext(window, context);
        window.Show();

        foreach (var (inWindow, outside) in new[] { (Key.J, Key.K), (Key.L, Key.M) })
        {
            window.Content = panel;
            RunFrames();
            context.Shortcuts.Set(ShortcutCommands.PreviewFit, new KeyGesture(inWindow));
            Assert.Equal(inWindow.ToString(), KeyOfFit(panel));

            window.Content = null;
            RunFrames();
            var last = KeyHintSource.GetHints(panel);
            context.Shortcuts.Set(ShortcutCommands.PreviewFit, new KeyGesture(outside));
            Assert.Same(last, KeyHintSource.GetHints(panel));
        }

        window.Content = panel;
        RunFrames();
        Assert.Equal(nameof(Key.M), KeyOfFit(panel));
    }

    [AvaloniaFact]
    public void Show_InAWindowWithoutContext_HasNoHints()
    {
        var panel = new PanelPreview();
        windows.Add(new Window { Content = panel, Width = 400, Height = 300 }).Show();
        RunFrames();

        Assert.Null(KeyHintSource.GetHints(panel));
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
    public void Pin_InTheHeader_IsNextToTheFitButton()
    {
        var screen = TreeMainScreen.Show(windows, layers: 1);
        var panel = ShowPreview(screen);
        var fit = panel.GetVisualDescendants().OfType<ToggleButton>().Single(toggle => toggle.Name == "fitToggle");
        var pin = panel.GetVisualDescendants().OfType<ToggleButton>().Single(toggle => toggle.Name == "pinToggle");

        var gap = -pin.TranslatePoint(new Point(pin.Bounds.Width, 0), fit)!.Value.X;

        Assert.InRange(gap, 0, pin.Bounds.Width);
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

    // Shows an image of 200 x 100 with no GPU: the receiver keeps the image when it finds no interop.
    private Window ShowImage(PanelPreview panel, FakePreviewImage image, PreviewReceiver receiver)
    {
        panel.DataContext = receiver;
        var window = windows.Add(new Window { Content = panel, Width = 400, Height = 300 });
        window.Show();
        image.Import(1, 200, 100);
        AnimationFrames.RunUntil(() => Checkerboard(panel).Bounds.Width > 0);
        return window;
    }

    private static Border Checkerboard(PanelPreview panel) => panel.FindControl<Border>("checkerboard")!;

    [AvaloniaFact]
    public void Show_AnImage_PutsTheCheckerboardBehindIt()
    {
        var image = new FakePreviewImage { ReadInteropResult = false };
        using var receiver = new PreviewReceiver(new Log(time), time, image, senderName);
        using var map = SpoutTestMap.Create(senderName, FormatUnorm);
        var zoom = new PreviewZoom();
        var panel = new PanelPreview { Zoom = zoom };

        ShowImage(panel, image, receiver);

        Assert.Equal(new Rect(0, 50, 400, 200), zoom.ImageRect);
        Assert.True(Checkerboard(panel).IsVisible);
        Assert.Equal(zoom.ImageRect, Checkerboard(panel).Bounds);
        Assert.False(Checkerboard(panel).IsHitTestVisible);
    }

    [AvaloniaFact]
    public void Sender_Lost_HidesTheCheckerboard()
    {
        var image = new FakePreviewImage { ReadInteropResult = false };
        using var receiver = new PreviewReceiver(new Log(time), time, image, senderName);
        var panel = new PanelPreview { Zoom = new PreviewZoom() };
        using (SpoutTestMap.Create(senderName, FormatUnorm))
        {
            ShowImage(panel, image, receiver);
            Assert.True(Checkerboard(panel).IsVisible);
        }

        AnimationFrames.RunUntil(() => receiver.Problem == PreviewProblem.NoSender && !Checkerboard(panel).IsVisible);

        Assert.Equal(PreviewProblem.NoSender, receiver.Problem);
        Assert.False(Checkerboard(panel).IsVisible);
    }

    [AvaloniaFact]
    public void Show_NoImage_ShowsNoCheckerboard()
    {
        using var receiver = new PreviewReceiver(new Log(time), time, new PreviewImage(), senderName);
        var panel = new PanelPreview { DataContext = receiver, Zoom = new PreviewZoom() };
        windows.Add(new Window { Content = panel, Width = 400, Height = 300 }).Show();
        RunFrames();

        Assert.False(Checkerboard(panel).IsVisible);
    }

    [AvaloniaFact]
    public void Fill_AnImageLargerThanThePanel_IsCutByTheHosts()
    {
        var image = new FakePreviewImage { ReadInteropResult = false };
        using var receiver = new PreviewReceiver(new Log(time), time, image, senderName);
        using var map = SpoutTestMap.Create(senderName, FormatUnorm);
        var zoom = new PreviewZoom();
        var panel = new PanelPreview { Zoom = zoom };
        ShowImage(panel, image, receiver);

        zoom.Fill();
        RunFrames();

        var checkerboardHost = (Canvas)Checkerboard(panel).Parent!;
        Assert.Equal(new Rect(-100, 0, 600, 300), Checkerboard(panel).Bounds);
        Assert.Equal(new Size(400, 300), checkerboardHost.Bounds.Size);
        Assert.True(checkerboardHost.ClipToBounds);
        Assert.True(panel.FindControl<Panel>("imageHost")!.ClipToBounds);
    }

    [AvaloniaFact]
    public void GuidesAndZoom_Changed_ReachTheGuidesOverTheImage()
    {
        var firstGuides = new PreviewGuides();
        var firstZoom = new PreviewZoom();
        var secondGuides = new PreviewGuides();
        var secondZoom = new PreviewZoom();
        var panel = new PanelPreview { Guides = firstGuides, Zoom = firstZoom };
        windows.Add(new Window { Content = panel, Width = 400, Height = 300 }).Show();
        var guides = panel.FindControl<FrameGuides>("guides")!;
        Assert.Same(firstGuides, guides.Guides);
        Assert.Same(firstZoom, guides.Zoom);

        panel.Guides = secondGuides;
        panel.Zoom = secondZoom;

        var layers = ((Panel)guides.Parent!).Children;
        Assert.Same(secondGuides, guides.Guides);
        Assert.Same(secondZoom, guides.Zoom);
        Assert.Equal(new Size(400, 300), guides.Bounds.Size);
        Assert.True(guides.ClipToBounds);
        Assert.False(guides.IsHitTestVisible);
        Assert.Equal(layers.IndexOf(panel.FindControl<Panel>("imageHost")!) + 1, layers.IndexOf(guides));
        Assert.Equal(layers.IndexOf(panel.FindControl<TextBlock>("message")!) - 1, layers.IndexOf(guides));
    }

    [AvaloniaFact]
    public void Size_Changed_MovesTheCheckerboardWithTheImage()
    {
        var image = new FakePreviewImage { ReadInteropResult = false };
        using var receiver = new PreviewReceiver(new Log(time), time, image, senderName);
        using var map = SpoutTestMap.Create(senderName, FormatUnorm);
        var panel = new PanelPreview { Zoom = new PreviewZoom() };
        var window = ShowImage(panel, image, receiver);

        window.Width = 200;
        AnimationFrames.RunUntil(() => Checkerboard(panel).Bounds.Width == 200);
        Assert.Equal(new Rect(0, 100, 200, 100), Checkerboard(panel).Bounds);

        image.Import(1, 100, 300);
        AnimationFrames.RunUntil(() => Checkerboard(panel).Bounds.Width == 100);
        Assert.Equal(new Rect(50, 0, 100, 300), Checkerboard(panel).Bounds);
    }

    [AvaloniaFact]
    public void Scaling_Changed_KeepsTheScaleInPixelsOfTheScreen()
    {
        var image = new FakePreviewImage { ReadInteropResult = false };
        using var receiver = new PreviewReceiver(new Log(time), time, image, senderName);
        using var map = SpoutTestMap.Create(senderName, FormatUnorm);
        var zoom = new PreviewZoom();
        var panel = new PanelPreview { Zoom = zoom };
        var window = ShowImage(panel, image, receiver);
        zoom.SetScale(1);

        TestWindows.SetScale(window, 2);
        AnimationFrames.RunUntil(() => Checkerboard(panel).Bounds.Width == 100);

        Assert.Equal(1, zoom.Scale);
        Assert.Equal(new Size(100, 50), Checkerboard(panel).Bounds.Size);
    }

    [AvaloniaFact]
    public void Remove_ThenAddThePanel_FollowsTheZoomAgain()
    {
        var image = new FakePreviewImage { ReadInteropResult = false };
        using var receiver = new PreviewReceiver(new Log(time), time, image, senderName);
        using var map = SpoutTestMap.Create(senderName, FormatUnorm);
        var zoom = new PreviewZoom();
        var panel = new PanelPreview { Zoom = zoom };
        var window = ShowImage(panel, image, receiver);

        window.Content = null;
        RunFrames();
        zoom.Update(new Size(400, 300), new PixelSize(200, 100), 1);
        Assert.False(Checkerboard(panel).IsVisible);

        window.Content = panel;
        image.Import(1, 200, 100);
        AnimationFrames.RunUntil(() => receiver.AttachedCount == 1 && receiver.Problem == PreviewProblem.NoGpuPreview);
        zoom.Fill();
        AnimationFrames.RunUntil(() => Checkerboard(panel).Bounds.Width == 600);
        Assert.Equal(new Rect(-100, 0, 600, 300), Checkerboard(panel).Bounds);
    }

    [AvaloniaFact]
    public void Zoom_Replaced_LeavesTheOldZoom()
    {
        var image = new FakePreviewImage { ReadInteropResult = false };
        using var receiver = new PreviewReceiver(new Log(time), time, image, senderName);
        using var map = SpoutTestMap.Create(senderName, FormatUnorm);
        var first = new PreviewZoom();
        var second = new PreviewZoom();
        var panel = new PanelPreview { Zoom = first };
        ShowImage(panel, image, receiver);

        panel.Zoom = second;
        AnimationFrames.RunUntil(() => second.Scale > 0);
        first.Fill();
        RunFrames();

        Assert.Equal(new Rect(0, 50, 400, 200), second.ImageRect);
        Assert.Equal(second.ImageRect, Checkerboard(panel).Bounds);
    }

    [AvaloniaFact]
    public void Source_Changed_KeepsTheZoomOfTheSide()
    {
        var screen = TreeMainScreen.Show(windows, layers: 1);
        var right = ShowPreview(screen);
        TestServiceProviderFactory.ShowChoice(screen.Window, PanelChoice.Preview, PanelSidePosition.Left);
        var left = TestServiceProviderFactory.PanelSideAt(screen.Window, PanelSidePosition.Left);
        var zoom = right.PreviewArea!.Zoom;
        var receiver = right.PreviewArea!.Receiver;

        right.Source = screen.ViewModel.PreviewSources.Outputs.First(output => output.IsUsed).Text;
        TestServiceProviderFactory.Pump();

        Assert.NotSame(receiver, right.PreviewArea!.Receiver);
        Assert.Same(zoom, PreviewIn(right).Zoom);
        Assert.NotNull(PreviewIn(left).Zoom);
        Assert.NotSame(zoom, PreviewIn(left).Zoom);
    }

    private static PanelPreview PreviewIn(PanelSide side) => side.GetVisualDescendants().OfType<PanelPreview>().Single();
}
