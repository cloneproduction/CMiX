// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using CMiX.Core.BaseControls;
using CMiX.Core.Colors;
using CMiX.Studio.Avalonia.ViewModels.Texturing;

namespace CMiX.Studio.Avalonia.Views.Controls
{
    // Edits a ramp value with an EditorRamp. The ramp view model lives while the control is in the visual tree.
    public partial class EditorRampValue : UserControl
    {
        private RampViewModel? rampViewModel;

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

            rampViewModel = new RampViewModel(value);
            editor.DataContext = rampViewModel;
        }

        private void Release()
        {
            editor.DataContext = null;
            rampViewModel?.Dispose();
            rampViewModel = null;
        }
    }
}
