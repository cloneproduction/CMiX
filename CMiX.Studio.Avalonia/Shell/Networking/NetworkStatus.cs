// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Threading;
using Avalonia.Threading;
using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.Status;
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

    // Edits that wait for less time are on their way.
    private static readonly TimeSpan LongestWait = TimeSpan.FromSeconds(2);

    private readonly EngineMessages engineMessages;
    private readonly TimeProvider time;
    private readonly LanguageWatcher languageWatcher;
    private readonly Preferences preferences;
    private readonly Log log;
    private readonly TrafficHistory sent = new();
    private readonly TrafficHistory received = new();
    private readonly NetworkProblem syncError = new(NetworkProblemKind.SyncError);
    private readonly NetworkProblem lost = new(NetworkProblemKind.Lost);
    private readonly NetworkProblem frozen = new(NetworkProblemKind.Frozen);
    private readonly NetworkProblem late = new(NetworkProblemKind.Late);
    private readonly NetworkProblem otherVersion = new(NetworkProblemKind.OtherVersion);
    private readonly NetworkProblem primary = new(NetworkProblemKind.Primary);

    private ITimer? timer;

    // The Redis of the engines in the list.
    private SyncOptions? options;

    // The time stamp since which edits wait. Null when none waits.
    private long? waitStart;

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

    [ObservableProperty]
    private string sentText = string.Empty;

    // True when edits wait for Redis.
    [ObservableProperty]
    private bool isSentWaiting;

    // The edits of each of the last 60 seconds.
    [ObservableProperty]
    private IReadOnlyList<double> sentValues = [];

    // The beat, the outputs and the playheads that the primary engine sends.
    [ObservableProperty]
    private string receivedText = string.Empty;

    // The messages of each of the last 60 seconds.
    [ObservableProperty]
    private IReadOnlyList<double> receivedValues = [];

    // The text in the place of a primary that is not there.
    [ObservableProperty]
    private string noPrimaryText = string.Empty;

    // True when engines run and none is primary.
    [ObservableProperty]
    private bool isPrimaryMissing;

    public NetworkStatus(SyncPeer peer, EngineMessages engineMessages, TimeProvider time, LanguageWatcher languageWatcher, Preferences preferences, Log log)
    {
        Peer = peer;
        this.engineMessages = engineMessages;
        this.time = time;
        this.languageWatcher = languageWatcher;
        this.preferences = preferences;
        this.log = log;
        Engines = new EngineList(peer.Timings, time);
        options = peer.Options;
        Show();
    }

    public SyncPeer Peer { get; }

    // Its pull asks about unsaved changes first.
    public SyncSetup Setup => preferences.Sync;

    public EngineList Engines { get; }

    // The height of the list of the engines.
    public InterfaceState Interface => preferences.Interface;

    // The problems of now, in the order of their kinds. A problem that stays is the same object.
    public ObservableCollection<NetworkProblem> Problems { get; } = [];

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
        sent.AddSecond(Peer.SentMessages);
        received.AddSecond(engineMessages.ReceivedMessages);
        ReadWait();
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
        sent.Restart(Peer.SentMessages);
        received.Restart(engineMessages.ReceivedMessages);
        waitStart = null;
        ReadWait();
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
            LogChange(row);

        Show();
    }

    // Unknown says nothing: an engine that is lost before and after it is one loss.
    private void LogChange(EngineRow row)
    {
        var state = row.State switch
        {
            EngineState.Unknown => row.LoggedState,
            EngineState.Frozen or EngineState.Lost => row.State,
            _ => EngineState.Running
        };
        if (state == row.LoggedState)
            return;

        row.LoggedState = state;
        switch (state)
        {
            case EngineState.Frozen:
                log.Warning(UiText.Format("{0} is frozen.", row.ShownName));
                break;
            case EngineState.Lost:
                log.Warning(UiText.Format("{0} is lost.", row.ShownName));
                break;
            default:
                log.Info(UiText.Format("{0} is back.", row.ShownName));
                break;
        }
    }

    private void OnLanguageChanged(object? sender, EventArgs e) => Show();

    private void OnPeerChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            // It changes at each edit, so only the tick shows it.
            case nameof(SyncPeer.PendingMessages):
                ReadWait();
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

    private void ReadWait()
    {
        if (Peer.PendingMessages == 0)
            waitStart = null;
        else
            waitStart ??= time.GetTimestamp();
    }

    private void Show()
    {
        ShowSync();
        ShowFacts();
        ShowTraffic();
        ShowProblems();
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

    private void ShowTraffic()
    {
        var waiting = Peer.PendingMessages;
        IsSentWaiting = waiting > 0 && (!Peer.IsConnected || IsWaitLong());
        if (IsSentWaiting)
            SentText = waiting.ToString(CultureInfo.InvariantCulture);
        else
            SentText = UiText.Format("{0} / s", sent.PerSecond);

        SentValues = sent.Values;
        ReceivedText = UiText.Format("{0} / s", received.PerSecond);
        ReceivedValues = received.Values;
    }

    private bool IsWaitLong() => waitStart is { } start && time.GetElapsedTime(start) >= LongestWait;

    private void ShowProblems()
    {
        if (HasSyncError())
            Show(syncError, UiText.Of("Sync error"));
        else
            Problems.Remove(syncError);

        ShowEngines(lost, EngineState.Lost);
        ShowEngines(frozen, EngineState.Frozen);
        ShowEngines(late, EngineState.Late);
        ShowEngines(otherVersion, EngineState.OtherVersion);
        ShowPrimary();
    }

    // The sync state says these two already: the lost connection and the older data.
    private bool HasSyncError()
    {
        if (string.IsNullOrEmpty(Peer.ErrorMessage) || Peer.Phase == SyncPhase.Reconnecting)
            return false;

        return Peer.ErrorMessage != SyncPhaseText.OlderStoreOfWriter;
    }

    private void ShowEngines(NetworkProblem problem, EngineState state)
    {
        var rows = RowsOf(state);
        if (rows.Count == 0)
        {
            Problems.Remove(problem);
            return;
        }

        var count = CountTextOf(state, rows.Count);
        var text = count;
        if (rows.Count == 1)
            text = $"{count}: {rows[0].ShownName}";

        Show(problem, text, count, rows[0]);
    }

    // In the order of the panel: the primary, then the others.
    private List<EngineRow> RowsOf(EngineState state)
    {
        var rows = Engines.Slots.Others.Where(row => row.State == state).ToList();
        if (Engines.Primary is { } first && first.State == state)
            rows.Insert(0, first);

        return rows;
    }

    private static string CountTextOf(EngineState state, int count) => state switch
    {
        EngineState.Lost => UiText.Format("{0} lost", count),
        EngineState.Frozen => UiText.Format("{0} frozen", count),
        EngineState.Late => UiText.Format("{0} late", count),
        EngineState.OtherVersion => UiText.Format("{0} other version", count),
        _ => throw new ArgumentOutOfRangeException(nameof(state))
    };

    // With no engine that runs, nothing says who should be primary.
    private void ShowPrimary()
    {
        IsPrimaryMissing = Engines.RunningCount > 0 && Engines.PrimaryCount == 0;
        if (Engines.RunningCount is null)
            NoPrimaryText = UiText.Of("Unknown");
        else
            NoPrimaryText = UiText.Of("No primary");

        if (Engines.RunningCount is not > 0 || Engines.PrimaryCount == 1)
        {
            Problems.Remove(primary);
            return;
        }

        if (IsPrimaryMissing)
            Show(primary, NoPrimaryText);
        else
            ShowPrimaries();
    }

    // A show has one primary, so the user must know which engines to correct.
    private void ShowPrimaries()
    {
        var count = UiText.Format("{0} primaries", Engines.PrimaryCount);
        var names = string.Join(", ", Engines.Primaries.Select(row => row.ShownName));
        Show(primary, $"{count}: {names}", count, Engines.Primary);
    }

    private void Show(NetworkProblem problem, string text) => Show(problem, text, text, null);

    private void Show(NetworkProblem problem, string text, string shortText, EngineRow? target)
    {
        problem.Text = text;
        problem.ShortText = shortText;
        problem.Target = target;
        if (!Problems.Contains(problem))
            Problems.Insert(Problems.Count(shown => shown.Kind < problem.Kind), problem);
    }
}
