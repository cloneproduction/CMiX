// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Prefabs;

namespace CMiX.Core.Prefabs;

public abstract record ItemModel : IItemModel
{
    public Guid ID { get; set; } = Guid.NewGuid();
    public GenericValueModel<string> Name { get; set; } = new(string.Empty);
    public GenericValueModel<bool> Hidden { get; set; } = new(false);
    public GenericValueModel<bool> Solo { get; set; } = new(false);
}
