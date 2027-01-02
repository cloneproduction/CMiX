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
        var name = string.Empty;
        var role = string.Empty;
        var host = string.Empty;
        var lastAppliedId = StreamPosition.Zero;
        var protocol = 1;

        foreach (var entry in entries)
        {
            switch ((string)entry.Name)
            {
                case Name:
                    name = entry.Value;
                    break;
                case Role:
                    role = entry.Value;
                    break;
                case Host:
                    host = entry.Value;
                    break;
                case LastAppliedId:
                    if (!StreamPosition.TryParse(entry.Value, out lastAppliedId))
                        lastAppliedId = StreamPosition.Zero;
                    break;
                case SyncProtocol.Field:
                    protocol = SyncProtocol.Parse(entry.Value);
                    break;
            }
        }

        return new PeerInfo(peerId, name, role, host, lastAppliedId, protocol) { Report = ReportOf(entries) };
    }

    // Null when the peer wrote no field for the primary.
    private static EngineReport ReportOf(HashEntry[] entries)
    {
        var report = new EngineReport();
        var hasPrimary = false;

        foreach (var entry in entries)
        {
            switch ((string)entry.Name)
            {
                case Primary:
                    hasPrimary = true;
                    report = report with { IsPrimary = (string)entry.Value == Yes };
                    break;
                case FramesPerSecond:
                    report = report with { FramesPerSecond = DoubleOf(entry.Value) };
                    break;
                case SlowestFrame:
                    report = report with { SlowestFrame = DoubleOf(entry.Value) };
                    break;
                case Gpu:
                    report = report with { GpuPercent = DoubleOf(entry.Value) };
                    break;
                case VramUsed:
                    report = report with { VramUsed = LongOf(entry.Value) };
                    break;
                case VramTotal:
                    report = report with { VramTotal = LongOf(entry.Value) };
                    break;
                case Cpu:
                    report = report with { CpuPercent = DoubleOf(entry.Value) };
                    break;
            }
        }

        if (!hasPrimary)
            return null;

        return report;
    }

    // Null for a text that is no finite number.
    private static double? DoubleOf(string text)
    {
        if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) && double.IsFinite(number))
            return number;

        return null;
    }

    private static long? LongOf(string text)
    {
        if (long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number))
            return number;

        return null;
    }
}
