// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using CMiX.Core.Modulation;

namespace CMiX.Studio.Avalonia.Views.Modulation;

public partial class VectorModulatable : UserControlLimitedModulatable
{
    public VectorModulatable()
    {
        InitializeComponent();
    }

    // The parts of the vector, also before the first layout makes their rows.
    public IEnumerable<IModulatorBindable> Parts => listParts.ItemsSource?.OfType<IModulatorBindable>() ?? [];
}
