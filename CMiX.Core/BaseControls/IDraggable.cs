// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.BaseControls
{
    // A value that a slider drags. The handle ends the drag.
    public interface IDraggable
    {
        IValueDrag BeginDrag();
    }
}
