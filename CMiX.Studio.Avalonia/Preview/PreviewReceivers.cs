// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using CMiX.Studio.Avalonia.Preview.Spout;
using CMiX.Studio.Avalonia.Shell.Logs;

namespace CMiX.Studio.Avalonia.Preview;

// Gives one receiver per Spout sender and channel. The panels that show one channel of one sender share its receiver.
public sealed class PreviewReceivers : IDisposable
{
    private readonly Log log;
    private readonly TimeProvider time;
    private readonly Dictionary<ReceiverKey, PreviewReceiver> receivers = [];

    public PreviewReceivers(Log log, TimeProvider time)
    {
        this.log = log;
        this.time = time;
    }

    // The receiver of all the channels of the sender.
    public PreviewReceiver ReceiverOf(string senderName) => ChannelReceiverOf(senderName, PreviewChannel.All);

    // The receiver of one channel of the sender. The first ask makes it.
    public PreviewReceiver ChannelReceiverOf(string senderName, PreviewChannel channel)
    {
        var key = new ReceiverKey(senderName, channel);
        if (receivers.TryGetValue(key, out var receiver))
            return receiver;

        receiver = new PreviewReceiver(log, time, new PreviewImage(), senderName, () => SpoutTextureCopy.CreateForChannel(channel));
        receivers.Add(key, receiver);
        return receiver;
    }

    public void Dispose()
    {
        foreach (var receiver in receivers.Values)
            receiver.Dispose();

        receivers.Clear();
    }

    private readonly record struct ReceiverKey(string SenderName, PreviewChannel Channel);
}
