// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Curves;

namespace CMiX.Core.Texturing.Filters
{
    public record ColorCurvesModel : TextureFilterModel
    {
        public GenericValueModel<Curve> Master { get; set; } = new(Curve.Identity());
        public GenericValueModel<Curve> Red { get; set; } = new(Curve.Identity());
        public GenericValueModel<Curve> Green { get; set; } = new(Curve.Identity());
        public GenericValueModel<Curve> Blue { get; set; } = new(Curve.Identity());
        public GenericValueModel<Curve> Alpha { get; set; } = new(Curve.Identity());
    }
}
