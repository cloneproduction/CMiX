// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Playback;

namespace CMiX.Hap.Tests;

// Each step that adds a public type adds its name to this list.
public class PublicTypesTests
{
    private static readonly string[] Expected =
    [
        "ClipFrame",
        "ClipInfo",
        "ClipPlayer",
        "ClipState",
        "ClipStatus",
        "HapColorMode",
        "HapFile",
        "HapFrameLayout",
        "HapTextureFormat",
        "HapType",
        "PlaybackAnchor",
        "PlaybackStatistics",
        "PlayDirection",
        "PlayheadAnchor",
        "PlayheadPosition",
        "PlayMode",
        "Transport",
    ];

    [Fact]
    public void Scan_PublicTypesOfTheLibrary_AreThePinnedList()
    {
        var actual = typeof(ClipStatus).Assembly.GetExportedTypes()
            .Select(type => type.Name)
            .Order()
            .ToArray();
        Assert.Equal(Expected.Order().ToArray(), actual);
    }
}
