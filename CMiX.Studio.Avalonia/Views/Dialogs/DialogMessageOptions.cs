// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;

namespace CMiX.Studio.Avalonia.Views.Dialogs
{
    // What a message dialog shows.
    public sealed record DialogMessageOptions(string Text, string IconKey, IReadOnlyList<DialogMessageButton> Buttons);
}
