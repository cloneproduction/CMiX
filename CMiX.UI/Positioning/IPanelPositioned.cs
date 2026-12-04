// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.UI.Positioning
{
    // A panel that gives its children their positions: StackPanelPositioned, DockPanelPositioned and UniformGridPositioned.
    internal interface IPanelPositioned
    {
        void UpdateChildPositions();
    }
}
