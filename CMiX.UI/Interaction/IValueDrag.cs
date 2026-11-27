// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;

namespace CMiX.UI.Interaction
{
    // The handle of a value drag. Dispose ends the drag and keeps the value. Cancel puts back the value of the start.
    public interface IValueDrag : IDisposable
    {
        void Cancel();
    }
}
