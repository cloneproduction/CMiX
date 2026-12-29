// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;

namespace CMiX.UI.Controls.Buttons;

// The name of a column that sorts a list. Direction gives the arrow, and the owner sets it: the button only runs its Command.
// HorizontalContentAlignment is the side of the numbers of the column: Right by default, or Left.
public class ButtonSort : ButtonCaptioned
{
    public static readonly StyledProperty<SortDirection> DirectionProperty =
        AvaloniaProperty.Register<ButtonSort, SortDirection>(nameof(Direction));

    public SortDirection Direction
    {
        get => GetValue(DirectionProperty);
        set => SetValue(DirectionProperty, value);
    }
}
