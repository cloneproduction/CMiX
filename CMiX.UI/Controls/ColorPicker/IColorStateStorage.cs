// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.UI.Controls.ColorPicker
{
    // Holds the color state that an ObservableColor reads and writes.
    public interface IColorStateStorage
    {
        ColorState ColorState { get; set; }
    }
}
