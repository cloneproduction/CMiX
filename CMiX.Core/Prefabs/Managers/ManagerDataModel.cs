// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.ObjectModel;
using CMiX.Foundation;

namespace CMiX.Core.Prefabs.Managers;

public record ManagerDataModel : IControlModel
{
    public Collection<IControlModel> Items { get; set; } = [];
    public int SelectedIndex { get; set; }
}
