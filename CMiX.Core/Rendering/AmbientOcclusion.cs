// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Rendering
{
    public partial class AmbientOcclusion : ControlBase
    {
        public AmbientOcclusion(PartFactory parts)
        {
            IsEnabled = parts.Value<bool>();
            Samples = parts.Value<int>();
            ProjectionScale = parts.Value<float>();
            Intensity = parts.Value<float>();
            SampleBias = parts.Value<float>();
            SampleRadius = parts.Value<float>();
            BlurCount = parts.Value<int>();
            BlurRadius = parts.Value<float>();
            EdgeSharpness = parts.Value<float>();
        }

        public GenericValue<bool> IsEnabled { get; set; }
        public GenericValue<int> Samples { get; set; }
        public GenericValue<float> ProjectionScale { get; set; }
        public GenericValue<float> Intensity { get; set; }
        public GenericValue<float> SampleBias { get; set; }
        public GenericValue<float> SampleRadius { get; set; }
        public GenericValue<int> BlurCount { get; set; }
        public GenericValue<float> BlurRadius { get; set; }
        public GenericValue<float> EdgeSharpness { get; set; }

        [ObservableProperty]
        private bool isExpanded = true;
    }
}
