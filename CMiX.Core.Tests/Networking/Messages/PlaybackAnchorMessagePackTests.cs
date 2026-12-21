// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Playback;
using VL.Serialization.MessagePack;
using Xunit;

namespace CMiX.Core.Tests.Networking.Messages;

public class PlaybackAnchorMessagePackTests
{
    private static (double, PlaybackAnchor?) RoundTrip((double, PlaybackAnchor?) value)
    {
        var bytes = MessagePackSerialization.Serialize(value);
        return MessagePackSerialization.Deserialize<(double, PlaybackAnchor?)>(new ReadOnlyMemory<byte>(bytes));
    }

    [Fact]
    public void RoundTrip_TupleWithAnAnchor_GivesTheSameValue()
    {
        var anchor = new PlayheadAnchor(3, 12.5, 48000, PlayDirection.Backward, 1.5, true);
        (double, PlaybackAnchor?) value = (7.25, new PlaybackAnchor("clip.mov:96000", anchor, PlayMode.PingPong, 1.5));

        Assert.Equal(value, RoundTrip(value));
    }

    [Fact]
    public void RoundTrip_TupleWithNull_GivesNull()
    {
        (double, PlaybackAnchor?) value = (7.25, null);

        Assert.Equal(value, RoundTrip(value));
    }
}
