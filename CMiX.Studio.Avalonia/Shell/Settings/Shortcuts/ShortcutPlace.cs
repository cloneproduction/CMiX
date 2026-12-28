// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;

namespace CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;

// A part of the Studio where the user presses a key, for example the project tree. The name is in English.
// The columns hold the scopes that work in this place. The global scopes are the last column.
public sealed record ShortcutPlace(string Name, IReadOnlyList<ShortcutColumn> Columns);
