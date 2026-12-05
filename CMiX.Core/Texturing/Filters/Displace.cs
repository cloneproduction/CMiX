// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Texturing.Sources;
using CMiX.Core.Transformation;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Filters
{
    public class Displace : TextureFilterBase
    {
        public Displace(PrefabService prefabService,
                        PrefabManager textureSelector,
                        ModulatableVector2 offset,
                        ModulatableVector2 offsetScale,
                        Blend blend,
                        Transform2D transform2D,
                        GenericValue<SampleMode> sampleMode,
                        ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, modulators)
        {
            TextureSelector = textureSelector;
            Offset = offset;
            OffsetScale = offsetScale;

            Bindables = new List<ModulatableValue<float>>
            {
                offset.X, offset.Y,
                offsetScale.X, offsetScale.Y
            };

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
        public ModulatableVector2 Offset { get; }
        public ModulatableVector2 OffsetScale { get; }

        public override IControlModel ToModel()
        {
            var model = new DisplaceModel
            {
                TextureSelector = (PrefabManagerModel)TextureSelector.ToModel(),
                Offset = (ModulatableVector2Model)Offset.ToModel(),
                OffsetScale = (ModulatableVector2Model)OffsetScale.ToModel()
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (DisplaceModel)model;
            LoadBaseModel(m);
            Offset.FromModel(m.Offset);
            OffsetScale.FromModel(m.OffsetScale);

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
