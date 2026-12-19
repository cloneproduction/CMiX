// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Studio.Avalonia.Shell.Editing;

// Gives the drag of a Core value to a value editor of CMiX.UI.
internal sealed class ValueDragOfEditor : CMiX.UI.Values.IValueDrag
{
    private readonly CMiX.Foundation.BaseControls.IValueDrag _drag;

    public ValueDragOfEditor(CMiX.Foundation.BaseControls.IValueDrag drag) => _drag = drag;

    public void Dispose() => _drag.Dispose();

    public void Cancel() => _drag.Cancel();
}
