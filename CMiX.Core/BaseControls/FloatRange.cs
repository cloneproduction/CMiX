// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CommunityToolkit.Mvvm.Input;

namespace CMiX.Core.BaseControls
{
    public partial class FloatRange : ControlBase
    {
        public FloatRange(GenericValue<float> minimum,
                          GenericValue<float> maximum)
        {
            Minimum = minimum;
            Maximum = maximum;
        }

        public GenericValue<float> Minimum { get; set; }
        public GenericValue<float> Maximum { get; set; }

        [RelayCommand]
        private void ResetAll()
        {
            Minimum.Reset();
            Maximum.Reset();
        }
    }
}
