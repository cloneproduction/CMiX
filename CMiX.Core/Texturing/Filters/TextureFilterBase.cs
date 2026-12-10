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
    public abstract partial class TextureFilterBase : ControlBase, IPrefab, ITextureFilter, IModulatable, IHasCompositionID, IDisposable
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

        [ObservableProperty]
        private string presetName;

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

        public override void FromModel(IControlModel model)
        {
            // The subclass makes its own bindables after the base constructor runs.
            Modulators.Add(Bindables);
            Modulators.Add(BindableIntegers);
            base.FromModel(model);
        }

        // Changes the settings of a live filter. The ID, the name, the visibility, the solo, the modulators and the textures stay.
        // The model comes from ControlCloner.CloneForLive, so each value keeps its modulator assignment.
        public virtual void ApplyFrom(IControlModel model) => ModelMapper.LoadSettings(this, model);
    }
}
