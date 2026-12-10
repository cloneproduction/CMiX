// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Prefabs;

namespace CMiX.Core.Compositing
{
    public record ColorModel() : GenericValueModel<string>("#FFFFFFFF"), IPrefabModel
    {
        public Guid ID { get; init; } = Guid.NewGuid();
        public GenericValueModel<string> Name { get; init; } = new(string.Empty);
        public GenericValueModel<bool> Hidden { get; init; } = new(false);
        public GenericValueModel<bool> Solo { get; init; } = new(false);
    }
}
