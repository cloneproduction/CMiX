// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.Credentials;

namespace CMiX.Studio.Avalonia.Shell.Settings;

// The settings of the Studio in studio-settings.json: the Redis connection, the interface and the autosave. docs/DEVELOPMENT.md shows the file.
public class StudioSettings
{
    public const string FileName = "studio-settings.json";

    public static string DefaultPath =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CMiX", FileName);

    // The file that the package installs next to the executable.
    public static string ShippedPath => Path.Combine(AppContext.BaseDirectory, FileName);

    public RedisSettings Redis { get; set; } = new();

    public InterfaceSettings Interface { get; set; } = new();

    public AutoSaveSettings AutoSave { get; set; } = new();

    // The keys that this build does not know. A save writes them back.
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ExtensionData { get; set; }

    // The file values with fallbacks. Resolve adds the Credential Manager.
    // WithFallbacks would give the machine name, so the Studio sets its own default first.
    public SyncOptions ToSyncOptions()
    {
        var peerName = string.IsNullOrEmpty(Redis.PeerName) ? "Studio" : Redis.PeerName;
        return new SyncOptions(Redis.Ip, Redis.Port, Redis.Database, Redis.User, Redis.Password, Redis.KeyPrefix, peerName, "studio")
            .WithFallbacks();
    }

    public ResolvedSyncOptions Resolve(ICredentialStore store)
    {
        return ToSyncOptions().WithCredential(UsedCredentialName(), store, "file");
    }

    // Empty when the file gives the user.
    public string UsedCredentialName()
    {
        if (Redis.UseCredentialManager)
            return Redis.CredentialName;

        return string.Empty;
    }

    public static StudioSettings FromSyncOptions(SyncOptions options) => new()
    {
        Redis = new RedisSettings
        {
            Ip = options.Ip,
            Port = options.Port,
            Database = options.Database,
            User = options.User,
            Password = options.Password,
            KeyPrefix = options.KeyPrefix,
            PeerName = options.PeerName
        }
    };
}
