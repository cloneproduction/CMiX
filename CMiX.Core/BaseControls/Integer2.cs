// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Core.BaseControls
{
    public partial class Integer2 : ControlBase
    {
        public Integer2(PartFactory parts)
        {
            X = parts.Value<int>();
            Y = parts.Value<int>();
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
