// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Studio.Avalonia.Views.Modulation;

namespace CMiX.Studio.Avalonia.Views.Texturing.Sources;

// The Seed of a texture source, with the range of the hash of the shaders.
public class DragValueSeed : DragValueModulatable
{
    public DragValueSeed()
    {
        Minimum = 0;
        Maximum = 65535;
    }
}
