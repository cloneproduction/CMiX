// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Input;

namespace CMiX.UI.Drag
{
    // The cursor of a drag that moves a popup by its title, as a window moves.
    public static class DragCursorMoveWindow
    {
        public const StandardCursorType Type = StandardCursorType.SizeAll;

        public static Cursor Create() => new(Type);
    }
}
