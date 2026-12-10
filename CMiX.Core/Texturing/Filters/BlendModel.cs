// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Filters
{
    public record BlendModel : IControlModel
    {
        public Guid ID { get; set; } = Guid.NewGuid();
        public GenericValueModel<BlendMode> BlendMode { get; set; } = new(Shaders.BlendMode.Normal);
        public GenericValueModel<float> Opacity { get; set; } = new(1.0f);

        public static BlendModel Of(BlendMode mode) => new() { BlendMode = new(mode) };
    }
}
