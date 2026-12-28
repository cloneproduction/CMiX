// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;

namespace CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;

// One list under the drawn keyboard: the title in English and the scopes below it.
public sealed record ShortcutColumn(string Title, IReadOnlyList<ShortcutScope> Scopes);
