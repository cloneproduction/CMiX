// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.Json;
using System.Text.RegularExpressions;
using Avalonia.Headless.XUnit;
using CMiX.Core.Compositing;
using CMiX.Core.Entities;
using CMiX.Core.Modulation;
using CMiX.Core.Persistence;
using CMiX.Core.Presets;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing.Filters;
using CMiX.Foundation.Undo;
using CMiX.Studio.Avalonia.Presets;
using CMiX.Studio.Avalonia.Shell.Persistence;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Performance;

public class MeasuredProjectTests : IDisposable
{
    private readonly TempFolder folder = TempFolder.Create("measuredproject");

    public void Dispose() => folder.Dispose();

    private static IServiceProvider Build(MeasuredProject measured)
    {
        var provider = TestServiceProviderFactory.Create();
        measured.AddTo(provider);
        return provider;
    }

    private static IServiceProvider Open(string path)
    {
        var provider = TestServiceProviderFactory.Create();
        provider.GetRequiredService<ProjectSession>().LoadProject(ProjectSerializer.Load(path));
        return provider;
    }

    private static Project ProjectOf(IServiceProvider provider) => provider.GetRequiredService<Project>();

    private static string FingerprintOf(IServiceProvider provider) => ProjectStateHash.ComputeWithoutSelection(ProjectOf(provider));

    private static void AssertHasTheNumbers(IServiceProvider provider, int compositions, int layers)
    {
        var stacks = ProjectOf(provider).CompositionManager.ManagerData.Items.Cast<Composition>()
            .Select(composition => composition.LayerManager.ManagerData.Items.Cast<Layer>().ToList()).ToList();

        Assert.Equal(compositions, stacks.Count);
        Assert.All(stacks, stack => Assert.Equal(layers / compositions, stack.Count));
        Assert.All(stacks.SelectMany(stack => stack), layer => AssertIsFull(layer, provider));
    }

    private static void AssertIsFull(Layer layer, IServiceProvider provider)
    {
        var entities = layer.ModelEntityManager.ManagerData.Items.Cast<Entity>().ToList();
        var filters = layer.TextureModifierManager.ManagerData.Items.Cast<TextureFilterBase>().ToList();

        Assert.Equal(2, entities.Count);
        Assert.Equal(1, entities.Sum(entity => entity.Texture.DiffuseTexture.TextureManager.ManagerData.Items.Count));
        Assert.Single(layer.CameraManager.ManagerData.Items);
        Assert.Single(layer.LightManager.ManagerData.Items);
        Assert.Equal(3, filters.Count);
        Assert.Equal(2, filters.Sum(filter => filter.ModulatorManager.ManagerData.Items.Count));
        Assert.Equal(2, filters.Sum(DrivingModulators));
        Assert.Equal(1, filters.Count(filter => HasAChangedPreset(filter, provider)));
    }

    // The modulators of the filter that drive one of its values.
    private static int DrivingModulators(TextureFilterBase filter) =>
        filter.Bindables.Where(value => value.IsModulated).Select(value => value.BoundModulator).Distinct().Count();

    // As the preset selector of the filter shows it, with the asterisk.
    private static bool HasAChangedPreset(TextureFilterBase filter, IServiceProvider provider)
    {
        using var preset = new ShaderPreset(filter, provider.GetRequiredService<PresetApplier>(),
            provider.GetRequiredService<UndoManager>(), provider.GetRequiredService<PresetRepository>());
        return preset.CurrentPreset is not null && preset.IsModified;
    }

    [AvaloniaFact]
    public void AddTo_TheSmallProject_HasTheNumbersOfThePlan()
    {
        AssertHasTheNumbers(Build(MeasuredProject.Small), compositions: 1, layers: 5);
    }

    [AvaloniaFact]
    public void AddTo_TheMediumProject_HasTheNumbersOfThePlan()
    {
        AssertHasTheNumbers(Build(MeasuredProject.Medium), compositions: 2, layers: 50);
    }

    [AvaloniaFact]
    public void Layers_OfTheLargeProjects_AreTheNumbersOfThePlan()
    {
        Assert.Equal(4, MeasuredProject.Large.Compositions);
        Assert.Equal(200, MeasuredProject.Large.Layers);
        Assert.Equal(4, MeasuredProject.VeryLarge.Compositions);
        Assert.Equal(500, MeasuredProject.VeryLarge.Layers);
    }

    [AvaloniaFact]
    public void AddTo_TheSmallProject_LeavesNoUndoStep()
    {
        Assert.False(Build(MeasuredProject.Small).GetRequiredService<UndoManager>().CanUndo);
    }

    [AvaloniaFact]
    public void AddTo_TwoProviders_GivesTheSameProjectWithOtherIds()
    {
        static string TextOf(IServiceProvider provider) => JsonSerializer.Serialize((ProjectModel)ProjectOf(provider).ToModel(), ProjectSerializer.Options);
        static string WithNoIds(string text) => Regex.Replace(text, "[0-9a-f]{8}(-[0-9a-f]{4}){3}-[0-9a-f]{12}", "id");

        var first = TextOf(Build(MeasuredProject.Small));
        var second = TextOf(Build(MeasuredProject.Small));

        Assert.NotEqual(first, second);
        Assert.Equal(WithNoIds(first), WithNoIds(second));
    }

    [AvaloniaFact]
    public void AddTo_TheMediumProjectSavedAndOpened_GivesTheSameFingerprint()
    {
        var built = Build(MeasuredProject.Medium);
        var path = folder.PathOf("built.cmix");
        ProjectSerializer.Save((ProjectModel)ProjectOf(built).ToModel(), path);

        Assert.Equal(FingerprintOf(built), FingerprintOf(Open(path)));
    }

    [AvaloniaFact]
    public void Save_TheMediumProject_WritesAFileThatOpensWithTheNumbersOfThePlan()
    {
        var path = MeasuredProject.Medium.Save(folder.Path);

        Assert.Equal(folder.PathOf("medium.cmix"), path);
        AssertHasTheNumbers(Open(path), compositions: 2, layers: 50);
    }
}
