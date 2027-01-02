// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using CMiX.Core.Tests.Support;
using CMiX.Foundation.Networking.Sync.Peers;
using CMiX.Foundation.Networking.Sync.Store;
using CMiX.Studio.Avalonia.Shell.Areas;
using CMiX.Studio.Avalonia.Shell.Networking;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Shell.Windows;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Shell.Networking;
using CMiX.Studio.Avalonia.Views.Shell.Windows;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Panels;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.PanelNetworkScreen;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Networking;

// The Network panel in the areas of the main window, alone and two times at the same time.
public class PanelNetworkAreaTests : IDisposable
{
    private readonly TestWindows windows = new();
    private readonly FakeTimeProvider time = new();
    private readonly MainWindow window;
    private readonly Main main;

    public PanelNetworkAreaTests()
    {
        (_, window, main) = windows.ShowMainWindow(services => services.AddSingleton<TimeProvider>(time));
        window.Width = 1800;
        window.Height = 900;
        window.Settle();
    }

    public void Dispose() => windows.Dispose();

    private EngineList Engines => main.NetworkStatus.Engines;

    private string[] Names => Engines.Slots.Others.Select(row => row.Name).ToArray();

    private void Show(PanelChoice choice, PanelSidePosition position)
    {
        TestServiceProviderFactory.ShowChoice(main, choice, position);
        window.Settle();
    }

    private T PartAt<T>(PanelSidePosition position) where T : Control =>
        TestServiceProviderFactory.PanelSideAt(window, position).GetVisualDescendants().OfType<T>().Single();

    private ListBoxCMiX ListAt(PanelSidePosition position) => PartAt<PanelNetwork>(position).FindControl<ListBoxCMiX>("engineList")!;

    private void Read(params PeerInfo[] engines)
    {
        time.Now += 2 * time.TimestampFrequency;
        main.NetworkStatus.AddReading(new PeersListedEventArgs(engines, new StreamPosition(1000, 0)));
        Tick();
    }

    private void Tick()
    {
        main.NetworkStatus.Tick();
        window.Settle();
    }

    private void ReadFor(int seconds, params PeerInfo[] engines)
    {
        for (var second = 0; second < seconds; second += 2)
            Read(engines);
    }

    private void AssertShown(PanelSidePosition position, int engines, string selected)
    {
        Assert.Same(main.NetworkStatus, PartAt<ToolbarNetwork>(position).DataContext);
        Assert.Same(main.NetworkStatus, PartAt<PanelNetwork>(position).DataContext);
        Assert.Equal(engines, PartAt<PanelNetwork>(position).GetVisualDescendants().OfType<EntryEngine>().Count(entry => entry.IsEffectivelyVisible));
        Assert.Equal(selected, Assert.IsType<EngineSlot>(ListAt(position).SelectedItem).Engine.Name);
    }

    [AvaloniaFact]
    public void Show_AfterAnotherChoice_KeepsTheEnginesAndTheSelection()
    {
        Read(PanelNetworkScreen.Engines(6));
        Engines.Slots.SelectedSlot = Engines.Slots.Items[2];

        for (var round = 0; round < 3; round++)
        {
            Show(PanelChoice.Network, PanelSidePosition.Left);
            AssertShown(PanelSidePosition.Left, 6, "DL-WALL-04");

            Show(PanelChoice.Log, PanelSidePosition.Left);
            Assert.Empty(window.GetVisualDescendants().OfType<PanelNetwork>());
            Assert.Empty(window.GetVisualDescendants().OfType<ToolbarNetwork>());
            Assert.Equal("DL-WALL-04", Engines.Slots.Selected?.Name);
            Read(PanelNetworkScreen.Engines(6));
        }
    }

    [AvaloniaFact]
    public void Show_InTwoAreas_ShowsTheEnginesInBothAndHidesOneAlone()
    {
        Read(PanelNetworkScreen.Engines(6));
        Engines.Slots.SelectedSlot = Engines.Slots.Items[2];
        Show(PanelChoice.Network, PanelSidePosition.Left);

        foreach (var (hidden, kept) in new[] { (PanelSidePosition.Right, PanelSidePosition.Left), (PanelSidePosition.Left, PanelSidePosition.Right) })
        {
            Show(PanelChoice.Network, hidden);
            Show(PanelChoice.Network, kept);
            AssertShown(hidden, 6, "DL-WALL-04");
            AssertShown(kept, 6, "DL-WALL-04");

            Show(PanelChoice.Log, hidden);
            AssertShown(kept, 6, "DL-WALL-04");
        }
    }

    // A panel that is not on the screen does not scroll, and one that comes back does it again.
    [AvaloniaFact]
    public void Seek_AfterTheAreaWasHidden_ShowsTheLineInTheNewPanelOnly()
    {
        Show(PanelChoice.Network, PanelSidePosition.Left);
        Read(PanelNetworkScreen.Engines(43));

        for (var round = 0; round < 2; round++)
        {
            var hidden = ListAt(PanelSidePosition.Left);
            Show(PanelChoice.Log, PanelSidePosition.Left);
            var offset = hidden.Scroll!.Offset;
            Engines.Slots.Seek(Engines.Slots.Others[15]);
            window.Settle();
            Assert.Equal(offset, hidden.Scroll!.Offset);

            Show(PanelChoice.Network, PanelSidePosition.Left);
            Assert.Null(ListAt(PanelSidePosition.Left).ContainerFromIndex(30));
            Engines.Slots.Seek(Engines.Slots.Others[30]);
            window.Settle();
            Assert.NotNull(ListAt(PanelSidePosition.Left).ContainerFromIndex(30));
        }
    }

    private void ToggleMaximizeRight()
    {
        main.Areas.ToggleMaximizeArea(main.Areas.Leaves()[(int)PanelSidePosition.Right]);
        window.Settle();
    }

    private void SeekWhileRightIsMaximized(int index)
    {
        ToggleMaximizeRight();
        Engines.Slots.Seek(Engines.Slots.Others[index]);
        window.Settle();
        ToggleMaximizeRight();
    }

    [AvaloniaFact]
    public void Seek_WhileAnotherAreaIsMaximized_ShowsTheLineAfterIt()
    {
        Read(PanelNetworkScreen.Engines(43));
        Show(PanelChoice.Network, PanelSidePosition.Left);

        foreach (var index in new[] { 30, 5, 38 })
        {
            Assert.Null(ListAt(PanelSidePosition.Left).ContainerFromIndex(index));
            SeekWhileRightIsMaximized(index);
            Assert.NotNull(ListAt(PanelSidePosition.Left).ContainerFromIndex(index));
        }
    }

    // The list had no line at its last layout.
    [AvaloniaFact]
    public void Seek_WhenTheEnginesCameWhileAnotherAreaIsMaximized_ShowsTheLineAfterIt()
    {
        Show(PanelChoice.Network, PanelSidePosition.Left);
        ToggleMaximizeRight();
        Read(PanelNetworkScreen.Engines(43));
        Engines.Slots.Seek(Engines.Slots.Others[30]);
        window.Settle();
        ToggleMaximizeRight();

        Assert.NotNull(ListAt(PanelSidePosition.Left).ContainerFromIndex(30));
    }

    // A panel that was never laid out has no list to scroll yet.
    [AvaloniaFact]
    public void Seek_BeforeTheFirstLayoutOfThePanel_KeepsTheTopAndTheNextOneShowsTheLine()
    {
        Read(PanelNetworkScreen.Engines(43));
        ToggleMaximizeRight();
        Show(PanelChoice.Network, PanelSidePosition.Left);
        Engines.Slots.Seek(Engines.Slots.Others[30]);
        window.Settle();
        ToggleMaximizeRight();
        Assert.Equal(0, ListAt(PanelSidePosition.Left).Scroll!.Offset.Y);

        SeekWhileRightIsMaximized(30);
        Assert.NotNull(ListAt(PanelSidePosition.Left).ContainerFromIndex(30));
    }

    // The pointer holds the order for both lists. The list without the pointer goes away and changes nothing.
    [AvaloniaFact]
    public void Order_WhenTheListWithoutThePointerGoesAway_StillWaits()
    {
        ShowTwoListsSortedByGpu();
        var loads = new[] { EnginesTurned(6), PanelNetworkScreen.Engines(6) };

        for (var round = 0; round < 2; round++)
        {
            var before = Names;
            window.Hover(ListAt(PanelSidePosition.Left));
            Show(PanelChoice.Log, PanelSidePosition.Right);
            ReadFor(24, loads[round]);
            Assert.Equal(before, Names);

            window.Hover(PartAt<PanelNetwork>(PanelSidePosition.Left).FindControl<ListBoxItem>("primaryEntry")!);
            Tick();
            Assert.Equal(before.Reverse(), Names);
            Show(PanelChoice.Network, PanelSidePosition.Right);
        }
    }

    [AvaloniaFact]
    public void Order_WhenTheListWithThePointerGoesAway_DoesNotWait()
    {
        ShowTwoListsSortedByGpu();
        var loads = new[] { EnginesTurned(6), PanelNetworkScreen.Engines(6) };

        for (var round = 0; round < 2; round++)
        {
            var before = Names;
            window.Hover(ListAt(PanelSidePosition.Left));
            ReadFor(24, loads[round]);
            Assert.Equal(before, Names);

            Show(PanelChoice.Log, PanelSidePosition.Left);
            Tick();
            Assert.Equal(before.Reverse(), Names);
            Show(PanelChoice.Network, PanelSidePosition.Left);
        }
    }

    [AvaloniaFact]
    public void Order_WhenThePointerGoesFromOneListToTheOther_WaitsUntilItLeavesBoth()
    {
        ShowTwoListsSortedByGpu();
        var loads = new[] { EnginesTurned(6), PanelNetworkScreen.Engines(6) };

        for (var round = 0; round < 2; round++)
        {
            var before = Names;
            foreach (var position in new[] { PanelSidePosition.Left, PanelSidePosition.Right, PanelSidePosition.Left })
            {
                window.Hover(ListAt(position));
                ReadFor(12, loads[round]);
                Assert.Equal(before, Names);
            }

            window.Hover(PartAt<ToolbarNetwork>(PanelSidePosition.Left));
            Tick();
            Assert.Equal(before.Reverse(), Names);
        }
    }

    // An enter that comes two times is one hold.
    [AvaloniaFact]
    public void Order_AfterTwoEntersAndOneExit_DoesNotWait()
    {
        ShowTwoListsSortedByGpu();
        var loads = new[] { EnginesTurned(6), PanelNetworkScreen.Engines(6) };

        for (var round = 0; round < 2; round++)
        {
            var before = Names;
            var list = ListAt(PanelSidePosition.Left);
            RaisePointer(list, InputElement.PointerEnteredEvent);
            RaisePointer(list, InputElement.PointerEnteredEvent);
            ReadFor(24, loads[round]);
            Assert.Equal(before, Names);

            RaisePointer(list, InputElement.PointerExitedEvent);
            Tick();
            Assert.Equal(before.Reverse(), Names);
        }
    }

    private void RaisePointer(Control target, RoutedEvent routedEvent) =>
        target.RaiseEvent(new PointerEventArgs(routedEvent, target, new Pointer(Pointer.GetNextFreeId(), PointerType.Mouse, true), window, default, 0,
            new PointerPointProperties(RawInputModifiers.None, PointerUpdateKind.Other), KeyModifiers.None));

    private void ShowTwoListsSortedByGpu()
    {
        Show(PanelChoice.Network, PanelSidePosition.Left);
        Show(PanelChoice.Network, PanelSidePosition.Right);
        Read(PanelNetworkScreen.Engines(6));
        Engines.Slots.SortBy(EngineColumn.GpuPercent);
        window.Settle();
    }

    [AvaloniaFact]
    public void Height_OfALowArea_ScrollsThePanelAndKeepsTheList()
    {
        Show(PanelChoice.Network, PanelSidePosition.Left);
        Read(PanelNetworkScreen.Engines(43));
        var scroll = PartAt<PanelNetwork>(PanelSidePosition.Left).FindAncestorOfType<ScrollViewer>()!;
        double HeightOfTheList() => ListAt(PanelSidePosition.Left).GetVisualDescendants().OfType<Border>().Single(border => border.Name == "Bd").Bounds.Height;

        foreach (var height in new[] { 900, 350, 900 })
        {
            window.Height = height;
            window.Settle();
            Assert.Equal(10 * 26 - 2, HeightOfTheList());
            Assert.Equal(height < 900, scroll.Extent.Height > scroll.Viewport.Height);
        }
    }

    // The connection fields are on the Sync page of Preferences.
    [AvaloniaFact]
    public void Show_ThePanel_HasNoConnectionFields()
    {
        Show(PanelChoice.Network, PanelSidePosition.Left);
        var side = TestServiceProviderFactory.PanelSideAt(window, PanelSidePosition.Left);

        Assert.Empty(side.GetVisualDescendants().OfType<SettingsSyncConnection>());
        Assert.DoesNotContain(side.GetVisualDescendants().OfType<TextBox>(), box => box.IsEffectivelyVisible);
    }

    [AvaloniaFact]
    public void Press_OnSyncError_OpensThePreferencesWindowOnTheSyncPage()
    {
        Show(PanelChoice.Network, PanelSidePosition.Left);

        main.NetworkStatus.Peer.ErrorMessage = "The project is broken.";
        Tick();

        window.Click(PartAt<ToolbarNetwork>(PanelSidePosition.Left).FindControl<ItemsControl>("problems")!.GetVisualDescendants().OfType<Button>().Single());

        var preferences = TestWindows.PreferencesOf(window);
        Assert.NotNull(preferences);
        Assert.Same(main.Preferences, preferences.DataContext);
        Assert.Equal(PreferencesPage.Sync, main.Preferences.Page);
        var pages = preferences.GetVisualDescendants().OfType<TabControl>().Single(control => control.Name == "pages");
        Assert.Equal((int)PreferencesPage.Sync, pages.SelectedIndex);
    }
}
