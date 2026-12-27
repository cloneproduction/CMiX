// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using CMiX.Studio.Avalonia.Tree;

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

    // The Output setting of the inspected use. Null hides the Output.
    public static readonly StyledProperty<OutputState?> OutputProperty =
        AvaloniaProperty.Register<PanelComposable, OutputState?>(nameof(Output));

    public OutputState? Output
    {
        get => GetValue(OutputProperty);
        set => SetValue(OutputProperty, value);
    }

    // True on a group or a scene that an entity wears: it shows the "Worn by" section with its resolution.
    public static readonly StyledProperty<bool> IsWornProperty =
        AvaloniaProperty.Register<PanelComposable, bool>(nameof(IsWorn));

    public bool IsWorn
    {
        get => GetValue(IsWornProperty);
        set => SetValue(IsWornProperty, value);
    }

    // The open state of the "Worn by" section.
    public static readonly StyledProperty<bool> WornByIsExpandedProperty =
        AvaloniaProperty.Register<PanelComposable, bool>(nameof(WornByIsExpanded), true);

    public bool WornByIsExpanded
    {
        get => GetValue(WornByIsExpandedProperty);
        set => SetValue(WornByIsExpandedProperty, value);
    }

    public PanelComposable()
    {
        InitializeComponent();
    }
}
