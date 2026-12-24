// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.ComponentModel;

namespace CMiX.Shaders;

// The film curve of Lomograph. The order matches the switch of CMiXLomograph_TextureFX.sdsl.
public enum LomographKind
{
    Shape1,
    Shape2,
    Shape3,
    Shape4,
    Shape5,
    [Description("E-6 in C-41")]
    E6C41,
    [Description("Black & White")]
    BlackWhite,
    Sepia
}
