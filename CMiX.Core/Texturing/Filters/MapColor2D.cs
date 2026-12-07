// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Transformation;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Color)]
    public class MapColor2D : TextureFilterBase
    {
        public MapColor2D(PrefabService prefabService,
                          PrefabManager mapTextureSelector,
                          GenericValue<MapColor2DMode> mode,
                          ModulatableVector2 start,
                          ModulatableVector2 end,
                          ModulatableValue<float> soften,
                          Blend blend,
                          Transform2D transform2D,
                          GenericValue<SampleMode> sampleMode,
                          SamplerState samplerState,
                          ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            MapTextureSelector = mapTextureSelector;
            Mode = mode;
            Start = start;
            End = end;
            Bindables = new List<ModulatableValue<float>> { soften, start.X, start.Y, end.X, end.Y };
            RefuseLoops();
        }

        // The color map, Input 2 of the node.
        public PrefabManager MapTextureSelector { get; set; }
        public override IEnumerable<PrefabManager> TextureSelectors => new[] { MapTextureSelector };

        public override Guid CompositionID
        {
            get => base.CompositionID;
            set
            {
                base.CompositionID = value;
                MapTextureSelector.CompositionID = value;
            }
        }

        public GenericValue<MapColor2DMode> Mode { get; set; }
        public ModulatableVector2 Start { get; }
        public ModulatableVector2 End { get; }
        public ModulatableValue<float> Soften => Bindables[0];

        public override IControlModel ToModel()
        {
            var model = new MapColor2DModel
            {
                MapTextureSelector = (PrefabManagerModel)MapTextureSelector.ToModel(),
                Mode = (GenericValueModel<MapColor2DMode>)Mode.ToModel(),
                Start = (ModulatableVector2Model)Start.ToModel(),
                End = (ModulatableVector2Model)End.ToModel(),
                Soften = (ModulatableValueModel<float>)Soften.ToModel()
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (MapColor2DModel)model;
            LoadBaseModel(m);
            Mode.FromModel(m.Mode);
            Start.FromModel(m.Start);
            End.FromModel(m.End);
            Soften.FromModel(m.Soften);

            MapTextureSelector.LoadFrom(m.MapTextureSelector);
        }

        // The selector holds the map that this filter reads, so Dispose releases it.
        public override void Dispose()
        {
            base.Dispose();
            MapTextureSelector.Dispose();
        }
    }
}
