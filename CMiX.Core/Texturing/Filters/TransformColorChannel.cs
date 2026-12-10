// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Transformation;
using CMiX.Shaders;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Color)]
    public partial class TransformColorChannel : TextureFilterBase
    {
        public TransformColorChannel(PrefabService prefabService,
                                     GenericValue<ColorSpace> space,
                                     Transform2D transform0,
                                     Transform2D transform1,
                                     Transform2D transform2,
                                     Transform2D transform3,
                                     Blend blend,
                                     Transform2D transform2D,
                                     GenericValue<SampleMode> sampleMode,
                                     SamplerState samplerState,
                                     ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            Space = space;
            Transform0 = transform0;
            Transform1 = transform1;
            Transform2 = transform2;
            Transform3 = transform3;
            Space.Labeled(nameof(Space));
        }

        public GenericValue<ColorSpace> Space { get; set; }

        // Each transform moves the read of one component of Space. Transform3 moves the alpha, or the black in CMYK.
        public Transform2D Transform0 { get; set; }
        public Transform2D Transform1 { get; set; }
        public Transform2D Transform2 { get; set; }
        public Transform2D Transform3 { get; set; }

        [ObservableProperty]
        private bool transform0IsExpanded;

        [ObservableProperty]
        private bool transform1IsExpanded;

        [ObservableProperty]
        private bool transform2IsExpanded;

        [ObservableProperty]
        private bool transform3IsExpanded;
    }
}
