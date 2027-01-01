// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using CMiX.Core.Colors;
using CMiX.Foundation.BaseControls;
using CMiX.Studio.Avalonia.Shell.Editing;
using CMiX.UI.Controls.ColorRamp;

namespace CMiX.Studio.Avalonia.Views.Colors;

// Edits a ramp value with an EditorRamp. The sync of the value lives while the control is in the visual tree.
public partial class EditorRampValue : UserControl
{
    public EditorRampValue()
    {
        InitializeComponent();
        editor.DataContext = null;
        _ = new EditSyncLifetime<Ramp, RampEdit, RampEditSync>(this, ValueProperty, value => new RampEditSync(value), Show, Hide);
    }

    public static readonly StyledProperty<GenericValue<Ramp>?> ValueProperty =
        AvaloniaProperty.Register<EditorRampValue, GenericValue<Ramp>?>(nameof(Value));
    public GenericValue<Ramp>? Value
    {
        get => GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public static readonly StyledProperty<string> CaptionProperty =
        AvaloniaProperty.Register<EditorRampValue, string>(nameof(Caption), string.Empty);
    public string Caption
    {
        get => GetValue(CaptionProperty);
        set => SetValue(CaptionProperty, value);
    }

    private void Show(RampEditSync sync) => editor.DataContext = sync;

    private void Hide(RampEditSync sync) => editor.DataContext = null;
}
