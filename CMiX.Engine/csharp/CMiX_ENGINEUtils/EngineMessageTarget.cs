// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using VL.IO.Redis;

namespace CMiX.Engine.Networking;

// What all the publishers of one engine share: where to send, and the names that were sent in this frame.
internal sealed class EngineMessageTarget
{
    private readonly HashSet<string> _sentNames = [];

    public RedisClient? Client { get; private set; }

    public string? ActivationSpace { get; private set; }

    public static EngineMessageTarget Of(NodeContext nodeContext) =>
        nodeContext.AppHost.Services.GetOrAddService(_ => new EngineMessageTarget(), false);

    public void StartFrame(RedisClient? client, string? activationSpace)
    {
        Client = client;
        ActivationSpace = activationSpace;
        _sentNames.Clear();
    }

    // False when the name was already sent in this frame.
    public bool TakeName(string name) => _sentNames.Add(name);
}
