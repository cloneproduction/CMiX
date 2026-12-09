// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Specialized;
using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Texturing.Sources;
using CMiX.Core.Transformation;
using CMiX.Shaders;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Filters
{
    public abstract partial class TextureFilterBase : ObservableObject, IPrefab, ITextureFilter, IModulatable, IHasCompositionID, IDisposable
    {
        protected TextureFilterBase(PrefabService prefabService, Blend blend, Transform2D transform2D, GenericValue<SampleMode> sampleMode, SamplerState samplerState, ModulatorHost modulators)
        {
            PrefabService = prefabService;
            Blend = blend;
            Transform2D = transform2D;
            SampleMode = sampleMode;
            SamplerState = samplerState;
            Modulators = modulators;
        }

        public virtual void Dispose()
        {
            Modulators.Dispose();
            foreach (var selector in TextureSelectors)
                selector.Dispose();
        }

        public Guid ID { get; set; } = Guid.NewGuid();

        private Guid _compositionID;
        public Guid CompositionID
        {
            get => _compositionID;
            set
            {
                _compositionID = value;
                ModulatorManager.CompositionID = value;
                foreach (var selector in TextureSelectors)
                    selector.CompositionID = value;
            }
        }

        public PrefabService PrefabService { get; set; }
        public Blend Blend { get; set; }
        public Transform2D Transform2D { get; set; }
        public GenericValue<SampleMode> SampleMode { get; set; }
        public SamplerState SamplerState { get; set; }
        public string PresetName { get; set; }
        public ModulatorHost Modulators { get; }
        public PrefabManager ModulatorManager => Modulators.Manager;

        // The selectors that hold the textures this filter reads.
        public virtual IEnumerable<PrefabManager> TextureSelectors => Enumerable.Empty<PrefabManager>();

        // Every selector refuses a texture that would make this filter read itself.
        protected void RefuseLoops()
        {
            foreach (var selector in TextureSelectors)
                selector.CanAddExistingItem = control => control is not ITextureSource texture || !TextureLoopRules.WouldLoop(this, texture);
        }

        [ObservableProperty]
        private bool isExpanded = true;

        [ObservableProperty]
        private bool blendIsExpanded;

        [ObservableProperty]
        private bool transformIsExpanded;

        public List<ModulatableValue<float>> Bindables { get; set; } = new();

        // The whole numbers a modulator can move, in the order of the shader pins.
        public List<ModulatableValue<int>> BindableIntegers { get; set; } = new();

        // The colors and the switches, in the order of the shader pins. The engine patch reads each enum from its property: its type is the type of the shader pin.
        public List<GenericValue<string>> Colors { get; set; } = new();
        public List<GenericValue<bool>> Switches { get; set; } = new();

        protected void PopulateBaseModel(ITextureFilterModel model)
        {
            model.ID = ID;
            model.PrefabService = (PrefabServiceModel)PrefabService.ToModel();
            model.Blend = (BlendModel)Blend.ToModel();
            model.Transform2D = (Transform2DModel)Transform2D.ToModel();
            model.SampleMode = (GenericValueModel<SampleMode>)SampleMode.ToModel();
            model.SamplerState = (SamplerStateModel)SamplerState.ToModel();
            model.PresetName = PresetName;
            model.ModulatorManager = (PrefabManagerModel)ModulatorManager.ToModel();
        }

        // Loads every part of a new instance. The modulators load before the values, so each value finds its modulator.
        public void FromModel(IControlModel model)
        {
            var m = (ITextureFilterModel)model;
            ID = m.ID;
            PrefabService.FromModel(m.PrefabService);

            // The subclass makes its own bindables after the base constructor runs.
            Modulators.Add(Bindables);
            Modulators.Add(BindableIntegers);
            Modulators.Load(m.ModulatorManager);
            LoadSettings(m);
            foreach (var (selector, selectorModel) in TextureSelectors.Zip(m.TextureSelectors()))
                selector.LoadFrom(selectorModel);
        }

        // Changes the settings and the modulators of a live filter. The ID, the name, the visibility, the solo and the textures stay.
        public void ApplyFrom(IControlModel model)
        {
            var m = (ITextureFilterModel)model;

            // The modulators change first, so the values then point to modulators that exist.
            ModulatorManager.ApplyFrom(m.ModulatorManager);
            LoadSettings(m);
        }

        private void LoadSettings(ITextureFilterModel m)
        {
            Blend.FromModel(m.Blend);
            Transform2D.FromModel(m.Transform2D);
            SampleMode.FromModel(m.SampleMode);
            SamplerState.FromModel(m.SamplerState);
            PresetName = m.PresetName;
            LoadValues(m);
        }

        // Loads the values that only this filter holds.
        protected abstract void LoadValues(ITextureFilterModel model);

        public abstract IControlModel ToModel();
    }
}
