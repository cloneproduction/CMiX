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
    [FilterCategory(FilterCategory.Stylize)]
    public partial class Ascii : TextureFilterBase
    {
        public Ascii(PartFactory parts) : base(parts)
        {
            TextureSelector = parts.Make<PrefabManager>();
            GlyphCount = parts.Modulatable<int>().Labeled(nameof(GlyphCount));
            Size = parts.Modulatable<float>().Labeled(nameof(Size));
            Read = parts.Value<Read>().Labeled(nameof(Read));
            Response = parts.Modulatable<float>().Labeled(nameof(Response));
            Colorize = parts.Modulatable<float>().Labeled(nameof(Colorize));
            Outside = parts.Value<string>().Labeled(nameof(Outside));
            Invert = parts.Modulatable<float>().Labeled(nameof(Invert));

            // The order of the shader pins.
            Bindables = new() { Size, Response, Colorize, Invert };
            BindableIntegers = new() { GlyphCount };
            Colors = new() { Outside };

            RefuseLoops();
        }

        // The glyph atlas, Input 2 of the node. The engine binds Filters/charset_8x12.png when the selector is empty.
        public PrefabManager TextureSelector { get; set; }
        public override IEnumerable<PrefabManager> TextureSelectors => new[] { TextureSelector };

        public ModulatableValue<int> GlyphCount { get; set; }
        public ModulatableValue<float> Size { get; }
        public GenericValue<Read> Read { get; set; }
        public ModulatableValue<float> Response { get; }
        public ModulatableValue<float> Colorize { get; }
        public GenericValue<string> Outside { get; set; }
        public ModulatableValue<float> Invert { get; }

        [ObservableProperty]
        private bool glyphsIsExpanded;
    }
}
