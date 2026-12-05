// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using CMiX.Core.BaseControls;
using CMiX.Core.Colors;
using CMiX.Studio.Avalonia.Adapters;

namespace CMiX.Studio.Avalonia.Views.Controls.Texture
{
    // Edits a ramp value with an EditorRamp. The ramp view model lives while the control is in the visual tree.
    public partial class EditorRampValue : UserControl
    {
        private RampEditSync? rampEditSync;

        public EditorRampValue()
        {
            InitializeComponent();
        }

        public static readonly StyledProperty<string> CaptionProperty =
            AvaloniaProperty.Register<EditorRampValue, string>(nameof(Caption), string.Empty);
        public string Caption
        {
            get => GetValue(CaptionProperty);
            set => SetValue(CaptionProperty, value);
        }

        protected override void OnDataContextChanged(EventArgs e)
        {
            base.OnDataContextChanged(e);
            Rebuild();
        }

        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            Rebuild();
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnDetachedFromVisualTree(e);
            Release();
        }

        private void Rebuild()
        {
            Release();
            if (VisualRoot == null || DataContext is not GenericValue<Ramp> value)
                return;

            rampEditSync = new RampEditSync(value);
            editor.DataContext = rampEditSync;
        }

        private void Release()
        {
            editor.DataContext = null;
            rampEditSync?.Dispose();
            rampEditSync = null;
        }
    }
}
