// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Studio.Avalonia.Shell.Networking;

// What the Studio knows of an engine.
public enum EngineState
{
    // No reading came, or the engine still has time to come back after an outage.
    Unknown,
    Running,
    Late,
    // The engine has another version of the sync, so it does not follow the project.
    OtherVersion,
    Lost,
}
