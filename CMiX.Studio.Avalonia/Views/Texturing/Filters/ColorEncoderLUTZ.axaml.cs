// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.ComponentModel;
using System.IO;
using Avalonia;
using Avalonia.Threading;
using CMiX.Studio.Avalonia.Views.Texturing;
using CMiX.Studio.Avalonia.Views.Windows;
using LutFilter = CMiX.Core.Texturing.Filters.ColorEncoderLUTZ;

namespace CMiX.Studio.Avalonia.Views
{
    // Sends a new error of the .cube file to the footer while the panel is in the visual tree.
    public partial class ColorEncoderLUTZ : PanelFilter
    {
        private LutFilter? filter;

        public ColorEncoderLUTZ()
        {
            InitializeComponent();
        }

        protected override void OnDataContextChanged(EventArgs e)
        {
            base.OnDataContextChanged(e);
            Watch();
        }

        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            Watch();
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnDetachedFromVisualTree(e);
            Release();
        }

        private void Watch()
        {
            Release();
            if (VisualRoot == null)
                return;

            filter = DataContext as LutFilter;
            if (filter != null)
                filter.PropertyChanged += OnFilterChanged;
        }

        private void Release()
        {
            if (filter != null)
                filter.PropertyChanged -= OnFilterChanged;
            filter = null;
        }

        private void OnFilterChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(LutFilter.LutError) || sender is not LutFilter changed)
                return;

            var error = changed.LutError;
            if (string.IsNullOrEmpty(error))
                return;

            var file = Path.GetFileName(changed.LutFile.FilePath.Value);
            Dispatcher.UIThread.Post(() => WindowContext.Of(this)?.Notices.Error($"LUT: {file}: {error}"));
        }
    }
}
