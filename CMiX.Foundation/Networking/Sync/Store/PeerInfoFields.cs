// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Globalization;
using StackExchange.Redis;
using CMiX.Foundation.Networking.Sync.Peers;

namespace CMiX.Foundation.Networking.Sync.Store;

// The fields of the hash of one peer in Redis.
internal static class PeerInfoFields
{
    private const string Name = "name";
    private const string Role = "role";
    private const string Host = "host";
    private const string LastAppliedId = "lastAppliedId";

    private const string Primary = "primary";
    private const string FramesPerSecond = "fps";
    private const string SlowestFrame = "slowestFrame";
    private const string Gpu = "gpu";
    private const string VramUsed = "vramUsed";
    private const string VramTotal = "vramTotal";
    private const string Cpu = "cpu";

    private const string Yes = "1";
    private const string No = "0";

    // The fields of this peer. The store takes them as text. A null report writes no numbers.
    public static IReadOnlyDictionary<string, string> Of(string name, string role, StreamPosition lastAppliedId, EngineReport report)
    {
        var fields = new Dictionary<string, string>
        {
            [Name] = name,
            [Role] = role,
            [Host] = Environment.MachineName,
            [LastAppliedId] = lastAppliedId.ToString(),
            [SyncProtocol.Field] = SyncProtocol.Version.ToString(CultureInfo.InvariantCulture)
        };
        if (report is not null)
            AddReport(fields, report);

        return fields;
    }

    private static void AddReport(Dictionary<string, string> fields, EngineReport report)
    {
        fields[Primary] = report.IsPrimary ? Yes : No;
        AddNumber(fields, FramesPerSecond, report.FramesPerSecond);
        AddNumber(fields, SlowestFrame, report.SlowestFrame);
        AddNumber(fields, Gpu, report.GpuPercent);
        AddNumber(fields, VramUsed, report.VramUsed);
        AddNumber(fields, VramTotal, report.VramTotal);
        AddNumber(fields, Cpu, report.CpuPercent);
    }

    private static void AddNumber(Dictionary<string, string> fields, string name, double? number)
    {
        if (number is { } value && double.IsFinite(value))
            fields[name] = value.ToString(CultureInfo.InvariantCulture);
    }

    private static void AddNumber(Dictionary<string, string> fields, string name, long? number)
    {
        if (number is { } value)
            fields[name] = value.ToString(CultureInfo.InvariantCulture);
    }

    public static HashEntry[] Write(IReadOnlyDictionary<string, string> fields)
        => fields.Select(pair => new HashEntry(pair.Key, pair.Value ?? string.Empty)).ToArray();

    public static PeerInfo Read(string peerId, HashEntry[] entries)
    {
        var fields = new Dictionary<string, string>();
        foreach (var entry in entries)
            fields[entry.Name] = entry.Value;

        if (!StreamPosition.TryParse(TextOf(fields, LastAppliedId), out var lastAppliedId))
            lastAppliedId = StreamPosition.Zero;

        var protocol = 1;
        if (fields.TryGetValue(SyncProtocol.Field, out var version))
            protocol = SyncProtocol.Parse(version);

        return new PeerInfo(peerId, TextOf(fields, Name), TextOf(fields, Role), TextOf(fields, Host), lastAppliedId, protocol)
        {
            Report = ReportOf(fields)
        };
    }

    // Null when the peer wrote no field for the primary.
    private static EngineReport ReportOf(Dictionary<string, string> fields)
    {
        if (!fields.TryGetValue(Primary, out var primary))
            return null;

        return new EngineReport
        {
            IsPrimary = primary == Yes,
            FramesPerSecond = DoubleOf(fields, FramesPerSecond),
            SlowestFrame = DoubleOf(fields, SlowestFrame),
            GpuPercent = DoubleOf(fields, Gpu),
            VramUsed = LongOf(fields, VramUsed),
            VramTotal = LongOf(fields, VramTotal),
            CpuPercent = DoubleOf(fields, Cpu)
        };
    }

    private static string TextOf(Dictionary<string, string> fields, string name) => fields.GetValueOrDefault(name, string.Empty);

    // Null for a missing field, and for a text that is no finite number.
    private static double? DoubleOf(Dictionary<string, string> fields, string name)
    {
        if (double.TryParse(TextOf(fields, name), NumberStyles.Float, CultureInfo.InvariantCulture, out var number) && double.IsFinite(number))
            return number;

        return null;
    }

    private static long? LongOf(Dictionary<string, string> fields, string name)
    {
        if (long.TryParse(TextOf(fields, name), NumberStyles.Integer, CultureInfo.InvariantCulture, out var number))
            return number;

        return null;
    }
}
