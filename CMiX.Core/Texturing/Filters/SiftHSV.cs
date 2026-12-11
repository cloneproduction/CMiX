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
    [FilterCategory(FilterCategory.Color)]
    public partial class SiftHSV : TextureFilterBase
    {
        public SiftHSV(PartFactory parts) : base(parts)
        {
            MatchTextureSelector = parts.Make<PrefabManager>();
            OtherTextureSelector = parts.Make<PrefabManager>();
            KeyColor = parts.Value<string>().Labeled(nameof(KeyColor));
            HueRange = parts.Modulatable<float>().Labeled(nameof(HueRange));
            SaturationRange = parts.Modulatable<float>().Labeled(nameof(SaturationRange));
            ValueRange = parts.Modulatable<float>().Labeled(nameof(ValueRange));
            MatchColor = parts.Value<string>().Labeled(nameof(MatchColor));
            OtherColor = parts.Value<string>().Labeled(nameof(OtherColor));
            MatchSpace = parts.Value<TextureSpace>().Labeled(nameof(MatchSpace));
            OtherSpace = parts.Value<TextureSpace>().Labeled(nameof(OtherSpace));
            MatchAmount = parts.Modulatable<float>().Labeled(nameof(MatchAmount));
            OtherAmount = parts.Modulatable<float>().Labeled(nameof(OtherAmount));

            // The order of the shader pins.
            Bindables = new() { HueRange, SaturationRange, ValueRange, MatchAmount, OtherAmount };
            Colors = new() { KeyColor, MatchColor, OtherColor };

            RefuseLoops();
        }

        // The texture of the matching pixels, Input 2 of the node.
        public PrefabManager MatchTextureSelector { get; set; }

        // The texture of the other pixels, Input 3 of the node.
        public PrefabManager OtherTextureSelector { get; set; }
        public override IEnumerable<PrefabManager> TextureSelectors => new[] { MatchTextureSelector, OtherTextureSelector };

        public GenericValue<string> KeyColor { get; set; }
        public GenericValue<string> MatchColor { get; set; }
        public GenericValue<string> OtherColor { get; set; }
        public GenericValue<TextureSpace> MatchSpace { get; set; }
        public GenericValue<TextureSpace> OtherSpace { get; set; }
        public ModulatableValue<float> HueRange { get; }
        public ModulatableValue<float> SaturationRange { get; }
        public ModulatableValue<float> ValueRange { get; }
        public ModulatableValue<float> MatchAmount { get; }
        public ModulatableValue<float> OtherAmount { get; }

        [ObservableProperty]
        private bool replaceIsExpanded;
    }
}
