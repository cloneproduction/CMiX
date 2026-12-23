// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;

namespace CMiX.Studio.Avalonia.Views.Compositing;

// The settings of a composable in their box, then the content. The DataContext is the composable.
public partial class PanelComposable : ContentControl
{
    // False on a composable that is not in a stack: it has no alpha and no blend.
    public static readonly StyledProperty<bool> ShowsSettingsProperty =
        AvaloniaProperty.Register<PanelComposable, bool>(nameof(ShowsSettings), true);

    public bool ShowsSettings
    {
        get => GetValue(ShowsSettingsProperty);
        set => SetValue(ShowsSettingsProperty, value);
    }

    public PanelComposable()
    {
        InitializeComponent();
    }
}
