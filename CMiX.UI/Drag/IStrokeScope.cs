// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;

namespace CMiX.UI.Drag
{
    // The scope of one toggle stroke. Dispose keeps the changes of the stroke. Revert undoes them.
    public interface IStrokeScope : IDisposable
    {
        void Revert();
    }
}
