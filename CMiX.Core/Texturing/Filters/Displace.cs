// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs.Managers;
using CMiX.Shaders;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Distortion)]
    public partial class Displace : TextureFilterBase
    {
        public Displace(PartFactory parts) : base(parts)
        {
            TextureSelector = parts.Make<PrefabManager>();
            MapSpace = parts.Value<TextureSpace>().Labeled(nameof(MapSpace));
            MapRead = parts.Value<Read>().Labeled(nameof(MapRead));
            Mode = parts.Value<DisplaceMode>().Labeled(nameof(Mode));
            Neutral = parts.Modulatable<float>().Labeled(nameof(Neutral));
            Amount = parts.Modulatable<float>().Labeled(nameof(Amount));
            Angle = parts.Modulatable<float>().Labeled(nameof(Angle));
            Step = parts.Modulatable<float>().Labeled(nameof(Step));
            Chromatic = parts.Modulatable<float>().Labeled(nameof(Chromatic));

            // The order of the shader pins.
            Bindables = new() { Neutral, Amount, Angle, Step, Chromatic };

            RefuseLoops();
        }

        public PrefabManager TextureSelector { get; set; }
        public override IEnumerable<PrefabManager> TextureSelectors => new[] { TextureSelector };

        public GenericValue<TextureSpace> MapSpace { get; set; }
        public GenericValue<Read> MapRead { get; set; }
        public GenericValue<DisplaceMode> Mode { get; set; }
        public ModulatableValue<float> Neutral { get; }
        public ModulatableValue<float> Amount { get; }
        public ModulatableValue<float> Angle { get; }
        public ModulatableValue<float> Step { get; }
        public ModulatableValue<float> Chromatic { get; }

        [ObservableProperty]
        private bool mapIsExpanded;
    }
}
