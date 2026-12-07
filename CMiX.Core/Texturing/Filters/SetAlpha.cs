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
    [FilterCategory(FilterCategory.Color)]
    public partial class SetAlpha : TextureFilterBase
    {
        public SetAlpha(PrefabService prefabService,
                        PrefabManager textureSelector,
                        GenericValue<TextureSpace> alphaFromSpace,
                        GenericValue<Read> read,
                        ModulatableValue<float> invert,
                        ModulatableValue<float> opacity,
                        GenericValue<AlphaBlend> alphaBlend,
                        ModulatableValue<float> premultiply,
                        Blend blend,
                        Transform2D transform2D,
                        GenericValue<SampleMode> sampleMode,
                        SamplerState samplerState,
                        ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            TextureSelector = textureSelector;
            AlphaFromSpace = alphaFromSpace;
            Read = read;
            AlphaBlend = alphaBlend;
            Bindables = new List<ModulatableValue<float>> { invert, opacity, premultiply };
            RefuseLoops();
        }

        // The texture the alpha is read from, Input 2 of the node.
        public PrefabManager TextureSelector { get; set; }
        public override IEnumerable<PrefabManager> TextureSelectors => new[] { TextureSelector };

        public override Guid CompositionID
        {
            get => base.CompositionID;
            set
            {
                base.CompositionID = value;
                TextureSelector.CompositionID = value;
            }
        }
        public GenericValue<TextureSpace> AlphaFromSpace { get; set; }
        public GenericValue<Read> Read { get; set; }
        public ModulatableValue<float> Invert => Bindables[0];
        public ModulatableValue<float> Opacity => Bindables[1];
        public GenericValue<AlphaBlend> AlphaBlend { get; set; }
        public ModulatableValue<float> Premultiply => Bindables[2];

        [ObservableProperty]
        private bool alphaFromIsExpanded;

        public override IControlModel ToModel()
        {
            var model = new SetAlphaModel
            {
                TextureSelector = (PrefabManagerModel)TextureSelector.ToModel(),
                AlphaFromSpace = (GenericValueModel<TextureSpace>)AlphaFromSpace.ToModel(),
                Read = (GenericValueModel<Read>)Read.ToModel(),
                Invert = (ModulatableValueModel<float>)Invert.ToModel(),
                Opacity = (ModulatableValueModel<float>)Opacity.ToModel(),
                AlphaBlend = (GenericValueModel<AlphaBlend>)AlphaBlend.ToModel(),
                Premultiply = (ModulatableValueModel<float>)Premultiply.ToModel()
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (SetAlphaModel)model;
            LoadBaseModel(m);
            AlphaFromSpace.FromModel(m.AlphaFromSpace);
            Read.FromModel(m.Read);
            Invert.FromModel(m.Invert);
            Opacity.FromModel(m.Opacity);
            AlphaBlend.FromModel(m.AlphaBlend);
            Premultiply.FromModel(m.Premultiply);

            TextureSelector.LoadFrom(m.TextureSelector);
        }

        // The selector holds the texture that this filter reads the alpha from, so Dispose releases it.
        public override void Dispose()
        {
            base.Dispose();
            TextureSelector.Dispose();
        }
    }
}
