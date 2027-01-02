// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Globalization;
using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.LiveValues;
using CMiX.Studio.Avalonia.Language;
using CMiX.UI.Language;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Studio.Avalonia.Shell.Networking;

// The edits that the Studio sends and the messages that it gets, for each of the last 60 seconds.
public sealed partial class NetworkTraffic : ObservableObject
{
    // Edits that wait for less time are on their way.
    private static readonly TimeSpan LongestWait = TimeSpan.FromSeconds(2);

    private readonly SyncPeer peer;
    private readonly EngineMessages engineMessages;
    private readonly TimeProvider time;
    private readonly TrafficHistory sent = new();
    private readonly TrafficHistory received = new();

    // The time stamp since which edits wait. Null when none waits.
    private long? waitStart;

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

    internal NetworkTraffic(SyncPeer peer, EngineMessages engineMessages, TimeProvider time)
    {
        this.peer = peer;
        this.engineMessages = engineMessages;
        this.time = time;
    }

    internal void AddSecond()
    {
        sent.AddSecond(peer.SentMessages);
        received.AddSecond(engineMessages.ReceivedMessages);
        ReadWait();
    }

    // Forgets the seconds of before.
    internal void Restart()
    {
        sent.Restart(peer.SentMessages);
        received.Restart(engineMessages.ReceivedMessages);
        waitStart = null;
        ReadWait();
    }

    internal void ReadWait()
    {
        if (peer.PendingMessages == 0)
            waitStart = null;
        else
            waitStart ??= time.GetTimestamp();
    }

    internal void Show()
    {
        var waiting = peer.PendingMessages;
        IsSentWaiting = waiting > 0 && (!peer.IsConnected || IsWaitLong());
        if (IsSentWaiting)
            SentText = waiting.ToString(CultureInfo.InvariantCulture);
        else
            SentText = UiText.Format("{0} / s", sent.PerSecond);

        SentValues = sent.Values;
        ReceivedText = UiText.Format("{0} / s", received.PerSecond);
        ReceivedValues = received.Values;
    }

    private bool IsWaitLong() => waitStart is { } start && time.GetElapsedTime(start) >= LongestWait;
}
