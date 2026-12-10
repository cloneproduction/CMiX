// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Materials
{
    public partial class MaterialSettings : ControlBase
    {
        public MaterialSettings(GenericValue<PipelineType> pipeline,
                                GenericValue<CullModeType> cullMode,
                                GenericValue<TransparencyType> transparency,
                                GenericValue<float> metalness,
                                GenericValue<float> roughness,
                                GenericValue<float> specularity,
                                GenericValue<float> glossiness,
                                GenericValue<float> alpha,
                                GenericValue<bool> isShadowCaster,
                                GenericValue<string> baseColor)
        {
            Pipeline = pipeline;
            CullMode = cullMode;
            Transparency = transparency;
            Metalness = metalness;
            Roughness = roughness;
            Specularity = specularity;
            Glossiness = glossiness;
            Alpha = alpha;
            IsShadowCaster = isShadowCaster;
            BaseColor = baseColor;
        }

        public GenericValue<string> BaseColor { get; set; }
        public GenericValue<PipelineType> Pipeline { get; set; }
        public GenericValue<TransparencyType> Transparency { get; set; }
        public GenericValue<CullModeType> CullMode { get; set; }
        public GenericValue<float> Metalness { get; set; }
        public GenericValue<float> Roughness { get; set; }
        public GenericValue<float> Specularity { get; set; }
        public GenericValue<float> Glossiness { get; set; }
        public GenericValue<float> Alpha { get; set; }
        public GenericValue<bool> IsShadowCaster { get; set; }

        [ObservableProperty]
        private bool isExpanded = true;
    }
}
