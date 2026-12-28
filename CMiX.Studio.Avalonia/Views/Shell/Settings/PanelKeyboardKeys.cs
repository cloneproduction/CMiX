// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;

namespace CMiX.Studio.Avalonia.Views.Shell.Settings;

// Puts each key of a keyboard at its place. X and Units are in units of one letter key with its gap. The first row is low.
public class PanelKeyboardKeys : Panel
{
    public static readonly StyledProperty<double> KeySizeProperty =
        AvaloniaProperty.Register<PanelKeyboardKeys, double>(nameof(KeySize));

    public double KeySize
    {
        get => GetValue(KeySizeProperty);
        set => SetValue(KeySizeProperty, value);
    }

    // The height of the function keys, which are the first row.
    public static readonly StyledProperty<double> FirstRowHeightProperty =
        AvaloniaProperty.Register<PanelKeyboardKeys, double>(nameof(FirstRowHeight));

    public double FirstRowHeight
    {
        get => GetValue(FirstRowHeightProperty);
        set => SetValue(FirstRowHeightProperty, value);
    }

    // The gap between two keys.
    public static readonly StyledProperty<double> SpacingProperty =
        AvaloniaProperty.Register<PanelKeyboardKeys, double>(nameof(Spacing));

    public double Spacing
    {
        get => GetValue(SpacingProperty);
        set => SetValue(SpacingProperty, value);
    }

    public static readonly AttachedProperty<double> XProperty =
        AvaloniaProperty.RegisterAttached<PanelKeyboardKeys, Control, double>("X");

    public static double GetX(Control key) => key.GetValue(XProperty);
    public static void SetX(Control key, double value) => key.SetValue(XProperty, value);

    public static readonly AttachedProperty<int> RowProperty =
        AvaloniaProperty.RegisterAttached<PanelKeyboardKeys, Control, int>("Row");

    public static int GetRow(Control key) => key.GetValue(RowProperty);
    public static void SetRow(Control key, int value) => key.SetValue(RowProperty, value);

    public static readonly AttachedProperty<double> UnitsProperty =
        AvaloniaProperty.RegisterAttached<PanelKeyboardKeys, Control, double>("Units", 1);

    public static double GetUnits(Control key) => key.GetValue(UnitsProperty);
    public static void SetUnits(Control key, double value) => key.SetValue(UnitsProperty, value);

    // The height of a key in rows.
    public static readonly AttachedProperty<int> RowsProperty =
        AvaloniaProperty.RegisterAttached<PanelKeyboardKeys, Control, int>("Rows", 1);

    public static int GetRows(Control key) => key.GetValue(RowsProperty);
    public static void SetRows(Control key, int value) => key.SetValue(RowsProperty, value);

    static PanelKeyboardKeys()
    {
        AffectsMeasure<PanelKeyboardKeys>(KeySizeProperty, FirstRowHeightProperty, SpacingProperty);
        AffectsParentMeasure<PanelKeyboardKeys>(XProperty, RowProperty, UnitsProperty, RowsProperty);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        double width = 0;
        double height = 0;
        foreach (var key in Children)
        {
            var place = PlaceOf(key);
            key.Measure(place.Size);
            width = Math.Max(width, place.Right);
            height = Math.Max(height, place.Bottom);
        }

        return new Size(width, height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        foreach (var key in Children)
            key.Arrange(PlaceOf(key));

        return finalSize;
    }

    private Rect PlaceOf(Control key)
    {
        var unit = KeySize + Spacing;
        var left = GetX(key) * unit;
        var width = GetUnits(key) * unit - Spacing;
        var row = GetRow(key);
        if (row == 0)
            return new Rect(left, 0, width, FirstRowHeight);

        return new Rect(left, FirstRowHeight + Spacing + (row - 1) * unit, width, GetRows(key) * unit - Spacing);
    }
}
