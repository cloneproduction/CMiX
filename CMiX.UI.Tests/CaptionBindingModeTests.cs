// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Headless.XUnit;
using CMiX.UI.Controls.Buttons;
using CMiX.UI.Controls.Number;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Controls.Toggles;
using Xunit;

namespace CMiX.UI.Tests;

// A caption shows a label. A binding of a Caption with no Mode never changes that label.
public class CaptionBindingModeTests
{
    private static void AssertTheSourceStays(Control control, StyledProperty<string> caption)
    {
        var source = new Control { Tag = "Speed" };
        control.Bind(caption, new Binding(nameof(Control.Tag)) { Source = source });
        Assert.Equal("Speed", control.GetValue(caption));

        control.SetCurrentValue(caption, "Other");

        Assert.Equal("Other", control.GetValue(caption));
        Assert.Equal("Speed", source.Tag);
    }

    [AvaloniaFact]
    public void Caption_ChangedOnADragValue_DoesNotWriteTheSource() =>
        AssertTheSourceStays(new DragValue(), DragValue.CaptionProperty);

    [AvaloniaFact]
    public void Caption_ChangedOnAButton_DoesNotWriteTheSource() =>
        AssertTheSourceStays(new ButtonCaptioned(), ButtonCaptioned.CaptionProperty);

    [AvaloniaFact]
    public void Caption_ChangedOnAToggleButton_DoesNotWriteTheSource() =>
        AssertTheSourceStays(new ToggleButtonCaptioned(), ToggleButtonCaptioned.CaptionProperty);

    [AvaloniaFact]
    public void Caption_ChangedOnAUserControl_DoesNotWriteTheSource() =>
        AssertTheSourceStays(new UserControlCaptioned(), UserControlCaptioned.CaptionProperty);
}
