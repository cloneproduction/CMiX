// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;

namespace CMiX.Studio.Avalonia.Views.Shell.Projects;

// One recent project: its picture, its name and its date. A click opens it.
public partial class CardProject : Button
{
    // In pixels: the widest card, so the picture stays sharp.
    public const int PictureWidth = 380;

    public CardProject()
    {
        InitializeComponent();
    }
}
