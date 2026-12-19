// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Globalization;
using CMiX.Foundation.Networking.Store;
using CMiX.Studio.Avalonia.Views.Shell.Networking;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Networking;

public class PeerSyncStateConverterTests
{
    private static object? Lag(StreamPosition peer, StreamPosition tail) =>
        new PeerSyncStateConverter().Convert([peer, tail], typeof(string), null, CultureInfo.InvariantCulture);

    [Fact]
    public void Convert_APeerAtPositionZero_ShowsNoLag()
    {
        Assert.Equal("", Lag(StreamPosition.Zero, new StreamPosition(1797653716851, 0)));
    }

    [Fact]
    public void Convert_APeerBehindTheTail_ShowsTheTimeBehind()
    {
        Assert.Equal("250 ms", Lag(new StreamPosition(1000, 0), new StreamPosition(1250, 0)));
    }

    [Fact]
    public void Convert_APeerAtTheTail_ShowsZero()
    {
        Assert.Equal("0", Lag(new StreamPosition(1000, 3), new StreamPosition(1000, 3)));
    }
}
