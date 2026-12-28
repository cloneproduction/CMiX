// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Studio.Avalonia.Shell.Areas;

// The image that the engine sends.
public sealed class PreviewPanelChoice : PanelChoice
{
    public PreviewPanelChoice() : base(key: "Preview", name: "Preview", iconKey: "Preview") { }

    public override bool TakesKeysFromPointer => false;
}
