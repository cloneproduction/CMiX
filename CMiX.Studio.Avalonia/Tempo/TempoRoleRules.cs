// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Studio.Avalonia.Tempo
{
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
                return "No other device";

            if (peerCount == 1)
                return "1 device linked";

            return $"{peerCount} devices linked";
        }

        private static string FollowerStatusText(ClockSignal signal)
        {
            if (signal == ClockSignal.Lost)
                return "Signal lost, last tempo kept";

            return "Following the external clock";
        }
    }
}
