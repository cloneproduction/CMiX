// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.UI.KeyHints
{
    // How a HintHold answers for the footer of the window.
    public enum HoldKind
    {
        // A pointer inside the owner gives the hints under it. A pointer outside gives the hints of the owner.
        Scope,

        // The owner takes every left press, so it gives its hints everywhere.
        TakesClick,

        // The owner is the content of an open popup. A pointer inside gives the hints under it. A pointer outside gives no hints.
        Popup,
    }
}
