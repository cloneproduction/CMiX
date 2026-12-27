// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;

namespace CMiX.UI.Popups.Frames;

// Holds the dropdown of a toggle: it joins the toggle at the side that PopupAnchoring gives.
// With PopupTip.Shows, or at a place other than UnderButton, TogglePopup sets the position All: the frame floats.
public class DropdownFrame : PopupFrame
{
    protected override Type StyleKeyOverride => typeof(DropdownFrame);
}
