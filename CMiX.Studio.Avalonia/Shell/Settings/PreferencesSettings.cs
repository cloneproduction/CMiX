// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CMiX.Studio.Avalonia.Shell.Settings;

// The preferences of the user in preferences.json: the interface and the autosave.
public class PreferencesSettings
{
    public const string FileName = "preferences.json";

    // A file can hold "Interface": null. It gives the defaults.
    public InterfaceSettings Interface
    {
        get;
        set => field = value ?? new InterfaceSettings();
    } = new();

    // A file can hold "AutoSave": null. It gives the defaults.
    public AutoSaveSettings AutoSave
    {
        get;
        set => field = value ?? new AutoSaveSettings();
    } = new();

    // The keys that this build does not know. A save writes them back.
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ExtensionData { get; set; }
}
