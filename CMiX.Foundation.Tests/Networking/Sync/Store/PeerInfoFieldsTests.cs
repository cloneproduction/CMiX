// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using StackExchange.Redis;
using Xunit;
using CMiX.Foundation.Networking.Sync.Peers;
using CMiX.Foundation.Networking.Sync.Store;
using StreamPosition = CMiX.Foundation.Networking.Sync.Store.StreamPosition;

namespace CMiX.Foundation.Tests.Networking.Sync.Store;

public class PeerInfoFieldsTests
{
    private static readonly string[] NumberFields = ["fps", "slowestFrame", "gpu", "vramUsed", "vramTotal", "cpu"];

    private static EngineReport FullReport() => new()
    {
        IsPrimary = true,
        FramesPerSecond = 59.9,
        SlowestFrame = 21.25,
        GpuPercent = 29,
        VramUsed = 2_254_857_830,
        VramTotal = 12_884_901_888,
        CpuPercent = 17.5
    };

    private static IReadOnlyDictionary<string, string> FieldsOf(EngineReport report)
        => PeerInfoFields.Of("Engine 1", "engine", new StreamPosition(7, 1), report);

    private static PeerInfo Read(IReadOnlyDictionary<string, string> fields)
        => PeerInfoFields.Read("peer-1", PeerInfoFields.Write(fields));

    [Fact]
    public void Read_OfAllTheWrittenFields_GivesTheSamePeer()
    {
        var peer = Read(FieldsOf(FullReport()));

        var expected = new PeerInfo("peer-1", "Engine 1", "engine", Environment.MachineName, new StreamPosition(7, 1), SyncProtocol.Version)
        {
            Report = FullReport()
        };
        Assert.Equal(expected, peer);
    }

    [Fact]
    public void Of_WithAReport_WritesTheFieldsOfTheWire()
    {
        var fields = FieldsOf(FullReport());

        Assert.Equal("1", fields["primary"]);
        Assert.Equal("59.9", fields["fps"]);
        Assert.Equal("21.25", fields["slowestFrame"]);
        Assert.Equal("29", fields["gpu"]);
        Assert.Equal("2254857830", fields["vramUsed"]);
        Assert.Equal("12884901888", fields["vramTotal"]);
        Assert.Equal("17.5", fields["cpu"]);
    }

    [Fact]
    public void Of_WithNoReport_WritesNoFieldOfTheReport()
    {
        var fields = FieldsOf(null);

        Assert.Equal(["host", "lastAppliedId", "name", "protocol", "role"], fields.Keys.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void Of_WithMissingNumbers_WritesOnlyThePrimary()
    {
        var fields = FieldsOf(new EngineReport());

        Assert.Equal("0", fields["primary"]);
        Assert.Empty(fields.Keys.Intersect(NumberFields));
        Assert.Equal(new EngineReport(), Read(fields).Report);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void Of_WithANumberThatIsNotFinite_WritesNoField(double number)
    {
        var report = new EngineReport { FramesPerSecond = number, SlowestFrame = number, GpuPercent = number, CpuPercent = number };

        Assert.Empty(FieldsOf(report).Keys.Intersect(NumberFields));
    }

    [Fact]
    public void Read_OfAnOlderEngine_GivesNoReport()
    {
        var peer = Read(new Dictionary<string, string> { ["name"] = "Engine 1", ["role"] = "engine", ["protocol"] = "19" });

        Assert.Equal("Engine 1", peer.Name);
        Assert.Null(peer.Report);
    }

    [Fact]
    public void Read_WithNumbersAndNoPrimary_GivesNoReport()
    {
        Assert.Null(Read(new Dictionary<string, string> { ["name"] = "Engine 1", ["fps"] = "60" }).Report);
    }

    [Fact]
    public void Read_WithAnUnknownField_GivesTheOtherFields()
    {
        var fields = new Dictionary<string, string>(FieldsOf(FullReport())) { ["temperature"] = "71" };

        Assert.Equal(FullReport(), Read(fields).Report);
    }

    [Theory]
    [InlineData("")]
    [InlineData("fast")]
    [InlineData("59,9")]
    [InlineData("NaN")]
    [InlineData("Infinity")]
    [InlineData("-Infinity")]
    [InlineData("1e999")]
    public void Read_WithATextThatIsNoNumber_GivesMissingNumbersAndKeepsThePeer(string text)
    {
        var fields = new Dictionary<string, string>(FieldsOf(FullReport()));
        foreach (var name in NumberFields)
            fields[name] = text;

        var peer = Read(fields);

        Assert.Equal("Engine 1", peer.Name);
        Assert.Equal(new EngineReport { IsPrimary = true }, peer.Report);
    }

    [Fact]
    public void Read_WithOneBadText_KeepsTheOtherNumbers()
    {
        var fields = new Dictionary<string, string>(FieldsOf(FullReport())) { ["gpu"] = "fast" };

        Assert.Equal(FullReport() with { GpuPercent = null }, Read(fields).Report);
    }

    [Fact]
    public void Read_WithABadPrimary_GivesAReportThatIsNotPrimary()
    {
        var fields = new Dictionary<string, string>(FieldsOf(FullReport())) { ["primary"] = "yes" };

        Assert.Equal(FullReport() with { IsPrimary = false }, Read(fields).Report);
    }

    [Fact]
    public void Read_InACultureWithAComma_GivesTheSameNumbers()
    {
        var culture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("fr-FR");
        try
        {
            var fields = FieldsOf(FullReport());

            Assert.Equal("59.9", fields["fps"]);
            Assert.Equal(FullReport(), Read(fields).Report);
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }
}
