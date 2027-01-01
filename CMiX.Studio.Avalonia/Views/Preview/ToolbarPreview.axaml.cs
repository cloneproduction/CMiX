// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;

namespace CMiX.Studio.Avalonia.Views.Preview;

// The bar of the Preview panel: the sources, the name of the item, the pin, the zoom and the View popup with the channels and the guides. Its data context is the PreviewArea of the panel.
public partial class ToolbarPreview : UserControl
{
    public ToolbarPreview()
    {
        InitializeComponent();
    }
}
