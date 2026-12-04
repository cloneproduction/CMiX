// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Studio.Avalonia.Views.Dialogs
{
    // The result of a message dialog. Cancel is the first value, so a dialog that closes without an answer gives Cancel.
    public enum DialogMessageResult
    {
        Cancel,
        Ok,
        Save,
        DontSave
    }
}
