// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Studio.Avalonia.Shell.Networking;

// One place in the list of the engines. A new order gives it another engine, so the view keeps the line.
public sealed partial class EngineSlot : ObservableObject
{
    [ObservableProperty]
    private EngineRow engine;

    internal EngineSlot(EngineRow engine) => this.engine = engine;
}
