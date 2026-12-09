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

        // The members that are not bindable, in the order of the shader pins: the enums, the colors and the switches. The engine patch reads them as lists.
        public List<IIntegerPin> Integers { get; set; } = new();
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

        protected void LoadBaseModel(ITextureFilterModel model)
        {
            ID = model.ID;
            PrefabService.FromModel(model.PrefabService);
            Blend.FromModel(model.Blend);
            Transform2D.FromModel(model.Transform2D);
            SampleMode.FromModel(model.SampleMode);
            SamplerState.FromModel(model.SamplerState);
            PresetName = model.PresetName;

            // The subclass makes its own bindables after the base constructor runs.
            Modulators.Add(Bindables);
            Modulators.Add(BindableIntegers);
            Modulators.Load(model.ModulatorManager);
        }

        public abstract IControlModel ToModel();
        public abstract void FromModel(IControlModel model);
    }
}
