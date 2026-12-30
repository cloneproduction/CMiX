// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.Store;
using CMiX.UI.Controls.Buttons;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Studio.Avalonia.Shell.Networking;

// Remembers each engine that the Studio saw, and says which one is late, lost or primary. The owner gives it each reading
// of the peers and a tick. All the calls come on the UI thread.
public sealed partial class EngineList : ObservableObject
{
    private const string EngineRole = "engine";

    // With more, the Studio forgets the engine that was removed first.
    internal const int MaxRemoved = 100;

    private readonly SyncTimings timings;
    private readonly TimeProvider time;
    private readonly long start;

    // The lost engines that the user removed, the oldest first.
    private readonly List<EngineRow> removed = [];

    private EngineLateness lateness;

    // Null before the first reading.
    private TimeSpan? lastReading;

    // True from a lost connection to the next reading.
    private bool isConnectionLost;

    // An engine that is not in a reading before this time can still come back.
    private TimeSpan graceEnd;

    private EngineRow? primary;
    private int primaryCount;
    private int? runningCount;

    public EngineList(SyncTimings timings, TimeProvider time)
    {
        this.timings = timings;
        this.time = time;
        start = time.GetTimestamp();
        lateness = new EngineLateness(timings);
        Grace = GraceOf(timings);
    }

    // In the order in which the engines came.
    public ObservableCollection<EngineRow> Rows { get; } = [];

    // The first engine by name that says primary. A lost one stays until another engine says primary or the user removes it.
    public EngineRow? Primary
    {
        get => primary;
        private set
        {
            if (SetProperty(ref primary, value))
                OnPropertyChanged(nameof(IsPrimarySelected));
        }
    }

    // How many engines are primary. A lost primary that stays counts.
    public int PrimaryCount
    {
        get => primaryCount;
        private set => SetProperty(ref primaryCount, value);
    }

    // How many engines run. Null when the Studio does not know it: no reading, an old one, or every engine can still come back.
    public int? RunningCount
    {
        get => runningCount;
        private set => SetProperty(ref runningCount, value);
    }

    // How long an engine has to come back after an outage.
    internal TimeSpan Grace { get; }

    // The engine connects again, waits for its next write and writes its key. Then the Studio reads it.
    private static TimeSpan GraceOf(SyncTimings timings)
    {
        var write = timings.StoreCheckInterval + RedisSyncStore.CommandTimeout;
        var reading = timings.StoreCheckInterval;
        return RedisSyncStore.ReconnectTime + write + reading;
    }

    // The role is a text that the patch of the engine sets, with or without a capital letter.
    private static bool IsEngine(PeerInfo peer) => string.Equals(peer.Role, EngineRole, StringComparison.OrdinalIgnoreCase);

    public void AddReading(PeersListedEventArgs reading)
    {
        var now = time.GetElapsedTime(start);
        if (IsAfterOutage(now))
            StartGrace(now);

        var missing = Rows.Where(row => !IsInLastReading(row)).ToList();
        lastReading = now;
        lateness.AddReading(reading.Tail, now);

        // A scan of Redis can give a key two times.
        var engines = reading.Peers.Where(IsEngine).DistinctBy(peer => peer.PeerID).ToList();
        var newEngines = new List<PeerInfo>();
        foreach (var engine in engines)
        {
            var row = Rows.FirstOrDefault(row => row.PeerID == engine.PeerID);
            if (row is null)
                newEngines.Add(engine);
            else
                ShowEngine(row, engine, now);
        }

        RemoveRestarted();
        foreach (var engine in newEngines)
            AddEngine(engine, now);

        foreach (var row in Rows)
        {
            if (!IsInLastReading(row))
                ShowMissing(row, now);
        }

        RemoveOldTails(engines);
        ShowSharedNames();
        ShowPrimary();
        ShowRunning();
        ShowOthers(missing.Where(IsInLastReading).ToList());
    }

    // Call it about each second. Only a reading can say that an engine is lost.
    public void Tick()
    {
        if (lastReading is not { } last)
            return;

        var now = time.GetElapsedTime(start);
        var isReadingOld = now - last > timings.PeerTimeToLive;
        foreach (var row in Rows)
        {
            if (isReadingOld)
                ShowState(row, EngineState.Unknown);
            else if (row.State == EngineState.Lost)
                row.LostFor = now - row.LastSeenAt;
        }

        if (isReadingOld)
            RunningCount = null;

        OrderWhenDue(now);
    }

    // The keys of the engines can be gone at the next reading. Before the first reading, no engine can be missing.
    public void MarkConnectionLost() => isConnectionLost = lastReading is not null;

    // Takes the line of a lost engine out. The same line comes back with the engine.
    public void RemoveLost(EngineRow row)
    {
        if (row.State != EngineState.Lost)
            return;

        Rows.Remove(row);
        removed.Add(row);
        if (removed.Count > MaxRemoved)
            removed.RemoveAt(0);

        ShowSharedNames();
        ShowPrimary();
        ShowOthers([]);
    }

    // For another Redis: its engines and its stream are other ones.
    public void Clear()
    {
        Rows.Clear();
        ShowPrimary();
        ClearOthers();
        removed.Clear();
        lateness = new EngineLateness(timings);
        lastReading = null;
        isConnectionLost = false;
        graceEnd = TimeSpan.Zero;
        RunningCount = null;
    }

    private bool IsInLastReading(EngineRow row) => row.LastSeenAt == lastReading;

    // In a pause that is too long, a key can end between two writes.
    private bool IsAfterOutage(TimeSpan now)
    {
        if (isConnectionLost)
            return true;

        return lastReading is { } last && now - last > timings.PeerTimeToLive - timings.StoreCheckInterval;
    }

    private void StartGrace(TimeSpan now)
    {
        isConnectionLost = false;
        graceEnd = now + Grace;

        // Two readings with an outage between them are not two in a row.
        foreach (var row in Rows)
            row.Age = TimeSpan.Zero;
    }

    // A restarted engine takes the line that it left, also a line that the user removed. Else the engine is new.
    private void AddEngine(PeerInfo engine, TimeSpan now)
    {
        var left = Rows.Where(row => !IsInLastReading(row) && row.IsSameEngine(engine.Name, engine.Host)).MaxBy(row => row.LastSeenAt);
        var row = left ?? TakeRemoved(engine) ?? new EngineRow();
        row.PeerID = engine.PeerID;
        row.LastAppliedId = engine.LastAppliedId;
        row.AppearedAt = now;
        row.AgeStart = now;
        row.Age = TimeSpan.Zero;
        ShowEngine(row, engine, now);
        if (left is null)
            Rows.Add(row);
    }

    private EngineRow? TakeRemoved(PeerInfo engine)
    {
        var row = removed.FindLast(row => row.IsSameEngine(engine.Name, engine.Host));
        if (row is not null)
            removed.Remove(row);

        return row;
    }

    private void ShowEngine(EngineRow row, PeerInfo engine, TimeSpan now)
    {
        // The engine starts from a lower position again, so the old tails say nothing of it.
        if (engine.LastAppliedId < row.LastAppliedId)
        {
            row.AgeStart = now;
            row.Age = TimeSpan.Zero;
        }

        row.LastSeenAt = now;
        row.LastAppliedId = engine.LastAppliedId;
        row.Name = engine.Name;
        row.Host = engine.Host;
        row.Report = engine.Report;
        row.LostFor = TimeSpan.Zero;

        if (IsOtherVersion(engine))
        {
            row.Age = TimeSpan.Zero;
            ShowState(row, EngineState.OtherVersion);
            return;
        }

        var previousAge = row.Age;
        row.Age = lateness.AgeOf(engine.LastAppliedId, row.AgeStart);
        if (row.HasNoFrames)
            ShowState(row, EngineState.Frozen);
        else if (lateness.IsLate(previousAge, row.Age))
            ShowState(row, EngineState.Late);
        else
            ShowState(row, EngineState.Running);
    }

    private void ShowMissing(EngineRow row, TimeSpan now)
    {
        row.Report = null;
        row.Age = TimeSpan.Zero;
        row.LostFor = now - row.LastSeenAt;
        if (now < graceEnd)
            ShowState(row, EngineState.Unknown);
        else
            ShowState(row, EngineState.Lost);
    }

    // Each change of a state goes through here.
    private static void ShowState(EngineRow row, EngineState state) => row.State = state;

    private static bool IsOtherVersion(PeerInfo engine) => engine.Protocol != SyncProtocol.Version;

    // The key of an engine that restarted fast ends after the new engine came. The new line stays.
    private void RemoveRestarted()
    {
        foreach (var row in Rows.ToList())
        {
            if (!IsInLastReading(row) && Rows.Any(other => other != row && IsRestart(row, other)))
                Rows.Remove(row);
        }
    }

    // The old key lives on for its time to live, and the reading after its end can be one interval later.
    // Two engines that run together for longer are two engines.
    private bool IsRestart(EngineRow old, EngineRow next)
    {
        if (!next.IsSameEngine(old.Name, old.Host))
            return false;
        if (next.AppearedAt < old.AppearedAt || next.AppearedAt > old.LastSeenAt)
            return false;

        return old.LastSeenAt - next.AppearedAt <= timings.PeerTimeToLive + timings.StoreCheckInterval;
    }

    // An engine of another version never moves, so it must not keep the old tails.
    private void RemoveOldTails(List<PeerInfo> engines)
    {
        var following = engines.Where(engine => !IsOtherVersion(engine)).ToList();
        if (following.Count > 0)
            lateness.RemoveUpTo(following.Min(engine => engine.LastAppliedId));
    }

    private void ShowSharedNames()
    {
        var counts = Rows.CountBy(row => row.Name).ToDictionary();
        foreach (var row in Rows)
            row.IsNameShared = counts[row.Name] > 1;
    }

    private void ShowPrimary()
    {
        var primaries = Primaries();
        if (primaries.Count == 0 && Primary is not null && Rows.Contains(Primary) && !IsInLastReading(Primary))
            primaries.Add(Primary);

        Primary = primaries.FirstOrDefault();
        PrimaryCount = primaries.Count;
    }

    private void ShowRunning()
    {
        var running = Rows.Count(IsInLastReading);
        if (running == 0 && Rows.Any(row => row.State == EngineState.Unknown))
            RunningCount = null;
        else
            RunningCount = running;
    }

    // The engines of the last reading that say primary, by name. The old key of an engine that restarted does not count.
    private List<EngineRow> Primaries()
    {
        var primaries = new List<EngineRow>();
        var candidates = Rows.Where(row => row.IsPrimary)
            .Order(new EngineOrder(EngineColumn.Name, SortDirection.Down))
            .ThenByDescending(row => row.AppearedAt);
        foreach (var row in candidates)
        {
            if (!primaries.Any(next => IsRestart(row, next)))
                primaries.Add(row);
        }

        return primaries;
    }
}
