// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;

namespace CMiX.UI.Values;

// The data that an Editor control shows and changes.
public interface IEditorData
{
    event EventHandler? Changed;
}
