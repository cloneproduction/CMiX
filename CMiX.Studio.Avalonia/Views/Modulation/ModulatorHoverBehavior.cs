// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Xaml.Interactivity;
using CMiX.Core.Modulation.Modulators;
using CMiX.UI.Controls.Collection;

namespace CMiX.Studio.Avalonia.Views.Modulation;

// Tells the modulator of a Card while the pointer is over the panel.
// A Card with another model, such as a modifier, is left alone.
public class ModulatorHoverBehavior : Behavior<Card>
{
    // The card can have another item, or none, when the hover ends.
    private IModulator? hovered;

    protected override void OnAttached()
    {
        base.OnAttached();
        AssociatedObject!.PropertyChanged += OnPropertyChanged;
    }

    protected override void OnDetaching()
    {
        AssociatedObject!.PropertyChanged -= OnPropertyChanged;
        EndHover();
        base.OnDetaching();
    }

    private void OnPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property != Card.IsHoveredProperty)
            return;

        EndHover();
        hovered = AssociatedObject!.IsHovered ? AssociatedObject.DataContext as IModulator : null;
        if (hovered is not null)
            hovered.IsHovered = true;
    }

    private void EndHover()
    {
        if (hovered is not null)
            hovered.IsHovered = false;
        hovered = null;
    }
}
