// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Studio.Avalonia.Preview;

// What one Preview panel shows of its image.
public sealed class PreviewViewSettings : ObservableObject
{
    public PreviewZoom Zoom { get; } = new();

    public PreviewGuides Guides { get; } = new();

    public PreviewChannel Channel
    {
        get;
        set => SetProperty(ref field, value);
    }
}
