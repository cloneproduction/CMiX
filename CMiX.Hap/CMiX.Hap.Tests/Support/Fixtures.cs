// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Globalization;

namespace CMiX.Hap.Tests.Support;

// Gives the fixture clips of the Fixtures folder and reads their packet tables.
// Fixtures/make-fixtures.ps1 makes the clips and the tables.
// A field with no '=' is an empty side data section of ffprobe. The reader skips it.
internal static class Fixtures
{
    public static string Folder() => Path.Combine(AppContext.BaseDirectory, "Fixtures");

    public static string ClipPath(string name) => Path.Combine(Folder(), name + ".mov");

    public static string PacketTablePath(string name) => Path.Combine(Folder(), name + ".packets.txt");

    // The bytes of the first video packet of the clip, at the position of the packet table.
    public static byte[] ReadFirstVideoSample(string name)
    {
        var packets = ReadPackets(name);
        var packet = packets.PacketsOf(packets.Video)[0];
        using var file = File.OpenRead(ClipPath(name));
        file.Position = packet.Position;
        var sample = new byte[packet.Size];
        file.ReadExactly(sample);
        return sample;
    }

    public static FixturePackets ReadPackets(string name)
    {
        var streams = new List<FixtureStream>();
        var packets = new List<FixturePacket>();
        foreach (var line in File.ReadAllLines(PacketTablePath(name)))
        {
            var fields = line.Split('|');
            var values = Values(fields);
            if (fields[0] == "stream")
                streams.Add(ReadStream(values));
            else if (fields[0] == "packet")
                packets.Add(ReadPacket(values));
        }
        return new FixturePackets(streams, packets);
    }

    private static Dictionary<string, string> Values(string[] fields)
    {
        var values = new Dictionary<string, string>();
        foreach (var field in fields.Skip(1))
        {
            var separator = field.IndexOf('=');
            if (separator < 0)
                continue;
            values[field[..separator]] = field[(separator + 1)..];
        }
        return values;
    }

    private static FixtureStream ReadStream(Dictionary<string, string> values) => new(
        ReadInt(values, "index"),
        values["codec_type"],
        values["codec_name"],
        values["codec_tag_string"],
        ReadTimescale(values["time_base"]),
        ReadIntOrZero(values, "sample_rate"),
        ReadIntOrZero(values, "channels"));

    private static FixturePacket ReadPacket(Dictionary<string, string> values) => new(
        ReadInt(values, "stream_index"),
        ReadLong(values, "pts"),
        ReadLong(values, "duration"),
        ReadLong(values, "pos"),
        ReadInt(values, "size"));

    // ffprobe writes the time base as "1/<timescale>".
    private static int ReadTimescale(string timeBase) =>
        int.Parse(timeBase[(timeBase.IndexOf('/') + 1)..], CultureInfo.InvariantCulture);

    private static int ReadInt(Dictionary<string, string> values, string key) =>
        int.Parse(values[key], CultureInfo.InvariantCulture);

    private static long ReadLong(Dictionary<string, string> values, string key) =>
        long.Parse(values[key], CultureInfo.InvariantCulture);

    private static int ReadIntOrZero(Dictionary<string, string> values, string key)
    {
        if (values.TryGetValue(key, out var text))
            return int.Parse(text, CultureInfo.InvariantCulture);
        return 0;
    }
}
