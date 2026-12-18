// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.UI.Values
{
    // The kind of value of a DragValue or a SliderCMiX that picks its key hints.
    // An integer has no fine drag and no fine wheel step. A value that is not editable takes no click to type.
    public enum ValueKeyHintKind
    {
        Decimal,
        Integer,
        DecimalNotEditable,
    }
}
