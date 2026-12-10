// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CommunityToolkit.Mvvm.Input;

namespace CMiX.Core.BaseControls
{
    public partial class Vector3 : ControlBase
    {
        public Vector3(GenericValue<float> x,
                       GenericValue<float> y,
                       GenericValue<float> z)
        {
            X = x;
            Y = y;
            Z = z;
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
