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
    public partial class SetAlpha : TextureFilterBase
    {
        public SetAlpha(PartFactory parts) : base(parts)
        {
            TextureSelector = parts.Make<PrefabManager>();
            AlphaFromSpace = parts.Value<TextureSpace>().Labeled(nameof(AlphaFromSpace));
            Read = parts.Value<Read>().Labeled(nameof(Read));
            Invert = parts.Modulatable<float>().Labeled(nameof(Invert));
            Opacity = parts.Modulatable<float>().Labeled(nameof(Opacity));
            AlphaBlend = parts.Value<AlphaBlend>().Labeled(nameof(AlphaBlend));
            Premultiply = parts.Modulatable<float>().Labeled(nameof(Premultiply));

            // The order of the shader pins.
            Bindables = new() { Invert, Opacity, Premultiply };

            RefuseLoops();
        }

        // The texture the alpha is read from, Input 2 of the node.
        public PrefabManager TextureSelector { get; set; }
        public override IEnumerable<PrefabManager> TextureSelectors => new[] { TextureSelector };

        public GenericValue<TextureSpace> AlphaFromSpace { get; set; }
        public GenericValue<Read> Read { get; set; }
        public ModulatableValue<float> Invert { get; }
        public ModulatableValue<float> Opacity { get; }
        public GenericValue<AlphaBlend> AlphaBlend { get; set; }
        public ModulatableValue<float> Premultiply { get; }

        [ObservableProperty]
        private bool alphaFromIsExpanded;
    }
}
