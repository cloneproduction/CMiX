// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;

namespace CMiX.Core.Materials
{
    public record MaterialModel : IControlModel
    {
        public Guid ID { get; set; } = Guid.NewGuid();
        public MaterialSettingsModel MaterialSettings { get; set; } = new();
    }
}
