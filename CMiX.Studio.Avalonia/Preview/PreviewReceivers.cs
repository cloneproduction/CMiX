// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using CMiX.Studio.Avalonia.Shell.Logs;

namespace CMiX.Studio.Avalonia.Preview;

// Gives one receiver per Spout sender. The panels that show one sender share its receiver.
public sealed class PreviewReceivers : IDisposable
{
    private readonly Log log;
    private readonly TimeProvider time;
    private readonly Dictionary<string, PreviewReceiver> receivers = [];

    public PreviewReceivers(Log log, TimeProvider time)
    {
        this.log = log;
        this.time = time;
    }

    // The receiver of the sender. The first ask makes it.
    public PreviewReceiver ReceiverOf(string senderName)
    {
        if (receivers.TryGetValue(senderName, out var receiver))
            return receiver;

        receiver = new PreviewReceiver(log, time, new PreviewImage(), senderName);
        receivers.Add(senderName, receiver);
        return receiver;
    }

    public void Dispose()
    {
        foreach (var receiver in receivers.Values)
            receiver.Dispose();

        receivers.Clear();
    }
}
