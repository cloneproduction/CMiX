// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;

namespace CMiX.Studio.Avalonia.Views.Preview;

// The panel that shows the image that the engine sends. Its DataContext is the PreviewReceiver.
public partial class PanelPreview : UserControl
{
    public PanelPreview()
    {
        InitializeComponent();
    }
}
