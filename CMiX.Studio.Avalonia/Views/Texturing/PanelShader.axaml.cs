// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;

namespace CMiX.Studio.Avalonia.Views.Texturing
{
    // The panel of a shader: the preset, the content, the Transform and the modulators. A panel based on it fills the slots.
    public partial class PanelShader : ContentControl
    {
        // False on a shader whose own values are its transform.
        public static readonly StyledProperty<bool> ShowsTransformProperty =
            AvaloniaProperty.Register<PanelShader, bool>(nameof(ShowsTransform), true);

        public bool ShowsTransform
        {
            get => GetValue(ShowsTransformProperty);
            set => SetValue(ShowsTransformProperty, value);
        }

        // The sections between the content and the Transform.
        public static readonly StyledProperty<object?> SectionsBeforeTransformProperty =
            AvaloniaProperty.Register<PanelShader, object?>(nameof(SectionsBeforeTransform));

        public object? SectionsBeforeTransform
        {
            get => GetValue(SectionsBeforeTransformProperty);
            set => SetValue(SectionsBeforeTransformProperty, value);
        }

        // The parts in the Transform, after the Transform2D.
        public static readonly StyledProperty<object?> TransformExtrasProperty =
            AvaloniaProperty.Register<PanelShader, object?>(nameof(TransformExtras));

        public object? TransformExtras
        {
            get => GetValue(TransformExtrasProperty);
            set => SetValue(TransformExtrasProperty, value);
        }

        // The sections between the Transform and the modulators.
        public static readonly StyledProperty<object?> SectionsAfterTransformProperty =
            AvaloniaProperty.Register<PanelShader, object?>(nameof(SectionsAfterTransform));

        public object? SectionsAfterTransform
        {
            get => GetValue(SectionsAfterTransformProperty);
            set => SetValue(SectionsAfterTransformProperty, value);
        }

        public PanelShader()
        {
            InitializeComponent();
        }
    }
}
