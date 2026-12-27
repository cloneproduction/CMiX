// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.UI.Tests.Language;

public class TextExtensionModel : ObservableObject
{
    private string? name = "Play";
    private string? peer = "Studio 2";

    public string? Name
    {
        get => name;
        set => SetProperty(ref name, value);
    }

    public string? Peer
    {
        get => peer;
        set => SetProperty(ref peer, value);
    }
}
