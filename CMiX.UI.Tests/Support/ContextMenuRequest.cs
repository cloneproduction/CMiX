// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Threading;

namespace CMiX.UI.Tests.Support
{
    internal static class ContextMenuRequest
    {
        // Raises a context request on the control, as a right click does, and gives the menu that it opened.
        public static ContextMenu? Open(Control control)
        {
            control.RaiseEvent(new ContextRequestedEventArgs { Source = control });
            Dispatcher.UIThread.RunJobs();
            return control.ContextMenu;
        }
    }
}
