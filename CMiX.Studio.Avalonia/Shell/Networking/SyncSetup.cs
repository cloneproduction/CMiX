// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.Credentials;
using CMiX.Studio.Avalonia.Shell.Persistence;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.UI.Language;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Studio.Avalonia.Shell.Networking;

// The connection settings of the sync peer: the edit boxes, the checks, the save to the file and the restart of the peer.
// It also holds the pull that asks about unsaved changes first.
public sealed partial class SyncSetup : ObservableObject
{
    // The view translates these texts.
    public const string PortErrorText = "The port must be a whole number above zero.";
    public const string DatabaseErrorText = "The database must be a whole number of zero or more.";

    public SyncSetup(SyncPeer peer, ICredentialStore store, SettingsFile<ConnectionSettings> file, ProjectFile projectFile)
    {
        Peer = peer;
        _store = store;
        _file = file;
        _projectFile = projectFile;
    }

    private readonly ICredentialStore _store;
    private readonly SettingsFile<ConnectionSettings> _file;
    private readonly ProjectFile _projectFile;

    public SyncPeer Peer { get; }

    public event EventHandler? ConnectionApplied;

    [ObservableProperty]
    private string? ip;

    [ObservableProperty]
    private string? port;

    [ObservableProperty]
    private string? database;

    [ObservableProperty]
    private string? user;

    [ObservableProperty]
    private string? password;

    [ObservableProperty]
    private string? keyPrefix;

    [ObservableProperty]
    private string? peerName;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsUserEditable))]
    private bool useCredentialManager;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsUserEditable))]
    private string? credentialName;

    [ObservableProperty]
    private string errorText = string.Empty;

    private bool _isConnectionLoaded;

    // True when the pull that runs put the project of Redis in the session.
    private bool _isSnapshotApplied;

    // The Sync page of Preferences calls this when it shows. Only the first call loads the saved values, so the typed values stay.
    public void LoadConnectionOnce()
    {
        if (_isConnectionLoaded)
            return;

        LoadConnection();
    }

    // The credential gives the user and the password, so the two boxes are off.
    public bool IsUserEditable => !(UseCredentialManager && !string.IsNullOrEmpty(CredentialName));

    // The pull replaces the open project, so it asks about unsaved changes first. After the pull, the project has no path,
    // also when the pull fails after the snapshot: the next save would write the project of Redis over the old file.
    [RelayCommand]
    private async Task Pull()
    {
        if (!Peer.CanPull)
            return;
        if (!await _projectFile.ConfirmDiscardAsync())
            return;

        _isSnapshotApplied = false;
        Peer.SnapshotApplied += OnSnapshotApplied;
        try
        {
            await Peer.JoinAsync();
        }
        finally
        {
            Peer.SnapshotApplied -= OnSnapshotApplied;
            if (Peer.IsJoined || _isSnapshotApplied)
                _projectFile.ClearPath();
        }
    }

    private void OnSnapshotApplied(object? sender, EventArgs e) => _isSnapshotApplied = true;

    // The boxes show the file values, never the credential. WithFallbacks gives TextBoxIP a full address.
    [RelayCommand]
    private void LoadConnection()
    {
        var settings = _file.Current;
        var options = settings.ToSyncOptions();
        Ip = options.Ip;
        Port = options.Port.ToString(CultureInfo.InvariantCulture);
        Database = options.Database.ToString(CultureInfo.InvariantCulture);
        User = options.User;
        Password = options.Password;
        KeyPrefix = options.KeyPrefix;
        PeerName = options.PeerName;
        UseCredentialManager = settings.Redis.UseCredentialManager;
        CredentialName = settings.Redis.CredentialName;
        ErrorText = string.Empty;
        _isConnectionLoaded = true;
    }

    [RelayCommand]
    private void Connect()
    {
        if (!TryReadInt(Port, 1, out var portNumber))
        {
            ErrorText = PortErrorText;
            return;
        }

        if (!TryReadInt(Database, 0, out var databaseNumber))
        {
            ErrorText = DatabaseErrorText;
            return;
        }

        var settings = EditedSettings(portNumber, databaseNumber);

        try
        {
            _file.Save(settings);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ErrorText = UiText.Format("The sync settings are not saved: {0}", ex.Message);
            return;
        }

        ErrorText = string.Empty;

        // Both calls return at once. The peer connects on a background task.
        Peer.Stop();
        Peer.Start(settings.Resolve(_store).Options);
        ConnectionApplied?.Invoke(this, EventArgs.Empty);
    }

    private ConnectionSettings EditedSettings(int portNumber, int databaseNumber)
    {
        var edited = new SyncOptions(Ip, portNumber, databaseNumber, User ?? string.Empty,
            Password ?? string.Empty, KeyPrefix ?? string.Empty,
            PeerName ?? string.Empty, "studio");
        var settings = ConnectionSettings.FromSyncOptions(edited);
        settings.Redis.UseCredentialManager = UseCredentialManager;
        settings.Redis.CredentialName = CredentialName ?? string.Empty;
        // The unknown keys of the file stay as they are.
        var saved = _file.Current;
        settings.ExtensionData = saved.ExtensionData;
        settings.Redis.ExtensionData = saved.Redis.ExtensionData;
        return settings;
    }

    private static bool TryReadInt(string? text, int minimum, out int value) =>
        int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value) && value >= minimum;
}
