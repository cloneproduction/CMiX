// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using CMiX.Studio.Avalonia.Tempo;
using CMiX.Studio.Avalonia.Tests.Support;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Tempo;

public class TempoRoleRulesTests
{
    [AvaloniaTheory]
    [InlineData(TempoRole.Owner, 0, ClockSignal.Locked, "", "")]
    [InlineData(TempoRole.Peer, 0, ClockSignal.Locked, "没有其他设备", "No other device")]
    [InlineData(TempoRole.Peer, 1, ClockSignal.Locked, "已连接 1 台设备", "1 device linked")]
    [InlineData(TempoRole.Peer, 3, ClockSignal.Locked, "已连接 3 台设备", "3 devices linked")]
    [InlineData(TempoRole.Follower, 0, ClockSignal.Lost, "信号丢失，保持上一个速度", "Signal lost, last tempo kept")]
    [InlineData(TempoRole.Follower, 0, ClockSignal.Locked, "正在跟随外部时钟", "Following the external clock")]
    public void StatusText_LanguageChangedTwoTimes_FollowsTheLanguage(TempoRole role, int peerCount, ClockSignal signal,
                                                                      string chinese, string english)
    {
        LanguageScope.ChangeTwoTimes(
            () => Assert.Equal(chinese, TempoRoleRules.StatusText(role, peerCount, signal)),
            () => Assert.Equal(english, TempoRoleRules.StatusText(role, peerCount, signal)));
    }
}
