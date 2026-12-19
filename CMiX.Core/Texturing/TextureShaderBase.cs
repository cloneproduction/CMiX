// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Presets;
using CMiX.Core.Transformation;
using CMiX.Foundation;
using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Factories;
using CMiX.Foundation.Persistence;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing;

// The shared base of a filter and a shader source: the pins of one shader and their modulators.
public abstract partial class TextureShaderBase : Item, IModulatable, IDisposable
{
    protected TextureShaderBase(PartFactory parts)
    {
        Transform2D = parts.Make<Transform2D>();
        PresetName = parts.Value<string>();
        Modulators = parts.MakeModulators();
    }

    public virtual void Dispose()
    {
        Modulators.Dispose();
    }

    public Transform2D Transform2D { get; set; }

    // The name of the preset that the shader was applied from. Null when there is none.
    public GenericValue<string> PresetName { get; }

    public ModulatorHost Modulators { get; }
    public PrefabManager ModulatorManager => Modulators.Manager;

    [ObservableProperty]
    private bool isExpanded = true;

    [ObservableProperty]
    private bool transformIsExpanded;

    public List<ModulatableValue<float>> Bindables { get; set; } = [];

    // The whole numbers a modulator can move, in the order of the shader pins.
    public List<ModulatableValue<int>> BindableIntegers { get; set; } = [];

    // The colors and the switches, in the order of the shader pins. The engine patch reads each enum from its property: its type is the type of the shader pin.
    public List<GenericValue<string>> Colors { get; set; } = [];
    public List<GenericValue<bool>> Switches { get; set; } = [];

    public override void FromModel(IControlModel model)
    {
        // The subclass makes its own bindables after the base constructor runs.
        Modulators.Add(Bindables);
        Modulators.Add(BindableIntegers);
        Modulators.AddOutsidePins(Transform2D.Modulatables);
        base.FromModel(model);
    }

    // Changes the settings of a live shader. The ID, the lists and the parts of PresetRules.KeptByPreset stay.
    // The model comes from ControlCloner.CloneForLive, so each value keeps its modulator assignment.
    public void ApplyFrom(IControlModel model) => ModelMapper.LoadPartsExcept(this, model, PresetRules.KeptByPreset);
}
