// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using CMiX.Foundation.Networking.Store;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Studio.Avalonia.Shell.Networking;

// One engine of the show. EngineList writes it. It stays the same object when the engine is lost, comes back or restarts.
public sealed class EngineRow : ObservableObject
{
    private string name = string.Empty;
    private string host = string.Empty;
    private bool isNameShared;
    private EngineState state;
    private EngineReport? report;
    private TimeSpan age;
    private TimeSpan lostFor;

    internal EngineRow()
    {
    }

    public string Name
    {
        get => name;
        internal set => SetProperty(ref name, value);
    }

    // The name of the machine.
    public string Host
    {
        get => host;
        internal set => SetProperty(ref host, value);
    }

    // True when another line has the same name, so the line shows the machine too.
    public bool IsNameShared
    {
        get => isNameShared;
        internal set => SetProperty(ref isNameShared, value);
    }

    public EngineState State
    {
        get => state;
        internal set => SetProperty(ref state, value);
    }

    // The numbers of the last reading. Null when the engine gives none or is not in the reading. A number in it can be null too.
    public EngineReport? Report
    {
        get => report;
        internal set => SetProperty(ref report, value);
    }

    // How long the engine is behind the stream, at the last reading.
    public TimeSpan Age
    {
        get => age;
        internal set => SetProperty(ref age, value);
    }

    // The time since the last reading with the engine. It counts while the engine is lost.
    public TimeSpan LostFor
    {
        get => lostFor;
        internal set => SetProperty(ref lostFor, value);
    }

    // The times are times since the start of EngineList.
    internal string PeerID { get; set; } = string.Empty;

    internal StreamPosition LastAppliedId { get; set; }

    // The first reading with this PeerID.
    internal TimeSpan AppearedAt { get; set; }

    internal TimeSpan LastSeenAt { get; set; }

    // The age counts from here at the earliest.
    internal TimeSpan AgeStart { get; set; }

    internal bool IsPrimary => Report is { IsPrimary: true };

    internal bool IsSameEngine(string otherName, string otherHost) => Name == otherName && Host == otherHost;
}
