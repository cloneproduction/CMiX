// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;

namespace CMiX.Core.Modulation.Modulators
{
    // The four bands of one FFT track, each mapped into its own range.
    public class FFTModulator : ModulatorBase
    {
        public FFTModulator(PartFactory parts)
        {
            TrackIndex = parts.Value<int>();
            BassRange = parts.Make<FloatRange>();
            LowerMidRange = parts.Make<FloatRange>();
            HigherMidRange = parts.Make<FloatRange>();
            HighRange = parts.Make<FloatRange>();
        }

        public override IReadOnlyList<IModulatorOutput> Outputs { get; } = new IModulatorOutput[]
        {
            new ModulatorOutput<float>("Bass"),
            new ModulatorOutput<float>("LowerMid"),
            new ModulatorOutput<float>("HigherMid"),
            new ModulatorOutput<float>("High"),
        };

        public GenericValue<int> TrackIndex { get; set; }
        public FloatRange BassRange { get; set; }
        public FloatRange LowerMidRange { get; set; }
        public FloatRange HigherMidRange { get; set; }
        public FloatRange HighRange { get; set; }
    }
}
