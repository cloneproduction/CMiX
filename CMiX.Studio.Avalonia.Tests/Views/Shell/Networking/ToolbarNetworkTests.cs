// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Logging;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Tests.Support;
using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.Messages;
using CMiX.Foundation.Networking.Status;
using CMiX.Foundation.Networking.Store;
using CMiX.Studio.Avalonia.Language;
using CMiX.Studio.Avalonia.Shell.Networking;
using CMiX.Studio.Avalonia.Shell.Prompts;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Shell.Networking;
using CMiX.UI.Language;
using CMiX.UI.Popups.Frames;
using CMiX.UI.Positioning;
using CMiX.UI.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.PanelNetworkScreen;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Networking;

// The bar is at its place in a real side panel. The peer runs on an in-memory store.
public class ToolbarNetworkTests : IAsyncLifetime
{
    private const double WidePanel = 1000;

    private readonly TestWindows windows = new();
    private readonly InMemorySyncStore memory = new();
    private readonly IServiceProvider provider;
    private readonly SyncPeer peer;

    public ToolbarNetworkTests()
    {
        provider = CreateProvider(services =>
            services.AddSingleton<Func<SyncOptions, ISyncStore>>(_ => _ => new WrappingSyncStore(memory)));
        peer = provider.GetRequiredService<SyncPeer>();
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        UiText.SetTable(Application.Current!, TextTable.English);
        provider.GetRequiredService<NetworkStatus>().Detach();
        windows.Dispose();
        peer.Stop();
        await peer.Stopped;
        TestServiceProviderFactory.RemoveSettingsFolderOf(provider.GetRequiredService<StudioSettingsFile>());
        provider.GetRequiredService<TempFolder>().Dispose();
    }

    private ToolbarNetworkScreen Show(double panelWidth, params PeerInfo[] engines)
    {
        var screen = new ToolbarNetworkScreen(windows, panelWidth, provider);
        if (engines.Length > 0)
            screen.Read(engines);
        return screen;
    }

    // The readings of the peer itself do not come: the test gives the readings.
    private async Task<ToolbarNetworkScreen> ShowInSyncAsync(double panelWidth, params PeerInfo[] engines)
    {
        peer.Timings = SyncTimings.Default with { StoreCheckInterval = TimeSpan.FromMilliseconds(20), RetryDelay = TimeSpan.FromMilliseconds(10) };
        peer.StartAsStudio(provider.GetRequiredService<ControlMessenger>(), action => Dispatcher.UIThread.Post(action),
            SyncOptions.Defaults with { KeyPrefix = "cmix:test-toolbarnetwork", Role = "studio" });
        await UntilAsync(() => peer.Phase == SyncPhase.Connected);
        var screen = Show(panelWidth, engines);
        screen.TickFor(1);
        return screen;
    }

    private async Task<ToolbarNetworkScreen> ShowNotInSyncAsync()
    {
        var screen = await ShowInSyncAsync(WidePanel);
        screen.Status.Attach();
        LeaveSync(screen);
        return screen;
    }

    private void LeaveSync(ToolbarNetworkScreen screen)
    {
        peer.IsJoined = false;
        screen.Window.Settle();
        Assert.True(screen.Status.CanResolveSync);
    }

    private static async Task UntilAsync(Func<bool> condition)
    {
        var watch = Stopwatch.StartNew();
        while (!condition())
        {
            Assert.True(watch.Elapsed < TimeSpan.FromSeconds(20), "The condition did not come.");
            await Task.Delay(5);
        }
    }

    private static PeerInfo Late(PeerInfo engine) => engine with { LastAppliedId = new StreamPosition(1, 0) };

    private static PeerInfo OfOtherVersion(PeerInfo engine) => engine with { Protocol = SyncProtocol.Version + 1 };

    private static PeerInfo[] Without(PeerInfo[] engines, params int[] numbers) =>
        engines.Where((_, index) => !numbers.Contains(index + 1)).ToArray();

    private static PeerInfo[] With(PeerInfo[] engines, int number, Func<PeerInfo, PeerInfo> change) =>
        engines.Select((engine, index) => index + 1 == number ? change(engine) : engine).ToArray();

    // An engine is late after two readings in a row with an age above 4 s.
    private static void ReadLate(PanelNetworkScreen screen, PeerInfo[] engines) => screen.ReadFor(10, engines);

    // Engine 6 is lost, 5 is late, 4 has another version and nobody is primary.
    private void ReadEveryProblemOfTheEngines(PanelNetworkScreen screen)
    {
        var engines = With(With(With(Engines(6), 1, engine => Engine(engine.Name)), 5, Late), 4, OfOtherVersion);
        screen.Read(engines);
        ReadLate(screen, Without(engines, 6));
    }

    private static List<TextBlock> TextsOf(Visual part) =>
        part.GetVisualDescendants().OfType<TextBlock>().Where(text => text.IsEffectivelyVisible && !string.IsNullOrEmpty(text.Text)).ToList();

    private static string TextOf(Visual part) => string.Join(" ", TextsOf(part).Select(text => text.Text));

    private static string[] ProblemTexts(ToolbarNetworkScreen screen) => screen.ProblemButtons.Select(TextOf).ToArray();

    private static Control SyncPartOf(ToolbarNetworkScreen screen) =>
        new Control[] { screen.SyncButton, screen.SyncState }.Single(part => part.IsVisible);

    private static Color ColorOf(IBrush? brush) => Assert.IsAssignableFrom<ISolidColorBrush>(brush).Color;

    private static Color Token(string key) => ColorOf(EngineLinesScreen.Resource<IBrush>(key));

    private static Color DotOf(ToolbarNetworkScreen screen) =>
        ColorOf(SyncPartOf(screen).GetVisualDescendants().OfType<Ellipse>().Single().Fill);

    private static void AssertBar(ToolbarNetworkScreen screen, string sync, string dot, params string[] problems)
    {
        Assert.Equal(sync, TextOf(SyncPartOf(screen)));
        Assert.Equal(Token(dot), DotOf(screen));
        Assert.Equal(problems, ProblemTexts(screen));
        Assert.Equal("Connection...", TextOf(screen.ConnectionButton));
        foreach (var button in screen.ProblemButtons)
        {
            var isDanger = TextOf(button).Contains("lost") || TextOf(button) == "Sync error";
            Assert.Equal(Token(isDanger ? "StatusDangerBrush" : "StatusWarningBrush"), ColorOf(Assert.Single(TextsOf(button)).Foreground));
        }
    }

    // The cases of the plan.

    [AvaloniaFact]
    public async Task Bar_InEachCaseOfTheEngines_ShowsItsProblem()
    {
        var engines = Engines(5);
        var screen = await ShowInSyncAsync(WidePanel, engines);
        for (var round = 0; round < 2; round++)
        {
            AssertBar(screen, "In sync", "StatusSuccessBrush");

            ReadLate(screen, With(engines, 3, Late));
            AssertBar(screen, "In sync", "StatusSuccessBrush", "1 late: DL-WALL-03");
            ReadLate(screen, With(With(engines, 3, Late), 4, Late));
            AssertBar(screen, "In sync", "StatusSuccessBrush", "2 late");
            screen.Read(engines);
            AssertBar(screen, "In sync", "StatusSuccessBrush");

            screen.Read(Without(engines, 2));
            AssertBar(screen, "In sync", "StatusSuccessBrush", "1 lost: DL-WALL-02");
            screen.Read(Without(engines, 1));
            AssertBar(screen, "In sync", "StatusSuccessBrush", "1 lost: DL-WALL-01");
            screen.Status.RemoveLostCommand.Execute(screen.Status.Engines.Primary);
            screen.Window.Settle();
            AssertBar(screen, "In sync", "StatusSuccessBrush", "No primary");

            screen.Read(With(engines, 2, engine => Primary(engine.Name)));
            AssertBar(screen, "In sync", "StatusSuccessBrush", "2 primaries");
            screen.Read(With(engines, 4, OfOtherVersion));
            AssertBar(screen, "In sync", "StatusSuccessBrush", "1 other version: DL-WALL-04");
            screen.Read(engines);
        }
    }

    [AvaloniaFact]
    public async Task Bar_InEachStateOfTheSync_ShowsTheStateAndItsButton()
    {
        var screen = await ShowInSyncAsync(WidePanel);
        screen.Status.Attach();
        for (var round = 0; round < 2; round++)
        {
            Assert.False(screen.SyncButton.IsVisible);
            LeaveSync(screen);
            AssertBar(screen, "Not in sync", "StatusWarningBrush");
            Assert.True(screen.SyncButton.IsVisible);
            Assert.False(screen.SyncState.IsVisible);

            peer.IsJoined = true;
            screen.Window.Settle();
            AssertBar(screen, "In sync", "StatusSuccessBrush");
            Assert.False(screen.SyncButton.IsVisible);

            memory.SimulateDisconnect("It was not possible to connect.");
            await UntilAsync(() => screen.Status.SyncText == "Reconnecting");
            screen.Window.Settle();
            AssertBar(screen, "Reconnecting", "IconMutedBrush");
            Assert.False(screen.SyncButton.IsVisible);

            memory.SimulateReconnect();
            await UntilAsync(() => screen.Status.SyncText == "In sync");
            peer.ErrorMessage = "The project is broken.";
            screen.Window.Settle();
            AssertBar(screen, "In sync", "StatusSuccessBrush", "Sync error");
            peer.ErrorMessage = string.Empty;
            screen.Window.Settle();
            AssertBar(screen, "In sync", "StatusSuccessBrush");
        }
    }

    [AvaloniaTheory]
    [InlineData(-1, "Older data in Redis", true)]
    [InlineData(1, "Update needed", false)]
    public async Task Bar_WithDataOfAnotherBuild_HasTheButtonOnlyForOlderData(int step, string text, bool canResolve)
    {
        await memory.ConnectAsync(CancellationToken.None);
        await memory.WriteSnapshotAsync(new Snapshot([1], new StreamPosition(1, 0), "other", DateTime.UtcNow, SyncProtocol.Version + step));
        peer.StartAsStudio(provider.GetRequiredService<ControlMessenger>(), action => Dispatcher.UIThread.Post(action),
            SyncOptions.Defaults with { KeyPrefix = "cmix:test-toolbarnetwork", Role = "studio" });
        var expected = canResolve ? SyncPhase.OlderStore : SyncPhase.UpdateNeeded;
        await UntilAsync(() => peer.Phase == expected);

        var screen = Show(WidePanel);
        screen.TickFor(1);

        AssertBar(screen, text, "StatusWarningBrush");
        Assert.Equal(canResolve, screen.SyncButton.IsVisible);
        if (canResolve)
        {
            var (send, load) = OpenMenu(screen);
            Assert.True(send.IsEffectivelyEnabled);
            Assert.False(load.IsEffectivelyEnabled);
        }
    }

    [AvaloniaFact]
    public void Problems_OfAllKinds_ComeInTheirOrderAndGetShort()
    {
        var screen = Show(1600);
        peer.ErrorMessage = "The project is broken.";
        ReadEveryProblemOfTheEngines(screen);

        Assert.Equal(["Sync error", "1 lost: DL-WALL-06", "1 late: DL-WALL-05", "1 other version: DL-WALL-04", "No primary"], ProblemTexts(screen));
        screen.SetWidth(701);
        Assert.Equal("1 lost: DL-WALL-06", ProblemTexts(screen)[1]);
        screen.SetWidth(700);
        Assert.Equal(["Sync error", "1 lost", "1 late", "1 other version", "No primary"], ProblemTexts(screen));
    }

    // The menu Resolve Sync.

    private static (MenuItem Send, MenuItem Load) OpenMenu(ToolbarNetworkScreen screen)
    {
        PointerInput.Click(screen.Window, screen.SyncButton, MouseButton.Left);
        screen.Window.Settle();
        Assert.True(screen.SyncButton.Flyout!.IsOpen);
        var entries = MenuOf(screen).GetVisualDescendants().OfType<MenuItem>().ToList();
        Assert.Equal(["Send to engine", "Load from engine"], entries.Select(entry => entry.Header));
        Assert.False(screen.PlaceOf(entries[1]).Contains(PointerInput.CenterOf(screen.Window, screen.SyncButton)), "Load from engine is under the pointer.");
        return (entries[0], entries[1]);
    }

    private static MenuFlyoutPresenter MenuOf(ToolbarNetworkScreen screen) =>
        screen.Window.GetVisualDescendants().OfType<MenuFlyoutPresenter>().Single();

    [AvaloniaFact]
    public async Task Press_OnNotInSync_OpensResolveSyncWithSendUnderThePointer()
    {
        var screen = await ShowNotInSyncAsync();
        var pointer = PointerInput.CenterOf(screen.Window, screen.SyncButton);
        // The room above the button lets the entry come under the pointer.
        screen.Window.Content = new Border { Padding = new Thickness(0, 200, 0, 0), Child = Detached(screen) };
        screen.Window.Settle();
        pointer += new Point(0, 200);

        for (var round = 0; round < 2; round++)
        {
            var (send, load) = OpenMenu(screen);

            Assert.Equal("Resolve Sync", PopupTitle.GetText(MenuOf(screen)));
            Assert.Equal([peer.PushCommand, provider.GetRequiredService<SyncSetup>().PullCommand], new[] { send.Command, load.Command });
            Assert.True(screen.PlaceOf(send).Contains(pointer), $"{pointer} is not on Send to engine: {screen.PlaceOf(send)}.");
            Assert.False(screen.PlaceOf(load).Contains(pointer));

            screen.Window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
            screen.Window.KeyRelease(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
            screen.Window.Settle();
            Assert.False(screen.SyncButton.Flyout!.IsOpen);
        }
    }

    private static Control Detached(ToolbarNetworkScreen screen)
    {
        var content = (Control)screen.Window.Content!;
        screen.Window.Content = null;
        return content;
    }

    [AvaloniaFact]
    public async Task ResolveSync_WhenTheConnectionEnds_Closes()
    {
        var screen = await ShowNotInSyncAsync();
        for (var round = 0; round < 2; round++)
        {
            OpenMenu(screen);

            memory.SimulateDisconnect("It was not possible to connect.");
            await UntilAsync(() => !peer.IsConnected);
            screen.Window.Settle();

            Assert.False(screen.SyncButton.Flyout!.IsOpen);
            Assert.Empty(screen.Window.GetVisualDescendants().OfType<MenuFlyoutPresenter>());
            memory.SimulateReconnect();
            await UntilAsync(() => peer.Phase == SyncPhase.Connected);
            LeaveSync(screen);
        }
    }

    [AvaloniaFact]
    public async Task ResolveSync_WhenTheProjectsAgreeAgain_Closes()
    {
        var screen = await ShowNotInSyncAsync();
        for (var round = 0; round < 2; round++)
        {
            OpenMenu(screen);

            peer.IsJoined = true;
            screen.Window.Settle();

            Assert.False(screen.SyncButton.Flyout!.IsOpen);
            LeaveSync(screen);
            Assert.False(screen.SyncButton.Flyout!.IsOpen);
        }
    }

    [AvaloniaFact]
    public async Task MouseMove_FarFromResolveSync_ClosesTheMenu()
    {
        var screen = await ShowNotInSyncAsync();
        OpenMenu(screen);

        screen.Window.MouseMove(new Point(screen.Window.Width - 10, screen.Window.Height - 10));
        screen.Window.Settle();

        Assert.False(screen.SyncButton.Flyout!.IsOpen);
    }

    [AvaloniaFact]
    public async Task Send_OfResolveSync_BringsTheProjectsTogether()
    {
        var screen = await ShowNotInSyncAsync();
        for (var round = 0; round < 2; round++)
        {
            var (send, _) = OpenMenu(screen);

            PointerInput.Click(screen.Window, send, MouseButton.Left);
            await UntilAsync(() => screen.Status.SyncText == "In sync");
            screen.Window.Settle();

            Assert.False(screen.SyncButton.Flyout!.IsOpen);
            LeaveSync(screen);
        }
    }

    [AvaloniaFact]
    public async Task Load_OfResolveSync_AsksAboutTheUnsavedChangesFirst()
    {
        var prompt = provider.GetRequiredService<FakeUnsavedChangesPrompt>();
        prompt.Answer = UnsavedChangesChoice.Cancel;
        var screen = await ShowNotInSyncAsync();
        for (var round = 1; round <= 2; round++)
        {
            var (_, load) = OpenMenu(screen);

            PointerInput.Click(screen.Window, load, MouseButton.Left);
            screen.Window.Settle();

            Assert.Equal(round, prompt.TimesAsked);
            Assert.False(peer.IsJoined);
        }

        prompt.Answer = UnsavedChangesChoice.DontSave;
        PointerInput.Click(screen.Window, OpenMenu(screen).Load, MouseButton.Left);
        await UntilAsync(() => screen.Status.SyncText == "In sync");
        Assert.Equal(3, prompt.TimesAsked);
    }

    // A press on a problem.

    private static ListBoxItem LineOf(ToolbarNetworkScreen screen, string name) =>
        screen.Panel.GetVisualDescendants().OfType<ListBoxItem>()
            .Single(line => line.GetVisualDescendants().OfType<EntryEngine>().Any(entry => entry.DataContext is EngineRow row && row.Name == name));

    // Inside the scroll viewer of the list, or of the panel for the primary.
    private static bool IsInView(ToolbarNetworkScreen screen, ListBoxItem line)
    {
        var place = screen.PlaceOf(line);
        return line.GetVisualAncestors().OfType<ScrollViewer>().All(scroll =>
        {
            var view = screen.PlaceOf(scroll);
            return place.Top >= view.Top - 0.01 && place.Bottom <= view.Bottom + 0.01;
        });
    }

    private static Color FillOf(ListBoxItem line) =>
        ColorOf(line.GetVisualDescendants().OfType<Border>().Single(border => border.Name == "root").Background);

    [AvaloniaTheory]
    [InlineData(900)]
    [InlineData(260)]
    public void Press_OnAProblem_SelectsItsEngineAndShowsItsLine(double panelHeight)
    {
        var engines = Engines(43);
        var screen = Show(WidePanel, engines);
        screen.Window.Height = panelHeight;
        screen.Read(engines);
        engines = With(With(engines, 28, Late), 34, OfOtherVersion);
        ReadLate(screen, Without(engines, 40));

        foreach (var (kind, name) in new[] { (NetworkProblemKind.Lost, "DL-WALL-40"), (NetworkProblemKind.Late, "DL-WALL-28"), (NetworkProblemKind.OtherVersion, "DL-WALL-34") })
        {
            for (var press = 0; press < 2; press++)
            {
                screen.List.Scroll!.Offset = default;
                screen.Scroll.Offset = default;
                screen.Window.Settle();
                Assert.False(IsInView(screen, LineOf(screen, name)));

                screen.Window.Click(screen.ProblemButton(kind));

                Assert.Equal(name, screen.Status.Engines.Selected?.Name);
                Assert.Equal([name], screen.Panel.GetVisualDescendants().OfType<ListBoxItem>()
                    .Where(line => line.IsSelected).Select(line => line.GetVisualDescendants().OfType<EntryEngine>().Single().DataContext).Cast<EngineRow>().Select(row => row.Name));
                Assert.True(IsInView(screen, LineOf(screen, name)), $"{kind}, press {press + 1}");
            }
        }
    }

    [AvaloniaFact]
    public void Press_OnTheLostPrimary_MarksItsLineAsASelectedOne()
    {
        var engines = Engines(20);
        var screen = Show(WidePanel, engines);
        screen.Window.Height = 260;
        screen.Read(Without(engines, 1));
        var rest = FillOf(screen.PrimaryEntry);

        for (var press = 0; press < 2; press++)
        {
            screen.Status.Engines.SelectedSlot = screen.Status.Engines.Slots[0];
            screen.Window.Settle();
            var selected = FillOf(LineOf(screen, "DL-WALL-02"));
            Assert.NotEqual(rest, selected);
            Assert.Equal(rest, FillOf(screen.PrimaryEntry));
            screen.Scroll.Offset = new Vector(0, screen.Scroll.ScrollBarMaximum.Y);
            screen.Window.Settle();
            Assert.False(IsInView(screen, screen.PrimaryEntry));

            for (var again = 0; again < 2; again++)
            {
                screen.Window.Click(screen.ProblemButton(NetworkProblemKind.Lost));
                Assert.True(screen.PrimaryEntry.IsSelected);
                Assert.Null(screen.List.SelectedItem);
                Assert.True(IsInView(screen, screen.PrimaryEntry));
                Assert.Equal(selected, FillOf(screen.PrimaryEntry));
            }

            screen.ReadFor(12, Without(engines, 1));
            Assert.True(screen.PrimaryEntry.IsSelected);
        }
    }

    [AvaloniaFact]
    public void Press_OnTwoPrimaries_SelectsTheOneInTheBlock()
    {
        var engines = With(Engines(5), 3, engine => Primary(engine.Name));
        var screen = Show(WidePanel, engines);

        for (var press = 0; press < 2; press++)
        {
            screen.Window.Click(screen.ProblemButton(NetworkProblemKind.Primary));
            Assert.Same(screen.Status.Engines.Primary, screen.Status.Engines.Selected);
            Assert.True(screen.PrimaryEntry.IsSelected);
        }
    }

    [AvaloniaFact]
    public void Press_OnNoPrimary_DoesNothingAndShowsNoButton()
    {
        var screen = Show(WidePanel, Engines(5)[1..]);
        var button = screen.ProblemButton(NetworkProblemKind.Primary);
        screen.Status.Engines.SelectedSlot = screen.Status.Engines.Slots[1];

        for (var press = 0; press < 2; press++)
        {
            screen.Window.Click(button);
            Assert.False(button.IsPointerOver);
            Assert.Same(screen.Status.Engines.Others[1], screen.Status.Engines.Selected);
            Assert.Equal(global::Avalonia.Media.Colors.Transparent, ColorOf(button.GetVisualDescendants().OfType<BorderPositioned>().First().Background));
        }

        screen.Read(With(Engines(5), 2, engine => Primary(engine.Name)));
        Assert.True(screen.ProblemButton(NetworkProblemKind.Primary).IsEffectivelyEnabled);
        screen.Read(Engines(5)[1..]);
        screen.Status.RemoveLostCommand.Execute(screen.Status.Engines.Primary);
        screen.Window.Settle();
        Assert.False(screen.ProblemButton(NetworkProblemKind.Primary).IsEffectivelyEnabled);
    }

    [AvaloniaFact]
    public void Press_OnSyncErrorAndOnConnection_OpensThePageSync()
    {
        var screen = Show(WidePanel);
        var preferences = provider.GetRequiredService<Preferences>();
        var opened = 0;
        preferences.OpenRequested += (_, _) => opened++;
        peer.ErrorMessage = "The project is broken.";
        screen.TickFor(1);

        foreach (var button in new[] { screen.ProblemButton(NetworkProblemKind.SyncError), screen.ConnectionButton })
        {
            for (var press = 0; press < 2; press++)
            {
                preferences.Page = PreferencesPage.Interface;
                opened = 0;
                screen.Window.Click(button);
                Assert.Equal(PreferencesPage.Sync, preferences.Page);
                Assert.Equal(1, opened);
            }
        }
    }

    // The places.

    [AvaloniaTheory]
    [InlineData(340)]
    [InlineData(430)]
    [InlineData(530)]
    [InlineData(710)]
    [InlineData(1000)]
    public void Problems_WhenTheStateChanges_StayInTheMiddle(double panelWidth)
    {
        var engines = Engines(4);
        var screen = Show(panelWidth, engines);
        screen.Read(Without(engines, 3));

        for (var round = 0; round < 2; round++)
        {
            foreach (var phase in Enum.GetValues<SyncPhase>())
            {
                screen.Status.SyncText = SyncPhaseText.Of(phase);
                screen.Status.CanResolveSync = phase is SyncPhase.NotInSync or SyncPhase.OlderStore;
                screen.Window.Settle();

                var bar = screen.PlaceOf(screen.Bar);
                var middle = screen.PlaceOf(screen.Problems);
                Assert.InRange(middle.Center.X - bar.Center.X, -1, 1);
                Assert.Equal(bar.Left, screen.PlaceOf(SyncPartOf(screen)).Left);
                Assert.Equal(bar.Right, screen.PlaceOf(screen.ConnectionButton).Right);
                AssertNotCut(screen.SyncButton.IsVisible ? screen.SyncButton : screen.SyncState);
                AssertNotCut(screen.ConnectionButton);
                AssertApart(screen);
            }
        }
    }

    private static void AssertApart(ToolbarNetworkScreen screen)
    {
        var parts = new[] { SyncPartOf(screen), screen.Problems, screen.ConnectionButton }.Select(screen.PlaceOf).ToList();
        Assert.True(parts[1].Left >= parts[0].Right + 4, $"The problems {parts[1]} touch the state {parts[0]}.");
        Assert.True(parts[1].Right <= parts[2].Left - 4, $"The problems {parts[1]} touch the button {parts[2]}.");
    }

    private static bool IsCut(TextBlock text) =>
        text.TextLayout.TextLines.Any(line => line.HasCollapsed)
        || text.TextLayout.WidthIncludingTrailingWhitespace + text.Padding.Left + text.Padding.Right > text.Bounds.Width + 0.01;

    private static void AssertNotCut(Visual part) => Assert.All(TextsOf(part), text => Assert.False(IsCut(text), $"{text.Text} is cut."));

    [AvaloniaFact]
    public void Problems_WithTooLittleRoom_CutTheLastOnes()
    {
        var screen = Show(340);
        peer.ErrorMessage = "The project is broken.";
        ReadEveryProblemOfTheEngines(screen);

        Assert.Equal(5, screen.ProblemButtons.Count);
        AssertNotCut(SyncPartOf(screen));
        AssertNotCut(screen.ConnectionButton);
        AssertNotCut(screen.ProblemButtons[0]);
        Assert.True(IsCut(TextsOf(screen.ProblemButtons[1])[0]) || TextOf(screen.ProblemButtons[1]) == "1 lost");
        AssertApart(screen);
        Assert.Equal(24, screen.Bar.Bounds.Height);
    }

    [AvaloniaFact]
    public async Task SyncState_AsTextAndAsButton_IsAtOnePlace()
    {
        var screen = await ShowInSyncAsync(WidePanel, Engines(3));
        screen.Read(Without(Engines(3), 2));
        Rect[] Places() => SyncPartOf(screen).GetVisualDescendants().OfType<Control>().Where(part => part is Ellipse or TextBlock)
            .Concat([SyncPartOf(screen), screen.Problems, screen.ConnectionButton, screen.Bar]).Select(screen.PlaceOf).ToArray();
        var isButton = screen.SyncButton.IsVisible;
        var before = Places();

        for (var round = 0; round < 4; round++)
        {
            isButton = !isButton;
            screen.Status.CanResolveSync = isButton;
            screen.Window.Settle();
            Assert.Equal(isButton, screen.SyncButton.IsVisible);
            Assert.Equal(before, Places());
        }
    }

    [AvaloniaTheory]
    [InlineData(340)]
    [InlineData(1000)]
    public void Bar_WhenProblemsComeAndGo_DoesNotMove(double panelWidth)
    {
        var engines = Engines(8);
        var screen = Show(panelWidth, engines);
        List<Rect> Places() => new Control[] { screen.Bar, screen.SyncState, screen.ConnectionButton, screen.Panel }.Concat(screen.Entries).Select(screen.PlaceOf).ToList();
        var before = Places();
        Assert.Equal(24, before[0].Height);

        for (var round = 0; round < 2; round++)
        {
            peer.ErrorMessage = "The project is broken.";
            ReadLate(screen, With(With(Without(engines, 8), 4, Late), 5, OfOtherVersion));
            Assert.Equal(4, screen.ProblemButtons.Count);
            Assert.Equal(before, Places());

            peer.ErrorMessage = string.Empty;
            screen.Read(engines);
            Assert.Empty(screen.ProblemButtons);
            Assert.Equal(before, Places());
        }
    }

    [AvaloniaFact]
    public void Bindings_InEachCase_LogNoError()
    {
        var inner = Logger.Sink;
        var sink = new RecordingLogSink(inner);
        Logger.Sink = sink;
        try
        {
            var engines = Engines(4);
            var screen = Show(WidePanel, engines);
            screen.Read(Without(engines, 1, 3));
            screen.Window.Click(screen.ProblemButton(NetworkProblemKind.Lost));
            screen.Status.CanResolveSync = true;
            screen.Window.Settle();
            OpenMenu(screen);
            screen.Status.CanResolveSync = false;
            screen.Read(engines);
            screen.SetWidth(400);
            screen.Window.Content = null;
            screen.Window.Settle();
        }
        finally
        {
            Logger.Sink = inner;
        }

        Assert.DoesNotContain(sink.Entries.Select(entry => $"{entry.Area}: {entry.FlattenedText}"), text => text.StartsWith(LogArea.Binding));
    }

    // The languages.

    public static TheoryData<double, string> WidthsAndLanguages()
    {
        var data = new TheoryData<double, string>();
        foreach (var width in new[] { 530.0, 700, 710, 1000 })
        {
            foreach (var language in LanguageChoice.All)
                data.Add(width, language.Code);
        }

        return data;
    }

    // Each problem alone, with each state of the sync.
    [AvaloniaTheory]
    [MemberData(nameof(WidthsAndLanguages))]
    public void Texts_InEachLanguage_AreNotCut(double panelWidth, string language)
    {
        UiText.SetTable(Application.Current!, LanguageChoice.All.Single(choice => choice.Code == language).Table());
        var screen = Show(panelWidth, Engines(6));
        peer.ErrorMessage = "The project is broken.";
        ReadEveryProblemOfTheEngines(screen);
        var problems = screen.Status.Problems.ToList();
        Assert.Equal(5, problems.Count);

        var cut = new List<string>();
        foreach (var phase in Enum.GetValues<SyncPhase>())
        {
            screen.Status.SyncText = UiText.Of(phase == SyncPhase.Connected ? "In sync" : SyncPhaseText.Of(phase));
            foreach (var problem in problems)
            {
                screen.Status.Problems.Clear();
                screen.Status.Problems.Add(problem);
                screen.Window.Settle();
                cut.AddRange(TextsOf(screen.Bar).Where(IsCut).Select(text => $"{phase}: {text.Text}"));
                AssertApart(screen);
            }
        }

        Assert.Empty(cut.Distinct());
    }

    [AvaloniaFact]
    public void Language_ChangedTwoTimes_ChangesTheTextsOfTheBar()
    {
        var screen = Show(WidePanel, Engines(3));
        screen.Read(Without(Engines(3), 2));
        for (var round = 0; round < 2; round++)
        {
            UiText.SetTable(Application.Current!, LanguageChoice.Turkish.Table());
            screen.TickFor(1);
            Assert.Equal(["1 kayıp: DL-WALL-02"], ProblemTexts(screen));
            Assert.NotEqual("Connection...", TextOf(screen.ConnectionButton));

            UiText.SetTable(Application.Current!, TextTable.English);
            screen.TickFor(1);
            Assert.Equal(["1 lost: DL-WALL-02"], ProblemTexts(screen));
            Assert.Equal("Connection...", TextOf(screen.ConnectionButton));
        }
    }
}
