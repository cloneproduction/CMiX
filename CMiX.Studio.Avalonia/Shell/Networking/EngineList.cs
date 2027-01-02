// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using CMiX.Foundation.Networking.Sync;
using CMiX.Foundation.Networking.Sync.Peers;
using CMiX.Foundation.Networking.Sync.Store;
using CMiX.UI.Controls.Buttons;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Studio.Avalonia.Shell.Networking;

// Remembers each engine that the Studio saw, and says which one is late, lost or primary. The owner gives it each reading
// of the peers and a tick. All the calls come on the UI thread.
public sealed class EngineList : ObservableObject
{
    private readonly SyncTimings timings;
    private readonly TimeProvider time;
    private readonly long start;

    private readonly EngineRestarts restarts;
    private readonly EngineGrace grace;

    private EngineLateness lateness;

    // Null before the first reading.
    private TimeSpan? lastReading;

    private EngineRow? primary;
    private int? runningCount;

    public EngineList(SyncTimings timings, TimeProvider time)
    {
        this.timings = timings;
        this.time = time;
        start = time.GetTimestamp();
        lateness = new EngineLateness(timings);
        restarts = new EngineRestarts(this, timings);
        Slots = new EngineSlots(this);
        grace = new EngineGrace(timings);
    }

    // In the order in which the engines came.
    public ObservableCollection<EngineRow> Rows { get; } = [];

    public EngineSlots Slots { get; }

    // The first engine by name that says primary. A lost one stays until another engine says primary or the user removes it.
    public EngineRow? Primary
    {
        get => primary;
        private set
        {
            if (SetProperty(ref primary, value))
                Slots.OnPrimaryChanged();
        }
    }

    // The engines that say primary, by name. A lost primary that stays is one of them.
    public IReadOnlyList<EngineRow> Primaries { get; private set; } = [];

    public int PrimaryCount => Primaries.Count;

    // How many engines run. Null when the Studio does not know it: no reading, an old one, or every engine can still come back.
    public int? RunningCount
    {
        get => runningCount;
        private set => SetProperty(ref runningCount, value);
    }

    // True when engines run and none is primary.
    public bool IsPrimaryMissing => RunningCount > 0 && PrimaryCount == 0;

    // The time since the start of the list.
    internal TimeSpan Now => time.GetElapsedTime(start);

    public void AddReading(PeersListedEventArgs reading)
    {
        var now = Now;
        if (grace.IsAfterOutage(now, lastReading))
        {
            grace.Start(now);
            ForgetAges();
        }

        var missing = Rows.Where(row => !IsInLastReading(row)).ToList();
        lastReading = now;
        lateness.AddReading(reading.Tail, now);

        // A scan of Redis can give a key two times.
        var engines = reading.Peers.Where(peer => peer.IsEngine).DistinctBy(peer => peer.PeerID).ToList();
        var newEngines = new List<PeerInfo>();
        foreach (var engine in engines)
        {
            var row = Rows.FirstOrDefault(row => row.PeerID == engine.PeerID);
            if (row is null)
                newEngines.Add(engine);
            else
                ShowEngine(row, engine, now);
        }

        restarts.RemoveOldLines();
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
        Slots.Show(missing.Where(IsInLastReading).ToList());
    }

    // Call it about each second. Only a reading can say that an engine is lost.
    public void Tick()
    {
        if (lastReading is not { } last)
            return;

        var now = Now;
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

        Slots.OrderWhenDue(now);
    }

    // The keys of the engines can be gone at the next reading. Before the first reading, no engine can be missing.
    public void MarkConnectionLost()
    {
        if (lastReading is not null)
            grace.MarkConnectionLost();
    }

    // Takes the line of a lost engine out. The same line comes back with the engine.
    public void RemoveLost(EngineRow row)
    {
        if (row.State != EngineState.Lost)
            return;

        Rows.Remove(row);
        restarts.Remember(row);
        ShowSharedNames();
        ShowPrimary();
        Slots.Show([]);
    }

    // For another Redis: its engines and its stream are other ones.
    public void Clear()
    {
        Rows.Clear();
        ShowPrimary();
        Slots.Clear();
        restarts.Clear();
        lateness = new EngineLateness(timings);
        lastReading = null;
        grace.Clear();
        RunningCount = null;
    }

    internal bool IsInLastReading(EngineRow row) => row.LastSeenAt == lastReading;

    // Two readings with an outage between them are not two in a row.
    private void ForgetAges()
    {
        foreach (var row in Rows)
            row.Age = TimeSpan.Zero;
    }

    // A restarted engine takes the line that it left, also a line that the user removed. Else the engine is new.
    private void AddEngine(PeerInfo engine, TimeSpan now)
    {
        var row = restarts.FindLine(engine) ?? new EngineRow();
        row.PeerID = engine.PeerID;
        row.LastAppliedId = engine.LastAppliedId;
        row.AppearedAt = now;
        row.AgeStart = now;
        row.Age = TimeSpan.Zero;
        ShowEngine(row, engine, now);
        if (!Rows.Contains(row))
            Rows.Add(row);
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
        if (grace.IsRunning(now))
            ShowState(row, EngineState.Unknown);
        else
            ShowState(row, EngineState.Lost);
    }

    // Each change of a state goes through here.
    private static void ShowState(EngineRow row, EngineState state) => row.State = state;

    private static bool IsOtherVersion(PeerInfo engine) => engine.Protocol != SyncProtocol.Version;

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
        var primaries = FindPrimaries();
        if (primaries.Count == 0 && Primary is not null && Rows.Contains(Primary) && !IsInLastReading(Primary))
            primaries.Add(Primary);

        Primaries = primaries;
        Primary = primaries.FirstOrDefault();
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
    private List<EngineRow> FindPrimaries()
    {
        var primaries = new List<EngineRow>();
        var candidates = Rows.Where(row => row.IsPrimary)
            .Order(new EngineOrder(EngineColumn.Name, SortDirection.Down))
            .ThenByDescending(row => row.AppearedAt);
        foreach (var row in candidates)
        {
            if (!primaries.Any(next => restarts.IsRestart(row, next)))
                primaries.Add(row);
        }

        return primaries;
    }
}
