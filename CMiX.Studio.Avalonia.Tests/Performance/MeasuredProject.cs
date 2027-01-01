// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Entities;
using CMiX.Core.Modulation;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Persistence;
using CMiX.Core.Presets;
using CMiX.Core.Rendering.Cameras;
using CMiX.Core.Rendering.Lights;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using CMiX.Foundation.Undo;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;

namespace CMiX.Studio.Avalonia.Tests.Performance;

// A fake project of a fixed size for the measures. Each build gives the same items and the same values, with new IDs.
internal sealed class MeasuredProject
{
    private MeasuredProject(string name, int compositions, int layersPerComposition)
    {
        Name = name;
        Compositions = compositions;
        LayersPerComposition = layersPerComposition;
    }

    public static MeasuredProject Small { get; } = new("small", 1, 5);
    public static MeasuredProject Medium { get; } = new("medium", 2, 25);
    public static MeasuredProject Large { get; } = new("large", 4, 50);

    // Only to open and to save.
    public static MeasuredProject VeryLarge { get; } = new("very large", 4, 125);

    public string Name { get; }
    public int Compositions { get; }
    public int LayersPerComposition { get; }
    public int Layers => Compositions * LayersPerComposition;

    // Adds the items to the empty project of the provider. The undo history is empty after it.
    public void AddTo(IServiceProvider provider)
    {
        var project = provider.GetRequiredService<Project>();
        var presets = provider.GetRequiredService<PresetApplier>();

        for (var i = 0; i < Compositions; i++)
            project.CompositionManager.Edits.AddItem(typeof(Composition), item => AddLayers((Composition)item, presets));

        provider.GetRequiredService<UndoManager>().Clear();
    }

    // Builds the project, writes it to the folder and gives the path of the file.
    public string Save(string folder)
    {
        var provider = TestServiceProviderFactory.Create();
        AddTo(provider);

        var path = Path.Combine(folder, Name + ".cmix");
        ProjectSerializer.Save((ProjectModel)provider.GetRequiredService<Project>().ToModel(), path);
        return path;
    }

    private void AddLayers(Composition composition, PresetApplier presets)
    {
        for (var i = 0; i < LayersPerComposition; i++)
            composition.LayerManager.Edits.AddItem(typeof(Layer), item => Fill((Layer)item, presets));
    }

    private static void Fill(Layer layer, PresetApplier presets)
    {
        layer.ModelEntityManager.Edits.AddItem(typeof(Entity), item => ((Entity)item).Texture.DiffuseTexture.TextureManager.Edits.AddItem(typeof(CheckerBoard)));
        layer.ModelEntityManager.Edits.AddItem(typeof(Entity));
        layer.CameraManager.Edits.AddItem(typeof(Camera));
        layer.LightManager.Edits.AddItem(typeof(LightEntity));
        layer.TextureModifierManager.Edits.AddItem(typeof(Blur), item => ChangePreset((Blur)item, presets));
        layer.TextureModifierManager.Edits.AddItem(typeof(Wave), item => AddModulators((Wave)item));
        layer.TextureModifierManager.Edits.AddItem(typeof(Mosaic));
    }

    private static void ChangePreset(Blur blur, PresetApplier presets)
    {
        presets.ApplyPreset(blur, BlurPresets.All().Single(preset => preset.Name == "Mips"));
        blur.Radius.Value = 42f;
    }

    private static void AddModulators(Wave wave)
    {
        wave.ModulatorManager.Edits.AddItem(typeof(LFOModulator), item => Drive(wave.Angle, (IModulator)item));
        wave.ModulatorManager.Edits.AddItem(typeof(RandomModulator), item => Drive(wave.Noise, (IModulator)item));
    }

    private static void Drive(IModulatorBindable value, IModulator modulator) =>
        value.SetModulatorCommand.Execute(new ModulatorOutputSelection(modulator, modulator.Outputs.First(value.CanBind)));
}
