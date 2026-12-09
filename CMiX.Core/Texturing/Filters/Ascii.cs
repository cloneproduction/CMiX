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
    [FilterCategory(FilterCategory.Stylize)]
    public partial class Ascii : TextureFilterBase
    {
        public Ascii(PrefabService prefabService,
                     PrefabManager textureSelector,
                     ModulatableValue<int> glyphCount,
                     ModulatableValue<float> size,
                     GenericValue<Read> read,
                     ModulatableValue<float> response,
                     ModulatableValue<float> colorize,
                     GenericValue<string> outside,
                     ModulatableValue<float> invert,
                     Blend blend,
                     Transform2D transform2D,
                     GenericValue<SampleMode> sampleMode,
                     SamplerState samplerState,
                     ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            TextureSelector = textureSelector;
            GlyphCount = glyphCount;
            Read = read;
            Outside = outside;
            Bindables = new List<ModulatableValue<float>> { size, response, colorize, invert };
            BindableIntegers = new() { GlyphCount };
            Integers = new() { new EnumPin<Read>(Read.Labeled(nameof(Read))) };
            Colors = new() { Outside.Labeled(nameof(Outside)) };
            RefuseLoops();
            GlyphCount.Labeled(nameof(GlyphCount));
            Size.Labeled(nameof(Size));
            Response.Labeled(nameof(Response));
            Colorize.Labeled(nameof(Colorize));
            Invert.Labeled(nameof(Invert));
        }

        // The glyph atlas, Input 2 of the node. The engine binds Filters/charset_8x12.png when the selector is empty.
        public PrefabManager TextureSelector { get; set; }
        public override IEnumerable<PrefabManager> TextureSelectors => new[] { TextureSelector };

        public ModulatableValue<int> GlyphCount { get; set; }
        public ModulatableValue<float> Size => Bindables[0];
        public GenericValue<Read> Read { get; set; }
        public ModulatableValue<float> Response => Bindables[1];
        public ModulatableValue<float> Colorize => Bindables[2];
        public GenericValue<string> Outside { get; set; }
        public ModulatableValue<float> Invert => Bindables[3];

        [ObservableProperty]
        private bool glyphsIsExpanded;

        public override IControlModel ToModel()
        {
            var model = new AsciiModel
            {
                TextureSelector = (PrefabManagerModel)TextureSelector.ToModel(),
                GlyphCount = (ModulatableValueModel<int>)GlyphCount.ToModel(),
                Size = (ModulatableValueModel<float>)Size.ToModel(),
                Read = (GenericValueModel<Read>)Read.ToModel(),
                Response = (ModulatableValueModel<float>)Response.ToModel(),
                Colorize = (ModulatableValueModel<float>)Colorize.ToModel(),
                Outside = (GenericValueModel<string>)Outside.ToModel(),
                Invert = (ModulatableValueModel<float>)Invert.ToModel()
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (AsciiModel)model;
            LoadBaseModel(m);
            GlyphCount.FromModel(m.GlyphCount);
            Size.FromModel(m.Size);
            Read.FromModel(m.Read);
            Response.FromModel(m.Response);
            Colorize.FromModel(m.Colorize);
            Outside.FromModel(m.Outside);
            Invert.FromModel(m.Invert);

            TextureSelector.LoadFrom(m.TextureSelector);
        }
    }
}
