// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;

namespace CMiX.Studio.Avalonia.Views.Shell.Settings;

// Takes the height that the other parts of a page leave. It asks only for its MinHeight, so a page is never as long as the list in it.
public class PanelRoomLeft : Decorator
{
    protected override Size MeasureOverride(Size availableSize)
    {
        var wanted = base.MeasureOverride(availableSize);
        return new Size(wanted.Width, 0);
    }
}
