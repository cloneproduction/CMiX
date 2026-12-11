// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Core.BaseControls
{
    public partial class Vector3 : ControlBase
    {
        public Vector3(PartFactory parts)
        {
            X = parts.Value<float>();
            Y = parts.Value<float>();
            Z = parts.Value<float>();
        }

        public GenericValue<float> X { get; set; }
        public GenericValue<float> Y { get; set; }
        public GenericValue<float> Z { get; set; }

        [RelayCommand]
        private void ResetAll()
        {
            X.Reset();
            Y.Reset();
            Z.Reset();
        }
    }
}
