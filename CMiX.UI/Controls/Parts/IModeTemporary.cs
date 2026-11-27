// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.UI.Controls.Parts
{
    // A control in a temporary mode: a value edit, a rename, a key recording, a grab or a drag.
    public interface IModeTemporary
    {
        bool IsInMode { get; }

        void CommitMode();

        void CancelMode();
    }
}
