// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CommunityToolkit.Mvvm.Input;

namespace CMiX.Core.BaseControls
{
    public partial class Integer2 : ControlBase
    {
        public Integer2(GenericValue<int> x,
                        GenericValue<int> y)
        {
            X = x;
            Y = y;
        }

        public GenericValue<int> X { get; set; }
        public GenericValue<int> Y { get; set; }

        [RelayCommand]
        private void ResetAll()
        {
            X.Reset();
            Y.Reset();
        }
    }
}
