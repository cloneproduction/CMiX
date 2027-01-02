// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Threading;
using Avalonia.Threading;
using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.LiveValues;
using CMiX.Foundation.Networking.Sync.Peers;
using CMiX.Foundation.Networking.Sync.Status;
using CMiX.Studio.Avalonia.Language;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.UI.Language;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Studio.Avalonia.Shell.Networking;

// The facts and the problems of the network, for the Network panel and its bar. All its work is on the UI thread.
public sealed partial class NetworkStatus : ObservableObject
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(1);

    private readonly TimeProvider time;
    private readonly LanguageWatcher languageWatcher;
    private readonly Preferences preferences;
    private readonly NetworkProblems problems;
    private readonly EngineLog engineLog;

    private ITimer? timer;

    // The Redis of the engines in the list.
    private SyncOptions? options;

    [ObservableProperty]
    private string syncText = string.Empty;

    // True when the user can send the project to the engines or load it from them.
    [ObservableProperty]
    private bool canResolveSync;

    [ObservableProperty]
    private string enginesText = string.Empty;

    [ObservableProperty]
    private string redisText = string.Empty;

    [ObservableProperty]
    private string databaseText = string.Empty;

    [ObservableProperty]
    private string userText = string.Empty;

    [ObservableProperty]
    private string responseText = string.Empty;

    // True when Redis does not answer.
    [ObservableProperty]
    private bool isResponseMissing;

    // The text in the place of a primary that is not there.
    [ObservableProperty]
    private string noPrimaryText = string.Empty;

    // True when engines run and none is primary.
    [ObservableProperty]
    private bool isPrimaryMissing;

    public NetworkStatus(SyncPeer peer, EngineMessages engineMessages, TimeProvider time, LanguageWatcher languageWatcher, Preferences preferences, Log log)
    {
        Peer = peer;
        this.time = time;
        this.languageWatcher = languageWatcher;
        this.preferences = preferences;
        Engines = new EngineList(peer.Timings, time);
        Traffic = new NetworkTraffic(peer, engineMessages, time);
        problems = new NetworkProblems(peer, Engines);
        engineLog = new EngineLog(log);
        options = peer.Options;
        Show();
    }

    public SyncPeer Peer { get; }

    // Its pull asks about unsaved changes first.
    public SyncSetup Setup => preferences.Sync;

    public EngineList Engines { get; }

    // The height of the list of the engines.
    public InterfaceState Interface => preferences.Interface;

    public NetworkTraffic Traffic { get; }

    // The problems of now, in the order of their kinds.
    public ObservableCollection<NetworkProblem> Problems => problems.Items;

    public void Attach()
    {
        if (timer is not null)
            return;

        Restart();
        Peer.PropertyChanged += OnPeerChanged;
        Peer.PeersListed += OnPeersListed;
        languageWatcher.Changed += OnLanguageChanged;
        timer = time.CreateTimer(_ => Dispatcher.UIThread.Post(OnTimer), null, Interval, Interval);
    }

    public void Detach()
    {
        Peer.PropertyChanged -= OnPeerChanged;
        Peer.PeersListed -= OnPeersListed;
        languageWatcher.Changed -= OnLanguageChanged;
        timer?.Dispose();
        timer = null;
    }

    // Runs at each second.
    public void Tick()
    {
        Engines.Tick();
        Traffic.AddSecond();
        Show();
    }

    [RelayCommand]
    private void OpenProblem(NetworkProblem problem)
    {
        // The full text of the sync error is on the page Sync.
        if (problem.Kind == NetworkProblemKind.SyncError)
            preferences.OpenPageCommand.Execute(PreferencesPage.Sync);
        else if (problem.Target is { } engine)
            Engines.Slots.Seek(engine);
    }

    [RelayCommand]
    private void RemoveLost(EngineRow row)
    {
        Engines.RemoveLost(row);
        Show();
    }

    // Another Redis has other engines, and nothing is known of the time with no subscription.
    private void Restart()
    {
        options = Peer.Options;
        Engines.Clear();
        Traffic.Restart();
        Show();
    }

    // A post that arrives after Detach does nothing.
    private void OnTimer()
    {
        if (timer is not null)
            Tick();
    }

    private void OnPeersListed(object? sender, PeersListedEventArgs e) => AddReading(e);

    internal void AddReading(PeersListedEventArgs reading)
    {
        Engines.AddReading(reading);
        foreach (var row in Engines.Rows)
            engineLog.WriteChange(row);

        Show();
    }

    private void OnLanguageChanged(object? sender, EventArgs e) => Show();

    private void OnPeerChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            // It changes at each edit, so only the tick shows it.
            case nameof(SyncPeer.PendingMessages):
                Traffic.ReadWait();
                break;
            case nameof(SyncPeer.Options):
                RestartOnOtherOptions();
                break;
            case nameof(SyncPeer.IsConnected):
                if (!Peer.IsConnected)
                    Engines.MarkConnectionLost();
                Show();
                break;
            case nameof(SyncPeer.Phase):
            case nameof(SyncPeer.ErrorMessage):
            case nameof(SyncPeer.ResponseTime):
                Show();
                break;
        }
    }

    // A new connection to the same Redis is an outage of it, also with another name or user.
    private void RestartOnOtherOptions()
    {
        if (IsSameRedis(Peer.Options, options))
            options = Peer.Options;
        else
            Restart();
    }

    private static bool IsSameRedis(SyncOptions next, SyncOptions? last) =>
        last is not null && next.Ip == last.Ip && next.Port == last.Port && next.Database == last.Database && next.KeyPrefix == last.KeyPrefix;

    private void Show()
    {
        ShowSync();
        ShowFacts();
        ShowNoPrimary();
        Traffic.Show();
        problems.Show();
    }

    private void ShowSync()
    {
        var phase = Peer.Phase;
        // The peer has these phases only with a connection.
        CanResolveSync = phase is SyncPhase.NotInSync or SyncPhase.OlderStore;
        if (phase == SyncPhase.Connected)
            SyncText = UiText.Of("In sync");
        else
            SyncText = UiText.Of(SyncPhaseText.Of(phase));
    }

    private void ShowFacts()
    {
        if (Engines.RunningCount is { } running)
            EnginesText = UiText.Format("{0} running", running);
        else
            EnginesText = UiText.Of("Unknown");

        if (options is not null)
        {
            RedisText = $"{options.Ip}:{options.Port}";
            DatabaseText = options.Database.ToString(CultureInfo.InvariantCulture);
            UserText = options.User;
        }

        ShowResponse();
    }

    private void ShowResponse()
    {
        var response = Peer.ResponseTime;
        IsResponseMissing = response is null && Peer.Phase != SyncPhase.NotStarted;
        if (response is { } answer)
            ResponseText = $"{MillisecondsOf(answer)} ms";
        else if (IsResponseMissing)
            ResponseText = UiText.Of("No answer");
        else
            ResponseText = string.Empty;
    }

    // An answer in less than one millisecond shows 1.
    private static double MillisecondsOf(TimeSpan answer) => Math.Max(1, Math.Round(answer.TotalMilliseconds));

    private void ShowNoPrimary()
    {
        IsPrimaryMissing = Engines.IsPrimaryMissing;
        if (Engines.RunningCount is null)
            NoPrimaryText = UiText.Of("Unknown");
        else
            NoPrimaryText = UiText.Of("No primary");
    }
}
