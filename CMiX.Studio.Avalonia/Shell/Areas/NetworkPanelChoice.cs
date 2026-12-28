// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Studio.Avalonia.Shell.Areas;

// The sync with the peers.
public sealed class NetworkPanelChoice : PanelChoice
{
    public NetworkPanelChoice() : base(key: "Network", name: "Network", iconKey: "Network") { }

    public override bool TakesKeysFromPointer => false;
}
