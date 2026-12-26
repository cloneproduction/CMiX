// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Studio.Avalonia.Views.Modulation;

namespace CMiX.Studio.Avalonia.Views.Texturing.Sources;

// The Octaves of a texture source, with the highest count that the views allow.
public class DragValueOctaves : DragValueIntegerModulatable
{
    public DragValueOctaves()
    {
        Maximum = 8;
    }
}
