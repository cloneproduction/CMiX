// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;

namespace CMiX.Studio.Avalonia.Shell.Settings;

// A settings file of any shape, for SettingsSave.
public interface ISettingsFile
{
    string FilePath { get; }

    // True when the file exists, the last load could not read it, and no copy of it exists yet.
    bool IsUnread { get; }

    event EventHandler? Changed;

    // Writes the current settings when they changed. A write that fails throws.
    void SaveCurrent();
}
