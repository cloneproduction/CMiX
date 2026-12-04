// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Studio.Avalonia.Views.Dialogs
{
    // One button of a message dialog. Enter runs the default button. Escape runs the cancel button.
    public sealed record DialogMessageButton(string Caption, DialogMessageResult Result, bool IsDefault = false, bool IsCancel = false);
}
