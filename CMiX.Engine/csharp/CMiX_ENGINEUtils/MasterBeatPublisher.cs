// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Reactive.Subjects;
using VL.IO.Redis;
using VL.Model;

namespace CMiX.Engine.Tempo;

// Publishes the beats that the engine has played, with the fraction, once per frame. Only the primary engine sends.
[ProcessNode]
public sealed class MasterBeatPublisher : IDisposable
{
    // The place of one beat in the tempo table of BeatSource. ComputeBeatInfos adds the same 6.
    private const int OneBeatIndex = 6;

    private readonly Publish<double> _publish;
    private readonly Subject<double> _beats = new();

    private string? _activationSpace;
    private string? _redisChannel;

    public MasterBeatPublisher([Pin(Visibility = PinVisibility.Hidden)] NodeContext nodeContext)
    {
        _publish = new Publish<double>(nodeContext);
    }

    public void Dispose()
    {
        _publish.Dispose();
        _beats.Dispose();
    }

    /// <param name="client">Redis client</param>
    /// <param name="activationSpace">Prefix of the Redis pub/sub channel. Not set or empty: sends nothing</param>
    /// <param name="isPrimary">True on the primary engine, false on the other engines</param>
    /// <param name="phases">The phase of each loop of the tempo table</param>
    /// <param name="cycles">The whole loops of each loop of the tempo table</param>
    public void Update(
        RedisClient? client,
        string? activationSpace,
        bool isPrimary,
        Spread<float>? phases,
        Spread<int>? cycles)
    {
        NameChannel(activationSpace);
        _publish.Update(isPrimary ? client : null, _redisChannel, _beats, new Optional<SerializationFormat>(SerializationFormat.MessagePack));

        if (phases is null || cycles is null || phases.Count <= OneBeatIndex || cycles.Count <= OneBeatIndex)
            return;

        var beats = cycles[OneBeatIndex] + (double)phases[OneBeatIndex];
        if (!double.IsFinite(beats) || beats < 0)
            return;

        _beats.OnNext(beats);
    }

    private void NameChannel(string? activationSpace)
    {
        if (activationSpace == _activationSpace)
            return;

        _activationSpace = activationSpace;
        _redisChannel = null;
        if (!string.IsNullOrEmpty(activationSpace))
            _redisChannel = $"{activationSpace}:beat";
    }
}
