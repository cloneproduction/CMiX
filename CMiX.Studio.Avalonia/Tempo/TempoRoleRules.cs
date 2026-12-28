// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.UI.Language;

namespace CMiX.Studio.Avalonia.Tempo;

// Gives what the tempo strip shows and allows for each role. No rule reads the name of a source.
public static class TempoRoleRules
{
    public static bool IsBpmEditable(TempoRole role) => role != TempoRole.Follower;

    public static bool IsBpmShared(TempoRole role) => role == TempoRole.Peer;

    public static bool ShowsTap(TempoRole role) => role != TempoRole.Follower;

    public static bool ShowsNudge(TempoRole role) => role == TempoRole.Follower;

    public static bool ShowsPeerCount(TempoRole role) => role == TempoRole.Peer;

    public static bool ShowsSignal(TempoRole role) => role == TempoRole.Follower;

    public static bool IsSignalLost(TempoRole role, ClockSignal signal) =>
        ShowsSignal(role) && signal == ClockSignal.Lost;

    // The status for the venue manager. The owner has no status.
    public static string StatusText(TempoRole role, int peerCount, ClockSignal signal)
    {
        if (role == TempoRole.Peer)
            return PeerStatusText(peerCount);

        if (role == TempoRole.Follower)
            return FollowerStatusText(signal);

        return string.Empty;
    }

    private static string PeerStatusText(int peerCount)
    {
        if (peerCount == 0)
            return UiText.Of("No other device");

        if (peerCount == 1)
            return UiText.Of("1 device linked");

        return UiText.Format("{0} devices linked", peerCount);
    }

    private static string FollowerStatusText(ClockSignal signal)
    {
        if (signal == ClockSignal.Lost)
            return UiText.Of("Signal lost, last tempo kept");

        return UiText.Of("Following the external clock");
    }
}
