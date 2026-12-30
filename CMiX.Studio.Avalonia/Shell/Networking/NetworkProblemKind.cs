// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Studio.Avalonia.Shell.Networking;

// The problems that the bar of the panel shows, in their order on the screen.
public enum NetworkProblemKind
{
    SyncError,
    Lost,
    Frozen,
    Late,
    OtherVersion,
    // No engine is primary, or more than one.
    Primary,
}
