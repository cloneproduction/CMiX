// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Materials
{
    public partial class MaterialSettings : ControlBase
    {
        public MaterialSettings(PartFactory parts)
        {
            Pipeline = parts.Value<PipelineType>();
            CullMode = parts.Value<CullModeType>();
            Transparency = parts.Value<TransparencyType>();
            Metalness = parts.Value<float>();
            Roughness = parts.Value<float>();
            Specularity = parts.Value<float>();
            Glossiness = parts.Value<float>();
            Alpha = parts.Value<float>();
            IsShadowCaster = parts.Value<bool>();
            BaseColor = parts.Value<string>();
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
