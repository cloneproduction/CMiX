// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Tests.Support;

// The packet table of one fixture clip: its streams and its packets in file order.
internal sealed record FixturePackets(IReadOnlyList<FixtureStream> Streams, IReadOnlyList<FixturePacket> Packets)
{
    public FixtureStream Video => Streams.Single(stream => stream.IsVideo);

    public FixtureStream? Audio => Streams.SingleOrDefault(stream => stream.IsAudio);

    public IReadOnlyList<FixturePacket> PacketsOf(FixtureStream stream) =>
        Packets.Where(packet => packet.StreamIndex == stream.Index).ToList();
}
