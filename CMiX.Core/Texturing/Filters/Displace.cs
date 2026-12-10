// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Transformation;
using CMiX.Shaders;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Distortion)]
    public partial class Displace : TextureFilterBase
    {
        public Displace(PrefabService prefabService,
                        PrefabManager textureSelector,
                        GenericValue<TextureSpace> mapSpace,
                        GenericValue<Read> mapRead,
                        GenericValue<DisplaceMode> mode,
                        ModulatableValue<float> neutral,
                        ModulatableValue<float> amount,
                        ModulatableValue<float> angle,
                        ModulatableValue<float> step,
                        ModulatableValue<float> chromatic,
                        Blend blend,
                        Transform2D transform2D,
                        GenericValue<SampleMode> sampleMode,
                        SamplerState samplerState,
                        ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            TextureSelector = textureSelector;
            MapSpace = mapSpace;
            MapRead = mapRead;
            Mode = mode;
            Bindables = new List<ModulatableValue<float>> { neutral, amount, angle, step, chromatic };
            MapSpace.Labeled(nameof(MapSpace));
            MapRead.Labeled(nameof(MapRead));
            Mode.Labeled(nameof(Mode));
            RefuseLoops();
            Neutral.Labeled(nameof(Neutral));
            Amount.Labeled(nameof(Amount));
            Angle.Labeled(nameof(Angle));
            Step.Labeled(nameof(Step));
            Chromatic.Labeled(nameof(Chromatic));
        }

        public PrefabManager TextureSelector { get; set; }
        public override IEnumerable<PrefabManager> TextureSelectors => new[] { TextureSelector };

        public GenericValue<TextureSpace> MapSpace { get; set; }
        public GenericValue<Read> MapRead { get; set; }
        public GenericValue<DisplaceMode> Mode { get; set; }
        public ModulatableValue<float> Neutral => Bindables[0];
        public ModulatableValue<float> Amount => Bindables[1];
        public ModulatableValue<float> Angle => Bindables[2];
        public ModulatableValue<float> Step => Bindables[3];
        public ModulatableValue<float> Chromatic => Bindables[4];

        [ObservableProperty]
        private bool mapIsExpanded;
    }
}
