// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using CMiX.UI.Controls.Number;
using CMiX.UI.Controls.Parts;

namespace CMiX.UI.Controls.Vectors;

public partial class EditorInteger2 : UserControlCaptioned
{
    public EditorInteger2()
    {
        InitializeComponent();
    }

    // The lowest value of X and of Y.
    public static readonly StyledProperty<double> MinimumProperty =
        DragValue.MinimumProperty.AddOwner<EditorInteger2>();
    public double Minimum
    {
        get => GetValue(MinimumProperty);
        set => SetValue(MinimumProperty, value);
    }
}
