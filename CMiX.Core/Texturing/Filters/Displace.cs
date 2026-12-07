// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Texturing.Sources;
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

            TextureSelector.CanAddExistingItem = control => control is not ITextureSource texture || !WouldLoop(texture);
        }

        // True when the texture, or a texture that it displaces with, has this filter. Taking it would
        // make the filter displace with itself.
        public bool WouldLoop(ITextureSource texture) => Reaches(texture, new HashSet<ITextureSource>());

        private bool Reaches(ITextureSource texture, HashSet<ITextureSource> visited)
        {
            if (!visited.Add(texture))
                return false;

            var filters = texture.TextureModifierManager?.ManagerData.Items.OfType<Displace>();
            if (filters == null)
                return false;

            foreach (var filter in filters)
            {
                if (ReferenceEquals(filter, this))
                    return true;

                if (filter.TextureSelector.ManagerData.Items.OfType<ITextureSource>().Any(source => Reaches(source, visited)))
                    return true;
            }

            return false;
        }

        public PrefabManager TextureSelector { get; set; }

        public override Guid CompositionID
        {
            get => base.CompositionID;
            set
            {
                base.CompositionID = value;
                TextureSelector.CompositionID = value;
            }
        }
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

        public override IControlModel ToModel()
        {
            var model = new DisplaceModel
            {
                TextureSelector = (PrefabManagerModel)TextureSelector.ToModel(),
                MapSpace = (GenericValueModel<TextureSpace>)MapSpace.ToModel(),
                MapRead = (GenericValueModel<Read>)MapRead.ToModel(),
                Mode = (GenericValueModel<DisplaceMode>)Mode.ToModel(),
                Neutral = (ModulatableValueModel<float>)Neutral.ToModel(),
                Amount = (ModulatableValueModel<float>)Amount.ToModel(),
                Angle = (ModulatableValueModel<float>)Angle.ToModel(),
                Step = (ModulatableValueModel<float>)Step.ToModel(),
                Chromatic = (ModulatableValueModel<float>)Chromatic.ToModel()
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (DisplaceModel)model;
            LoadBaseModel(m);
            MapSpace.FromModel(m.MapSpace);
            MapRead.FromModel(m.MapRead);
            Mode.FromModel(m.Mode);
            Neutral.FromModel(m.Neutral);
            Amount.FromModel(m.Amount);
            Angle.FromModel(m.Angle);
            Step.FromModel(m.Step);
            Chromatic.FromModel(m.Chromatic);

            TextureSelector.LoadFrom(m.TextureSelector);
        }

        // The selector holds the texture that this filter displaces with, so Dispose releases it.
        public override void Dispose()
        {
            base.Dispose();
            TextureSelector.Dispose();
        }
    }
}
