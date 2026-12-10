// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CommunityToolkit.Mvvm.Input;

namespace CMiX.Core.BaseControls
{
    public partial class Vector2 : ControlBase
    {
        public Vector2(GenericValue<float> x, GenericValue<float> y)
        {
            X = x;
            Y = y;
        }

        public GenericValue<float> X { get; set; }
        public GenericValue<float> Y { get; set; }

        [RelayCommand]
        private void ResetAll()
        {
            X.Reset();
            Y.Reset();
        }
    }
}
