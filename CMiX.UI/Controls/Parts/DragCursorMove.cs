// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Input;

namespace CMiX.UI.Controls.Parts
{
    // The cursor of a drag that moves an item: a card or a row of the tree.
    public static class DragCursorMove
    {
        public const StandardCursorType Type = StandardCursorType.DragMove;

        public static Cursor Create() => new(Type);
    }
}
