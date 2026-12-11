// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls.Primitives;

namespace CMiX.Studio.Avalonia.Views.Texturing
{
    public partial class PanelFilter : HeaderedContentControl
    {
        // False on a filter whose own values are its transform.
        public static readonly StyledProperty<bool> ShowsTransformProperty =
            AvaloniaProperty.Register<PanelFilter, bool>(nameof(ShowsTransform), true);

        public bool ShowsTransform
        {
            get => GetValue(ShowsTransformProperty);
            set => SetValue(ShowsTransformProperty, value);
        }

        public PanelFilter()
        {
            InitializeComponent();
        }
    }
}
