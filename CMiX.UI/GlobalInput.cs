// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.UI.KeyHints;
using CMiX.UI.Modes;
using CMiX.UI.Popups.Input;

namespace CMiX.UI
{
    // The input rules of CMiX.UI that act on every window of the process. An application calls Install once, when it starts.
    public static class GlobalInput
    {
        public static void Install()
        {
            // A press outside the open popups only closes them (see OutsideClick).
            OutsideClick.Install();
            // A press, a drag to an entry of the popup and the release pick the entry (see PopupPressDrag).
            PopupPressDrag.Install();
            // A drag of the title of a menu under the cursor moves the menu (see PopupMove).
            PopupMove.Install();
            // A TextBox with the focus ends the typing on a press (see CancelOnRightClick).
            CancelOnRightClick.InstallForEveryTextBox();
            // The footer of a window shows the hints of the control under the pointer (see KeyHintPointer).
            KeyHintPointer.Start();
        }
    }
}
