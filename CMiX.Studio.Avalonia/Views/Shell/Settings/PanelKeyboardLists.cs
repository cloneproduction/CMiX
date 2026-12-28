// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;

namespace CMiX.Studio.Avalonia.Views.Shell.Settings;

// The keyboard, the first child, above the lists, the second child. The keyboard gets the height that it wants up to a limit,
// and the lists get the rest. So the lists have room in a low window, where the keyboard becomes smaller.
public class PanelKeyboardLists : Panel
{
    private const double LimitOfTheKeyboard = 0.6;

    public static readonly StyledProperty<double> SpacingProperty =
        AvaloniaProperty.Register<PanelKeyboardLists, double>(nameof(Spacing));

    public double Spacing
    {
        get => GetValue(SpacingProperty);
        set => SetValue(SpacingProperty, value);
    }

    static PanelKeyboardLists()
    {
        AffectsMeasure<PanelKeyboardLists>(SpacingProperty);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var keyboard = Children[0];
        var lists = Children[1];
        keyboard.Measure(availableSize.WithHeight(availableSize.Height * LimitOfTheKeyboard));
        lists.Measure(availableSize.WithHeight(Math.Max(0, availableSize.Height - keyboard.DesiredSize.Height - Spacing)));
        return new Size(Math.Max(keyboard.DesiredSize.Width, lists.DesiredSize.Width), keyboard.DesiredSize.Height + Spacing + lists.DesiredSize.Height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var height = Children[0].DesiredSize.Height;
        Children[0].Arrange(new Rect(0, 0, finalSize.Width, height));
        Children[1].Arrange(new Rect(0, height + Spacing, finalSize.Width, Math.Max(0, finalSize.Height - height - Spacing)));
        return finalSize;
    }
}
