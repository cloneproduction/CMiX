// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Studio.Avalonia.Shell.Networking;

// One problem in the bar of the panel. NetworkStatus writes it, and keeps one object for each kind.
public sealed class NetworkProblem : ObservableObject
{
    private string text = string.Empty;
    private string shortText = string.Empty;
    private EngineRow? target;

    internal NetworkProblem(NetworkProblemKind kind)
    {
        Kind = kind;
    }

    public NetworkProblemKind Kind { get; }

    // True for red, false for orange.
    public bool IsDanger => Kind is NetworkProblemKind.SyncError or NetworkProblemKind.Lost;

    // One engine shows its name: 1 late: DL-WALL-08. Two or more primaries show all their names.
    public string Text
    {
        get => text;
        internal set => SetProperty(ref text, value);
    }

    // With no name, for a narrow panel: 1 late.
    public string ShortText
    {
        get => shortText;
        internal set => SetProperty(ref shortText, value);
    }

    // True when a press shows more: the page Sync, or the line of the engine.
    public bool CanOpen => Kind == NetworkProblemKind.SyncError || Target is not null;

    // The first engine with this problem. Null when the problem has no engine.
    public EngineRow? Target
    {
        get => target;
        internal set
        {
            if (SetProperty(ref target, value))
                OnPropertyChanged(nameof(CanOpen));
        }
    }
}
