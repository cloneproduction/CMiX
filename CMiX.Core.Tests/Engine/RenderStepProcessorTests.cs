// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Engine;
using CMiX.Core.Prefabs;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing.Filters;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests.Engine;

public class RenderStepProcessorTests
{
    private readonly RenderStepProcessor processor;
    private readonly Project project;

    public RenderStepProcessorTests()
    {
        var provider = TestServiceProviderFactory.Create();
        processor = provider.GetRequiredService<RenderStepProcessor>();
        project = provider.GetRequiredService<Project>();
    }

    private Composition AddComposition(int layerCount)
    {
        project.CompositionManager.AddItem(typeof(Composition));
        var composition = (Composition)project.CompositionManager.ManagerData.SelectedItem;
        for (var i = 0; i < layerCount; i++)
            composition.LayerManager.AddItem(typeof(Layer));

        return composition;
    }

    private static List<IPrefab> Layers(Composition composition) => composition.LayerManager.ManagerData.Items.Cast<IPrefab>().ToList();

    private static void AssertStep(RenderStep step, RenderStepKind kind, Guid itemId, int target, int source)
    {
        Assert.Equal(kind, step.Kind);
        Assert.Equal(itemId, step.ItemId);
        Assert.Equal(target, step.Target);
        Assert.Equal(source, step.Source);
    }

    [Fact]
    public void GetSteps_TwoScenesInAGroup_BlendsThemBackFirst()
    {
        var composition = AddComposition(2);
        var front = Layers(composition)[0];
        var back = Layers(composition)[1];

        var steps = processor.GetSteps(1);

        Assert.Equal(3, steps.Count);
        AssertStep(steps[0], RenderStepKind.Scene, back.ID, 0, -1);
        AssertStep(steps[1], RenderStepKind.Scene, front.ID, 1, -1);
        AssertStep(steps[2], RenderStepKind.Blend, composition.ID, 2, -1);
        Assert.Equal([back.ID, front.ID], steps[2].ItemIds);
        Assert.Equal([0, 1], steps[2].Targets);
        Assert.Equal(3, processor.TargetCount);
    }

    [Fact]
    public void GetSteps_AGroupWithFilters_RunsThemAfterTheBlend()
    {
        var composition = AddComposition(1);
        composition.TextureModifierManager.AddItem(typeof(Blur));
        composition.TextureModifierManager.AddItem(typeof(Mosaic));
        var filters = composition.TextureModifierManager.ManagerData.Items.Select(filter => filter.ID).ToList();

        var steps = processor.GetSteps(1);

        Assert.Equal(3, steps.Count);
        AssertStep(steps[1], RenderStepKind.Blend, composition.ID, 1, -1);
        AssertStep(steps[2], RenderStepKind.Filter, composition.ID, 2, 1);
        Assert.Equal(filters, steps[2].ItemIds);
        Assert.Equal([new RenderOutputPicture(composition.ID, 2, 1)], processor.OutputPictures);
    }

    [Fact]
    public void GetSteps_AHiddenScene_LeavesTheListAndComesBack()
    {
        var composition = AddComposition(2);
        var hidden = Layers(composition)[0];
        var shown = Layers(composition)[1];

        hidden.Hidden.Value = true;
        Assert.Equal([shown.ID], processor.GetSteps(1)[^1].ItemIds);

        hidden.Hidden.Value = false;
        Assert.Equal([shown.ID, hidden.ID], processor.GetSteps(1)[^1].ItemIds);
    }

    [Fact]
    public void GetSteps_ASoloOnAScene_ListsOnlyTheSoloedScene()
    {
        var composition = AddComposition(3);
        var soloed = Layers(composition)[1];

        soloed.Solo.Value = true;
        var steps = processor.GetSteps(1);

        Assert.Equal(2, steps.Count);
        AssertStep(steps[0], RenderStepKind.Scene, soloed.ID, 0, -1);
        Assert.Equal([soloed.ID], steps[1].ItemIds);
    }

    [Fact]
    public void Outputs_TwoGroupsOnTwoOutputs_ListsBoth()
    {
        var first = AddComposition(1);
        var second = AddComposition(1);
        second.SelectedOutput.Value = 2;

        Assert.Equal([1, 2], processor.Outputs);
        Assert.Equal(first.ID, processor.GetSteps(1)[^1].ItemId);
        Assert.Equal(second.ID, processor.GetSteps(2)[^1].ItemId);
        Assert.Equal(4, processor.TargetCount);
    }

    [Fact]
    public void OutputPictures_TwoGroups_AreBackFirst()
    {
        var front = AddComposition(1);
        var back = AddComposition(1);

        Assert.Equal([back.ID, front.ID], processor.OutputPictures.Select(picture => picture.ItemId));
    }

    [Fact]
    public void GetSteps_AHiddenGroup_GivesNoStepOfItsItems()
    {
        var composition = AddComposition(2);

        composition.Hidden.Value = true;
        Assert.Empty(processor.GetSteps(1));
        Assert.Empty(processor.OutputPictures);
        Assert.Empty(processor.Outputs);

        composition.Hidden.Value = false;
        Assert.Equal(3, processor.GetSteps(1).Count);
        Assert.Equal([composition.ID], processor.OutputPictures.Select(picture => picture.ItemId));
    }
}
