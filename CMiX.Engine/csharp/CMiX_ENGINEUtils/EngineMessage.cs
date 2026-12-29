// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using VL.Serialization.MessagePack;

namespace CMiX.Engine.Networking;

// A value of any type with a name, for the Studio. EngineMessagePublisher sends it.
public abstract record EngineMessage(string Name)
{
    /// <param name="name">Name of the message. The Studio reads the message by this name</param>
    /// <param name="value">The value to send. The Studio must read the same type</param>
    public static EngineMessage Create<T>(string name, T value) => new ValueMessage<T>(name, value);

    internal abstract byte[] ToPayload();

    private sealed record ValueMessage<T>(string Name, T Value) : EngineMessage(Name)
    {
        internal override byte[] ToPayload() => MessagePackSerialization.Serialize(Value);
    }
}
