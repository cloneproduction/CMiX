// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Input;
using CMiX.UI.Drag;

namespace CMiX.Studio.Avalonia.Views.Tree.Input.Drag
{
    // The cursor of the entries and the note under them during a drag of the tree.
    internal sealed class TreeDragScreen
    {
        private readonly Cursor moveCursor = DragCursorMove.Create();
        private readonly ScrollViewer scroller;
        private readonly TextBlock note;
        private Cursor? cursorBefore;

        public TreeDragScreen(ScrollViewer scroller, TextBlock note)
        {
            this.scroller = scroller;
            this.note = note;
        }

        public void ShowMoveCursor()
        {
            cursorBefore = scroller.Cursor;
            scroller.Cursor = moveCursor;
        }

        public void RestoreCursor()
        {
            scroller.Cursor = cursorBefore;
            cursorBefore = null;
        }

        public void ShowNote(string? text)
        {
            note.Text = text;
            note.IsVisible = text is not null;
        }
    }
}
