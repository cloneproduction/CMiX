// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using CMiX.Core.Compositing;
using CMiX.UI.KeyHints;
using CMiX.UI.Values;

namespace CMiX.Studio.Avalonia.Views.Compositing;

// The mask, solo and visibility toggles of an item. The DataContext is the item.
public partial class TogglesComposable : UserControl
{
    public static readonly DirectProperty<TogglesComposable, IComposable?> ComposableProperty =
        AvaloniaProperty.RegisterDirect<TogglesComposable, IComposable?>(nameof(Composable), toggles => toggles.Composable);

    // The item that has a mask, or null.
    public IComposable? Composable
    {
        get => composable;
        private set => SetAndRaise(ComposableProperty, ref composable, value);
    }

    // A click switches the toggle. The words are the words of its tooltip.
    public static readonly IReadOnlyList<KeyHint> MaskHints = [new KeyHint(ValueKeyHints.Click, "mask")];

    public static readonly IReadOnlyList<KeyHint> SoloHints = [new KeyHint(ValueKeyHints.Click, "solo")];

    private IComposable? composable;

    public TogglesComposable()
    {
        InitializeComponent();
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        // Only a composition and a layer show the mask toggle. A texture is a composable, but it shows none.
        Composable = DataContext as ComposableBase;
    }
}
