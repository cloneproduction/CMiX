// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;

namespace CMiX.UI.KeyHints
{
    // What a KeyHintStrip shows: the name of the control and its hints. An empty title shows no name.
    public sealed record KeyHintContent(string Title, IReadOnlyList<KeyHint> Hints);
}
