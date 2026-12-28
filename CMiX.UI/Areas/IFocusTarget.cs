// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;

namespace CMiX.UI.Areas;

// A part of a panel that knows its current item, as the tree and a list of cards.
public interface IFocusTarget
{
    // The control that gets the keys. The last control had the focus before, null when it is gone. Null when the part is empty.
    Control? FocusTarget(Control? last);
}
