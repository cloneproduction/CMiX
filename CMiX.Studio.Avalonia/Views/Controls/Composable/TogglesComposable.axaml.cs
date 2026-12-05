// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using CMiX.Core.Compositing;
using CMiX.Core.Texturing;

namespace CMiX.Studio.Avalonia.Views.Controls.Composable
{
    // The filters, solo, mask and visibility toggles of an item. The DataContext is the item.
    public partial class TogglesComposable : UserControl
    {
        public static readonly DirectProperty<TogglesComposable, IComposable?> ComposableProperty =
            AvaloniaProperty.RegisterDirect<TogglesComposable, IComposable?>(nameof(Composable), toggles => toggles.Composable);

        public static readonly DirectProperty<TogglesComposable, ITextureModifiable?> TextureModifiableProperty =
            AvaloniaProperty.RegisterDirect<TogglesComposable, ITextureModifiable?>(nameof(TextureModifiable), toggles => toggles.TextureModifiable);

        private IComposable? composable;
        private ITextureModifiable? textureModifiable;

        public TogglesComposable()
        {
            InitializeComponent();
        }

        // The item that has a mask, or null.
        public IComposable? Composable
        {
            get => composable;
            private set => SetAndRaise(ComposableProperty, ref composable, value);
        }

        // The item that has filters, or null.
        public ITextureModifiable? TextureModifiable
        {
            get => textureModifiable;
            private set => SetAndRaise(TextureModifiableProperty, ref textureModifiable, value);
        }

        protected override void OnDataContextChanged(EventArgs e)
        {
            base.OnDataContextChanged(e);
            Composable = DataContext as IComposable;
            TextureModifiable = DataContext as ITextureModifiable;
        }
    }
}
