// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using CMiX.Core.Tests.Support;
using CMiX.Foundation.Networking.Sync.Peers;
using CMiX.Foundation.Networking.Sync.Store;
using CMiX.Studio.Avalonia.Shell.Areas;
using CMiX.Studio.Avalonia.Shell.Networking;
using CMiX.Studio.Avalonia.Shell.Windows;
using CMiX.Studio.Avalonia.Views.Shell.Areas;
using CMiX.Studio.Avalonia.Views.Shell.Networking;
using CMiX.UI.Controls.Buttons;
using CMiX.UI.Controls.Collection;
using Microsoft.Extensions.DependencyInjection;

namespace CMiX.Studio.Avalonia.Tests.Support;

// The Network panel in a real side panel, with the real NetworkStatus. The clock moves only when a test moves it.
internal class PanelNetworkScreen
{
    private static readonly StreamPosition Tail = new(1000, 0);

    private readonly FakeTimeProvider time;

    public PanelNetworkScreen(TestWindows windows, double panelWidth, IServiceProvider provider)
    {
        time = (FakeTimeProvider)provider.GetRequiredService<TimeProvider>();
        Status = provider.GetRequiredService<NetworkStatus>();
        var side = new PanelSide { Context = provider.GetRequiredService<Main>(), Choice = PanelChoice.Network };
        Window = windows.Add(new Window { Width = panelWidth, Height = 900, Content = side });
        Window.Show();
        Window.Settle();
        Panel = side.GetVisualDescendants().OfType<PanelNetwork>().Single();
        Scroll = Panel.FindAncestorOfType<ScrollViewer>()!;
    }

    public static IServiceProvider CreateProvider() => CreateProvider(_ => { });

    public static IServiceProvider CreateProvider(Action<IServiceCollection> replace) => TestServiceProviderFactory.Create(services =>
    {
        services.AddSingleton<TimeProvider>(new FakeTimeProvider());
        replace(services);
    });

    public NetworkStatus Status { get; }

    public PanelNetwork Panel { get; }

    public ScrollViewer Scroll { get; }

    public Window Window { get; }

    public ListBoxCMiX List => Part<ListBoxCMiX>("engineList");

    public ListBoxItem PrimaryEntry => Part<ListBoxItem>("primaryEntry");

    public List<ButtonSort> SortButtons => Part<GridEngine>("othersNames").Children.Cast<ButtonSort>().ToList();

    public string[] Names => Status.Engines.Slots.Others.Select(row => row.Name).ToArray();

    // The primary, then the engines of the list from top to bottom.
    public List<EntryEngine> Entries =>
        Panel.GetVisualDescendants().OfType<EntryEngine>().OrderBy(entry => PlaceOf(entry).Y).ToList();

    public T Part<T>(string name) where T : Control => Panel.GetVisualDescendants().OfType<T>().Single(part => part.Name == name);

    public Rect PlaceOf(Control part) => new Rect(part.Bounds.Size).TransformToAABB(part.TransformToVisual(Window)!.Value);

    public static PeerInfo Engine(string name) => Engine(name, EngineRows.Report);

    public static PeerInfo Engine(string name, EngineReport report) =>
        new(name, name, "engine", "PC-" + name, Tail, SyncProtocol.Version) { Report = report };

    public static PeerInfo Primary(string name) => Engine(name, EngineRows.Report with { IsPrimary = true });

    // The primary and the engines behind it, each with its own load.
    public static PeerInfo[] Engines(int count) =>
        Enumerable.Range(1, count).Select(number => EngineWithLoad(number, number)).ToArray();

    // The same engines with the loads in the reverse order.
    public static PeerInfo[] EnginesTurned(int count) =>
        Enumerable.Range(1, count).Select(number => EngineWithLoad(number, count + 1 - number)).ToArray();

    private static PeerInfo EngineWithLoad(int number, int load) =>
        Engine($"DL-WALL-{number:00}", EngineRows.Report with { IsPrimary = number == 1, GpuPercent = load, CpuPercent = load });

    public void Read(params PeerInfo[] engines)
    {
        TickFor(2);
        Status.AddReading(new PeersListedEventArgs(engines, Tail));
        Status.Tick();
        Window.Settle();
    }

    // A reading every 2 s, so no engine becomes unknown.
    public void ReadFor(int seconds, params PeerInfo[] engines)
    {
        for (var second = 0; second < seconds; second += 2)
            Read(engines);
    }

    public void TickFor(int seconds)
    {
        for (var second = 0; second < seconds; second++)
        {
            time.Now += time.TimestampFrequency;
            Status.Tick();
        }

        Window.Settle();
    }

    public void SetWidth(double panelWidth)
    {
        Window.Width = panelWidth;
        Window.Settle();
    }
}
