// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.Json;
using CMiX.Core.Compositing;
using CMiX.Core.Entities;
using CMiX.Core.Persistence;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Visibility;
using CMiX.Core.Rendering;
using CMiX.Core.Rendering.RenderSteps;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using CMiX.Shaders;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests.Rendering.RenderSteps;

public class RenderStepProcessorTests
{
    private readonly RenderStepProcessor processor;
    private readonly Project project;
    private readonly VisibleItemsProcessor visibleItems;
    private readonly ControlRepository repository;

    public RenderStepProcessorTests()
    {
        var provider = TestServiceProviderFactory.Create();
        processor = provider.GetRequiredService<RenderStepProcessor>();
        project = provider.GetRequiredService<Project>();
        visibleItems = provider.GetRequiredService<VisibleItemsProcessor>();
        repository = provider.GetRequiredService<ControlRepository>();
    }

    private Composition AddComposition(int layerCount)
    {
        project.CompositionManager.Edits.AddItem(typeof(Composition));
        var composition = (Composition)project.CompositionManager.ManagerData.SelectedItem;
        for (var i = 0; i < layerCount; i++)
            composition.LayerManager.Edits.AddItem(typeof(Layer));

        return composition;
    }

    private static List<IPrefab> Layers(Composition composition) => composition.LayerManager.ManagerData.Items.Cast<IPrefab>().ToList();

    // Adds an item at the bottom of the stack of the group and gives it.
    private static IPrefab AddToStack(Composition group, Type type)
    {
        IPrefab added = null;
        ((IStack)group).Stack.Edits.AddItem(type, item => added = (IPrefab)item);
        return added;
    }

    // Adds an item at the top of the stack of the group and gives it.
    private static IPrefab AddToTop(Composition group, Type type)
    {
        var added = AddToStack(group, type);
        group.LayerManager.Edits.MoveItemTo(added, 0);
        return added;
    }

    // Adds an item at the bottom of the root stack and gives it.
    private IPrefab AddToRoot(Type type)
    {
        IPrefab added = null;
        ((IStack)project).Stack.Edits.AddItem(type, item => added = (IPrefab)item);
        return added;
    }

    // Adds a composable at the bottom of the root stack, on the output, and gives it.
    private IPrefab AddToRoot(Type type, int output)
    {
        var added = AddToRoot(type);
        ((IComposable)added).SelectedOutput.Value = output;
        return added;
    }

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
        var blur = AddToTop(composition, typeof(Blur));
        var mosaic = AddToTop(composition, typeof(Mosaic));

        var steps = processor.GetSteps(1);

        Assert.Equal(3, steps.Count);
        AssertStep(steps[1], RenderStepKind.Blend, Guid.Empty, 1, -1);
        AssertStep(steps[2], RenderStepKind.Filter, Guid.Empty, 2, 1);
        Assert.Equal([blur.ID, mosaic.ID], steps[2].ItemIds);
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

    [Fact]
    public void GetSteps_AFilterBetweenTwoItems_ActsOnTheItemBelowOnly()
    {
        var group = AddComposition(0);
        var rectangle = AddToStack(group, typeof(Rectangle));
        var mosaic = AddToStack(group, typeof(Mosaic));
        var checkerBoard = AddToStack(group, typeof(CheckerBoard));

        var steps = processor.GetSteps(1);

        Assert.Equal(5, steps.Count);
        AssertStep(steps[0], RenderStepKind.Texture, checkerBoard.ID, 0, -1);
        AssertStep(steps[1], RenderStepKind.Blend, Guid.Empty, 1, -1);
        Assert.Equal([checkerBoard.ID], steps[1].ItemIds);
        Assert.Equal([0], steps[1].Targets);
        AssertStep(steps[2], RenderStepKind.Filter, Guid.Empty, 2, 1);
        Assert.Equal([mosaic.ID], steps[2].ItemIds);
        AssertStep(steps[3], RenderStepKind.Texture, rectangle.ID, 3, -1);
        AssertStep(steps[4], RenderStepKind.Blend, group.ID, 4, 2);
        Assert.Equal([rectangle.ID], steps[4].ItemIds);
        Assert.Equal([3], steps[4].Targets);
        Assert.Equal([new RenderOutputPicture(group.ID, 4, 1)], processor.OutputPictures);
    }

    [Fact]
    public void GetSteps_TwoFiltersThatTouch_AreOneStep()
    {
        var group = AddComposition(0);
        AddToStack(group, typeof(Rectangle));
        var blur = AddToStack(group, typeof(Blur));
        var mosaic = AddToStack(group, typeof(Mosaic));
        AddToStack(group, typeof(CheckerBoard));

        var steps = processor.GetSteps(1);

        var filter = Assert.Single(steps, step => step.Kind == RenderStepKind.Filter);
        Assert.Equal([mosaic.ID, blur.ID], filter.ItemIds);
        Assert.Equal(5, steps.Count);
    }

    [Fact]
    public void GetSteps_ATextureInAStack_GivesATextureStep()
    {
        var group = AddComposition(0);
        var texture = AddToStack(group, typeof(CheckerBoard));

        var steps = processor.GetSteps(1);

        Assert.Equal(2, steps.Count);
        AssertStep(steps[0], RenderStepKind.Texture, texture.ID, 0, -1);
        AssertStep(steps[1], RenderStepKind.Blend, group.ID, 1, -1);
        Assert.Equal([texture.ID], steps[1].ItemIds);
        Assert.Equal([0], steps[1].Targets);
    }

    [Fact]
    public void GetSteps_AGroupInAGroup_BlendsTheInnerGroupFirst()
    {
        var outer = AddComposition(0);
        var scene = AddToStack(outer, typeof(Layer));
        var inner = (Composition)AddToStack(outer, typeof(Composition));
        var innerScene = AddToStack(inner, typeof(Layer));

        var steps = processor.GetSteps(1);

        Assert.Equal(4, steps.Count);
        AssertStep(steps[0], RenderStepKind.Scene, innerScene.ID, 0, -1);
        AssertStep(steps[1], RenderStepKind.Blend, inner.ID, 1, -1);
        AssertStep(steps[2], RenderStepKind.Scene, scene.ID, 2, -1);
        AssertStep(steps[3], RenderStepKind.Blend, outer.ID, 3, -1);
        Assert.Equal([inner.ID, scene.ID], steps[3].ItemIds);
        Assert.Equal([1, 2], steps[3].Targets);
        Assert.Equal([new RenderOutputPicture(outer.ID, 3, 1)], processor.OutputPictures);
    }

    [Fact]
    public void GetSteps_AFilterAtTheBottom_GivesNoStep()
    {
        var group = AddComposition(0);
        var texture = AddToStack(group, typeof(Rectangle));
        AddToStack(group, typeof(Mosaic));

        var steps = processor.GetSteps(1);

        Assert.Equal(2, steps.Count);
        AssertStep(steps[0], RenderStepKind.Texture, texture.ID, 0, -1);
        AssertStep(steps[1], RenderStepKind.Blend, group.ID, 1, -1);
    }

    [Fact]
    public void GetSteps_AHiddenFilter_GivesNoStep()
    {
        var group = AddComposition(0);
        var rectangle = AddToStack(group, typeof(Rectangle));
        var mosaic = AddToStack(group, typeof(Mosaic));
        var checkerBoard = AddToStack(group, typeof(CheckerBoard));

        mosaic.Hidden.Value = true;
        var steps = processor.GetSteps(1);
        Assert.Equal(3, steps.Count);
        Assert.DoesNotContain(steps, step => step.Kind == RenderStepKind.Filter);
        Assert.Equal([checkerBoard.ID, rectangle.ID], steps[^1].ItemIds);

        mosaic.Hidden.Value = false;
        Assert.Equal(5, processor.GetSteps(1).Count);
    }

    [Fact]
    public void GetSteps_AnEmptyGroup_GivesNoStep()
    {
        var outer = AddComposition(0);
        var scene = AddToStack(outer, typeof(Layer));
        AddToStack(outer, typeof(Composition));

        var steps = processor.GetSteps(1);

        Assert.Equal(2, steps.Count);
        AssertStep(steps[0], RenderStepKind.Scene, scene.ID, 0, -1);
        Assert.Equal([scene.ID], steps[1].ItemIds);
    }

    [Fact]
    public void GetSteps_AMaskAboveAFilter_MasksTheFilteredTarget()
    {
        var group = AddComposition(0);
        var mask = AddToStack(group, typeof(Rectangle));
        ((IComposable)mask).Mask.IsMask.Value = true;
        AddToStack(group, typeof(Mosaic));
        AddToStack(group, typeof(CheckerBoard));

        var steps = processor.GetSteps(1);

        var filter = Assert.Single(steps, step => step.Kind == RenderStepKind.Filter);
        AssertStep(steps[^1], RenderStepKind.Blend, group.ID, 4, filter.Target);
        Assert.Equal([mask.ID], steps[^1].ItemIds);
    }

    [Fact]
    public void GetSteps_ATextureInTwoGroups_GivesATextureStepInEach()
    {
        var first = AddComposition(0);
        var texture = AddToStack(first, typeof(CheckerBoard));
        var second = AddComposition(0);
        second.LayerManager.Edits.AddExistingItem(texture);

        var steps = processor.GetSteps(1);

        Assert.Equal(2, steps.Count(step => step.Kind == RenderStepKind.Texture && step.ItemId == texture.ID));
        Assert.Equal([second.ID, first.ID], processor.OutputPictures.Select(picture => picture.ItemId));
    }

    [Fact]
    public void GetSteps_ASoloInAStack_MutesTheSiblingFilters()
    {
        var group = AddComposition(0);
        var soloed = AddToStack(group, typeof(Layer));
        AddToStack(group, typeof(Mosaic));
        AddToStack(group, typeof(Layer));

        soloed.Solo.Value = true;
        var steps = processor.GetSteps(1);

        Assert.Equal(2, steps.Count);
        AssertStep(steps[0], RenderStepKind.Scene, soloed.ID, 0, -1);
        AssertStep(steps[1], RenderStepKind.Blend, group.ID, 1, -1);
        Assert.Equal([soloed.ID], steps[1].ItemIds);
    }

    [Fact]
    public void GetSteps_ASoloOnAScene_KeepsItsOwnFilters()
    {
        var group = AddComposition(0);
        var soloed = (Layer)AddToStack(group, typeof(Layer));
        soloed.TextureModifierManager.Edits.AddItem(typeof(Blur));
        var ownFilter = soloed.TextureModifierManager.ManagerData.Items.Single();
        AddToStack(group, typeof(Layer));

        soloed.Solo.Value = true;
        var steps = processor.GetSteps(1);

        AssertStep(steps[0], RenderStepKind.Scene, soloed.ID, 0, -1);
        Assert.Equal([ownFilter.ID], visibleItems.GetVisibleIds(soloed.TextureModifierManager));
    }

    [Fact]
    public void GetSteps_AHiddenSoloedItem_GivesNoStep()
    {
        var group = AddComposition(0);
        var soloed = AddToStack(group, typeof(Layer));
        AddToStack(group, typeof(Layer));

        soloed.Hidden.Value = true;
        soloed.Solo.Value = true;

        Assert.Empty(processor.GetSteps(1));
        Assert.True(soloed.Hidden.Value);
    }

    [Fact]
    public void OutputPictures_ARootFilter_MakesOneHiddenGroupPerRunOfOneOutput()
    {
        var x = AddToRoot(typeof(Layer), 1);
        var filter = AddToRoot(typeof(Blur));
        AddToRoot(typeof(Layer), 1);
        var b = AddToRoot(typeof(Layer), 4);
        var c = AddToRoot(typeof(Layer), 4);
        AddToRoot(typeof(Layer), 1);

        Assert.Equal(
            [
                new RenderOutputPicture(Guid.Empty, 5, 1),
                new RenderOutputPicture(Guid.Empty, 7, 4),
                new RenderOutputPicture(Guid.Empty, 9, 1),
                new RenderOutputPicture(x.ID, 10, 1),
            ],
            processor.OutputPictures);

        var steps = processor.GetSteps(4);
        Assert.Equal(4, steps.Count);
        AssertStep(steps[0], RenderStepKind.Scene, c.ID, 1, -1);
        AssertStep(steps[1], RenderStepKind.Scene, b.ID, 2, -1);
        AssertStep(steps[2], RenderStepKind.Blend, Guid.Empty, 6, -1);
        Assert.Equal([c.ID, b.ID], steps[2].ItemIds);
        Assert.Equal([1, 2], steps[2].Targets);
        AssertStep(steps[3], RenderStepKind.Filter, Guid.Empty, 7, 6);
        Assert.Equal([filter.ID], steps[3].ItemIds);
    }

    [Fact]
    public void OutputPictures_TwoRootFilters_NestTheRuns()
    {
        var x = AddToRoot(typeof(Layer), 1);
        var top = AddToRoot(typeof(Blur));
        var a = AddToRoot(typeof(Layer), 1);
        AddToRoot(typeof(Mosaic));
        AddToRoot(typeof(Layer), 1);
        AddToRoot(typeof(Layer), 4);

        Assert.Equal(
            [
                new RenderOutputPicture(Guid.Empty, 8, 4),
                new RenderOutputPicture(Guid.Empty, 10, 1),
                new RenderOutputPicture(x.ID, 11, 1),
            ],
            processor.OutputPictures);

        var steps = processor.GetSteps(1);
        var outerBlend = Assert.Single(steps, step => step.Target == 9);
        AssertStep(outerBlend, RenderStepKind.Blend, Guid.Empty, 9, -1);
        Assert.Equal([Guid.Empty, a.ID], outerBlend.ItemIds);
        Assert.Equal([5, 6], outerBlend.Targets);
        AssertStep(steps[^2], RenderStepKind.Filter, Guid.Empty, 10, 9);
        Assert.Equal([top.ID], steps[^2].ItemIds);
    }

    [Fact]
    public void OutputPictures_ARootFilterWithNothingBelow_AddsNothing()
    {
        var scene = AddToRoot(typeof(Layer), 1);
        AddToRoot(typeof(Blur));

        Assert.Equal([new RenderOutputPicture(scene.ID, 0, 1)], processor.OutputPictures);
        var step = Assert.Single(processor.GetSteps(1));
        AssertStep(step, RenderStepKind.Scene, scene.ID, 0, -1);
    }

    [Fact]
    public void GetSteps_ARootFilterOverTwoOutputs_RunsInEachOutput()
    {
        var filter = AddToRoot(typeof(Blur));
        AddToRoot(typeof(Layer), 1);
        AddToRoot(typeof(Layer), 2);

        Assert.Equal([1, 2], processor.Outputs);
        foreach (var output in processor.Outputs)
        {
            var filterStep = Assert.Single(processor.GetSteps(output), step => step.Kind == RenderStepKind.Filter);
            Assert.Equal(Guid.Empty, filterStep.ItemId);
            Assert.Equal([filter.ID], filterStep.ItemIds);
        }

        Assert.All(processor.OutputPictures, picture => Assert.Equal(Guid.Empty, picture.ItemId));
        Assert.Equal([2, 1], processor.OutputPictures.Select(picture => picture.Output));
    }

    [Fact]
    public void OutputPictures_AnOutputChange_KeepsTheCountAndTheOrder()
    {
        var a = AddToRoot(typeof(Layer), 1);
        var b = AddToRoot(typeof(Layer), 2);
        var c = AddToRoot(typeof(Layer), 1);
        Assert.Equal(
            [
                new RenderOutputPicture(c.ID, 0, 1),
                new RenderOutputPicture(b.ID, 1, 2),
                new RenderOutputPicture(a.ID, 2, 1),
            ],
            processor.OutputPictures);

        ((IComposable)b).SelectedOutput.Value = 1;

        Assert.Equal(
            [
                new RenderOutputPicture(c.ID, 0, 1),
                new RenderOutputPicture(b.ID, 1, 1),
                new RenderOutputPicture(a.ID, 2, 1),
            ],
            processor.OutputPictures);
    }

    [Fact]
    public void OutputPictures_AnOutputChangeUnderARootFilter_ChangesTheCount()
    {
        AddToRoot(typeof(Blur));
        AddToRoot(typeof(Layer), 1);
        var b = AddToRoot(typeof(Layer), 2);
        Assert.Equal(
            [
                new RenderOutputPicture(Guid.Empty, 3, 2),
                new RenderOutputPicture(Guid.Empty, 5, 1),
            ],
            processor.OutputPictures);

        ((IComposable)b).SelectedOutput.Value = 1;

        Assert.Equal([new RenderOutputPicture(Guid.Empty, 3, 1)], processor.OutputPictures);
    }

    [Fact]
    public void GetSteps_ARootFilter_MarksTheStepsOfItsHiddenGroup()
    {
        AddToRoot(typeof(Blur));
        var scene = AddToRoot(typeof(Layer), 1);

        var steps = processor.GetSteps(1);

        Assert.Equal(3, steps.Count);
        AssertStep(steps[0], RenderStepKind.Scene, scene.ID, 0, -1);
        Assert.False(steps[0].IsHiddenGroup);
        AssertStep(steps[1], RenderStepKind.Blend, Guid.Empty, 1, -1);
        Assert.True(steps[1].IsHiddenGroup);
        AssertStep(steps[2], RenderStepKind.Filter, Guid.Empty, 2, 1);
        Assert.True(steps[2].IsHiddenGroup);
    }

    [Fact]
    public void GetSteps_AFilterInAGroup_DoesNotMarkItsRun()
    {
        var group = AddComposition(0);
        AddToStack(group, typeof(Rectangle));
        AddToStack(group, typeof(Mosaic));
        AddToStack(group, typeof(CheckerBoard));

        var steps = processor.GetSteps(1);

        Assert.Equal(5, steps.Count);
        AssertStep(steps[1], RenderStepKind.Blend, Guid.Empty, 1, -1);
        AssertStep(steps[2], RenderStepKind.Filter, Guid.Empty, 2, 1);
        Assert.All(steps, step => Assert.False(step.IsHiddenGroup));
    }

    [Fact]
    public void OutputPictures_ARootTexture_HasItsOwnOutput()
    {
        var texture = AddToRoot(typeof(CheckerBoard), 3);

        Assert.Equal([new RenderOutputPicture(texture.ID, 0, 3)], processor.OutputPictures);
        var step = Assert.Single(processor.GetSteps(3));
        AssertStep(step, RenderStepKind.Texture, texture.ID, 0, -1);
    }

    [Fact]
    public void GetSteps_ATextureAtTheRootAndInAGroup_ShowsEachUseOnItsOwnOutput()
    {
        var group = AddComposition(0);
        var texture = AddToStack(group, typeof(CheckerBoard));
        project.CompositionManager.Edits.AddExistingItem(texture);
        ((IComposable)texture).SelectedOutput.Value = 2;

        Assert.Equal([1, 2], processor.Outputs);
        Assert.Contains(processor.GetSteps(1), step => step.Kind == RenderStepKind.Texture && step.ItemId == texture.ID);
        var rootUse = Assert.Single(processor.GetSteps(2));
        AssertStep(rootUse, RenderStepKind.Texture, texture.ID, 0, -1);
        Assert.Equal(
            [new RenderOutputPicture(texture.ID, 0, 2), new RenderOutputPicture(group.ID, 2, 1)],
            processor.OutputPictures);
    }

    [Fact]
    public void OutputPictures_ARootItemOnOutputZero_GivesNoPicture()
    {
        var group = AddComposition(1);
        group.SelectedOutput.Value = 0;
        AddToRoot(typeof(Layer), 0);
        AddToRoot(typeof(CheckerBoard), 0);

        Assert.Empty(processor.OutputPictures);
        Assert.Empty(processor.Outputs);
        Assert.Equal(0, processor.TargetCount);
    }

    // Adds a texture to the diffuse list of a new entity of the scene and gives it.
    private static CheckerBoard AddEntityTexture(Layer scene)
    {
        scene.ModelEntityManager.Edits.AddItem(typeof(Entity));
        var textures = ((Entity)scene.ModelEntityManager.SelectedItem).Texture.DiffuseTexture.TextureManager;
        textures.Edits.AddItem(typeof(CheckerBoard));
        return (CheckerBoard)textures.SelectedItem;
    }

    [Fact]
    public void GetTextureSourceIds_ATextureUnderANestedGroup_IsListed()
    {
        var outer = AddComposition(0);
        var inner = (Composition)AddToStack(outer, typeof(Composition));
        var scene = (Layer)AddToStack(inner, typeof(Layer));
        var texture = AddEntityTexture(scene);

        Assert.Equal([texture.ID], processor.GetTextureSourceIds(1));
        Assert.Empty(processor.GetTextureSourceIds(2));
    }

    [Fact]
    public void GetTextureSourceIds_ATextureOnTwoOutputs_IsListedInBoth()
    {
        var first = AddComposition(0);
        var texture = AddToStack(first, typeof(CheckerBoard));
        var second = AddComposition(0);
        second.SelectedOutput.Value = 2;
        second.LayerManager.Edits.AddExistingItem(texture);

        Assert.Equal([texture.ID], processor.GetTextureSourceIds(1));
        Assert.Equal([texture.ID], processor.GetTextureSourceIds(2));
    }

    [Fact]
    public void GetTextureSourceIds_AFilterInput_FollowsItsTexture()
    {
        var first = AddComposition(0);
        var texture = (CheckerBoard)AddToStack(first, typeof(CheckerBoard));
        texture.TextureModifierManager.Edits.AddItem(typeof(Displace));
        var inputs = ((Displace)texture.TextureModifierManager.SelectedItem).MapSelector;
        inputs.Edits.AddItem(typeof(Rectangle));
        var input = inputs.SelectedItem;
        var second = AddComposition(0);
        second.SelectedOutput.Value = 2;

        Assert.Contains(input.ID, processor.GetTextureSourceIds(1));
        Assert.Empty(processor.GetTextureSourceIds(2));

        second.LayerManager.Edits.AddExistingItem(texture);
        first.LayerManager.Edits.RemoveItem(texture);

        Assert.Empty(processor.GetTextureSourceIds(1));
        Assert.Contains(input.ID, processor.GetTextureSourceIds(2));
    }

    [Fact]
    public void GetSteps_NoChange_GivesTheSameList()
    {
        AddComposition(2);

        var first = processor.GetSteps(1);

        Assert.Same(first, processor.GetSteps(1));
        Assert.Same(processor.Outputs, processor.Outputs);
        Assert.Same(processor.OutputPictures, processor.OutputPictures);
    }

    [Fact]
    public void GetSteps_AMoveInAStack_GivesANewOrder()
    {
        var composition = AddComposition(2);
        var front = Layers(composition)[0];
        var back = Layers(composition)[1];
        var before = processor.GetSteps(1);

        composition.LayerManager.Edits.MoveItem(0, 1);
        var first = processor.GetSteps(1);
        var second = processor.GetSteps(1);

        Assert.NotSame(before, first);
        Assert.Same(first, second);
        Assert.Equal([front.ID, back.ID], first[^1].ItemIds);
    }

    [Fact]
    public void GetSteps_AnOutputChange_MovesTheStepsToTheNewOutput()
    {
        var composition = AddComposition(1);
        Assert.Equal([1], processor.Outputs);

        composition.SelectedOutput.Value = 2;
        var first = processor.GetSteps(2);
        var second = processor.GetSteps(2);

        Assert.Equal(2, first.Count);
        Assert.Same(first, second);
        Assert.Empty(processor.GetSteps(1));
        Assert.Equal([2], processor.Outputs);
    }

    [Fact]
    public void GetSteps_AFilterAddedToAGroup_AddsTheFilterStep()
    {
        var composition = AddComposition(1);
        Assert.Equal(2, processor.GetSteps(1).Count);

        AddToTop(composition, typeof(Blur));
        var first = processor.GetSteps(1);
        var second = processor.GetSteps(1);

        Assert.Equal(3, first.Count);
        Assert.Same(first, second);
    }

    [Fact]
    public void GetSteps_AHiddenList_LeavesTheListAndComesBack()
    {
        var composition = AddComposition(2);
        Assert.Equal(3, processor.GetSteps(1).Count);

        composition.LayerManager.Hidden.Value = true;
        Assert.Empty(processor.GetSteps(1));
        Assert.Same(processor.GetSteps(1), processor.GetSteps(1));

        composition.LayerManager.Hidden.Value = false;
        Assert.Equal(3, processor.GetSteps(1).Count);
    }

    [Fact]
    public void Changed_OneMove_IsRaisedOneTime()
    {
        var composition = AddComposition(2);
        _ = processor.GetSteps(1);
        var count = 0;
        processor.Changed += () => count++;

        composition.LayerManager.Edits.MoveItem(0, 1);
        _ = processor.GetSteps(1);
        _ = processor.GetSteps(1);

        Assert.Equal(1, count);
    }

    [Fact]
    public void Stale_TwoChangesBeforeARead_IsRaisedOneTime()
    {
        var composition = AddComposition(2);
        _ = processor.GetSteps(1);
        var count = 0;
        processor.Stale += () => count++;

        composition.LayerManager.Edits.MoveItem(0, 1);
        composition.LayerManager.Edits.MoveItem(0, 1);
        Assert.Equal(1, count);

        _ = processor.GetSteps(1);
        composition.LayerManager.Edits.MoveItem(0, 1);
        Assert.Equal(2, count);
    }

    [Fact]
    public void Stale_ARootGroupIsHidden_AReadInTheHandlerGivesTheNewList()
    {
        var hidden = AddComposition(1);
        var shown = AddComposition(1);
        Assert.Equal([shown.ID, hidden.ID], processor.OutputPictures.Select(picture => picture.ItemId));
        Guid[] read = null;
        processor.Stale += () => read = processor.OutputPictures.Select(picture => picture.ItemId).ToArray();

        hidden.Hidden.Value = true;

        Assert.Equal([shown.ID], read);
    }

    [Fact]
    public void Stale_AnItemIsAddedToAStack_AReadInTheHandlerGivesTheNewList()
    {
        var group = AddComposition(0);
        AddToStack(group, typeof(CheckerBoard));
        Assert.Equal(2, processor.TargetCount);
        var read = -1;
        processor.Stale += () => read = processor.TargetCount;

        AddToStack(group, typeof(CheckerBoard));

        Assert.Equal(3, read);
        Assert.Equal(3, processor.TargetCount);
    }

    [Fact]
    public void Stale_AnItemIsMovedInAStack_AReadInTheHandlerGivesTheNewList()
    {
        var group = AddComposition(0);
        var back = AddToStack(group, typeof(CheckerBoard));
        var front = AddToStack(group, typeof(Noise));
        _ = processor.GetSteps(1);
        Guid[] read = null;
        processor.Stale += () => read = processor.GetSteps(1)[^1].ItemIds.ToArray();

        ((IStack)group).Stack.Edits.MoveItem(0, 1);

        Assert.Equal([back.ID, front.ID], read);
        Assert.Equal([back.ID, front.ID], processor.GetSteps(1)[^1].ItemIds);
    }

    private List<RenderStep> FilterSteps(int output) =>
        processor.GetSteps(output).Where(step => step.Kind == RenderStepKind.Filter).ToList();

    // The filter step of a root filter whose run has the item at the back.
    private RenderStep RootFilterStepOver(IPrefab backItem, int output)
    {
        var steps = processor.GetSteps(output);
        var blend = Assert.Single(steps, step => step.Kind == RenderStepKind.Blend && step.ItemIds[0] == backItem.ID);
        return Assert.Single(steps, step => step.Kind == RenderStepKind.Filter && step.Source == blend.Target);
    }

    [Fact]
    public void Key_AnUnrelatedItemAddedBelow_StaysTheSame()
    {
        var group = AddComposition(1);
        var blur = AddToTop(group, typeof(Blur));
        var before = Assert.Single(FilterSteps(1));

        AddToRoot(typeof(Layer), 1);
        var after = Assert.Single(FilterSteps(1));

        Assert.Equal($"1/{blur.ID}", before.Key);
        Assert.Equal(before.Key, after.Key);
        Assert.NotEqual(before.Target, after.Target);
    }

    [Fact]
    public void Key_TwoRunsOfOneRootFilter_Differ()
    {
        AddToRoot(typeof(Blur));
        var a = AddToRoot(typeof(Layer), 1);
        AddToRoot(typeof(Layer), 2);
        var c = AddToRoot(typeof(Layer), 1);

        var steps = FilterSteps(1);

        Assert.Equal(2, steps.Count);
        Assert.NotEqual(steps[0].Key, steps[1].Key);
        Assert.Equal($"1/root/{c.ID}", RootFilterStepOver(c, 1).Key);
        Assert.Equal($"1/root/{a.ID}", RootFilterStepOver(a, 1).Key);
    }

    [Fact]
    public void Key_RootItemsReordered_FollowsTheBackItem()
    {
        AddToRoot(typeof(Blur));
        var a = AddToRoot(typeof(Layer), 1);
        var b = AddToRoot(typeof(Layer), 2);
        var c = AddToRoot(typeof(Layer), 1);
        var before = RootFilterStepOver(c, 1);

        var stack = ((IStack)project).Stack;
        stack.Edits.MoveItem(3, 1);
        stack.Edits.MoveItem(3, 2);
        var after = RootFilterStepOver(c, 1);

        Assert.Equal($"1/root/{c.ID}", before.Key);
        Assert.Equal(before.Key, after.Key);
        Assert.NotEqual(before.Target, after.Target);
        Assert.Equal($"1/root/{a.ID}", RootFilterStepOver(a, 1).Key);
        Assert.Equal($"2/root/{b.ID}", RootFilterStepOver(b, 2).Key);
    }

    [Fact]
    public void Key_GroupMovedToAnotherOutput_Changes()
    {
        var group = AddComposition(1);
        var blur = AddToTop(group, typeof(Blur));
        var before = Assert.Single(FilterSteps(1));

        group.SelectedOutput.Value = 2;
        var after = Assert.Single(FilterSteps(2));

        Assert.NotEqual(before.Key, after.Key);
        Assert.Equal($"2/{blur.ID}", after.Key);
    }

    [Fact]
    public void Key_TwoSplitsInOneGroup_Differ()
    {
        var group = AddComposition(0);
        AddToStack(group, typeof(Rectangle));
        var mosaic = AddToStack(group, typeof(Mosaic));
        AddToStack(group, typeof(CheckerBoard));
        var blur = AddToTop(group, typeof(Blur));

        var steps = FilterSteps(1);

        Assert.Equal(2, steps.Count);
        Assert.Equal($"1/{mosaic.ID}", steps[0].Key);
        Assert.Equal($"1/{blur.ID}", steps[1].Key);
    }

    [Fact]
    public void Key_ARootFilterOverAHiddenGroup_TakesTheBackItemOfThatGroup()
    {
        AddToRoot(typeof(Layer), 1);
        AddToRoot(typeof(Blur));
        AddToRoot(typeof(Layer), 1);
        AddToRoot(typeof(Mosaic));
        var back = AddToRoot(typeof(Layer), 1);

        var steps = FilterSteps(1);

        Assert.Equal(2, steps.Count);
        Assert.All(steps, step => Assert.Equal($"1/root/{back.ID}", step.Key));
        Assert.NotEqual(steps[0].ItemIds, steps[1].ItemIds);
    }

    [Fact]
    public void Key_StepsWithNoFilter_AreEmpty()
    {
        var group = AddComposition(0);
        AddToStack(group, typeof(Rectangle));
        AddToStack(group, typeof(Mosaic));
        AddToStack(group, typeof(CheckerBoard));

        Assert.All(
            processor.GetSteps(1).Where(step => step.Kind != RenderStepKind.Filter),
            step => Assert.Equal(string.Empty, step.Key));
    }

    [Fact]
    public void FilterKeys_AGroupWithAFilter_HoldsTheKeyOfThatFilter()
    {
        var group = AddComposition(1);
        AddToTop(group, typeof(Blur));

        var step = Assert.Single(FilterSteps(1));
        var filterId = Assert.Single(step.ItemIds);

        Assert.Equal([step.FilterKeyOf(filterId)], processor.FilterKeys);
    }

    [Fact]
    public void FilterKeys_ARootFilterOverTwoRuns_HoldsTwoKeysForTheFilter()
    {
        var filter = AddToRoot(typeof(Blur));
        var a = AddToRoot(typeof(Layer), 1);
        AddToRoot(typeof(Layer), 2);
        var c = AddToRoot(typeof(Layer), 1);

        var keys = processor.FilterKeys;
        var keyOfA = RootFilterStepOver(a, 1).FilterKeyOf(filter.ID);
        var keyOfC = RootFilterStepOver(c, 1).FilterKeyOf(filter.ID);

        Assert.NotEqual(keyOfA, keyOfC);
        Assert.Contains(keyOfA, keys);
        Assert.Contains(keyOfC, keys);
    }

    [Fact]
    public void FilterKeys_AFilterHidden_LosesItsKey()
    {
        var group = AddComposition(1);
        // The key of the step names the first filter to run, so the hidden filter is the second.
        var shown = AddToTop(group, typeof(Blur));
        var hidden = AddToTop(group, typeof(Blur));
        var step = Assert.Single(FilterSteps(1));
        var hiddenKey = step.FilterKeyOf(hidden.ID);
        var shownKey = step.FilterKeyOf(shown.ID);
        Assert.Contains(hiddenKey, processor.FilterKeys);

        hidden.Hidden.Value = true;

        Assert.DoesNotContain(hiddenKey, processor.FilterKeys);
        Assert.Contains(shownKey, processor.FilterKeys);
    }

    [Fact]
    public void FilterKeyOf_AFilterId_IsTheIdThenTheKey()
    {
        var group = AddComposition(1);
        AddToTop(group, typeof(Blur));
        var step = Assert.Single(FilterSteps(1));
        var filterId = Guid.NewGuid();

        Assert.Equal(filterId.ToString("D") + step.Key, step.FilterKeyOf(filterId));
    }

    // Adds a new entity to the scene that wears the composable, and gives the entity.
    private static Entity Wear(Layer scene, ComposableBase worn)
    {
        scene.ModelEntityManager.Edits.AddItem(typeof(Entity));
        var entity = (Entity)scene.ModelEntityManager.SelectedItem;
        entity.Texture.DiffuseTexture.TextureManager.Edits.AddExistingItem(worn);
        return entity;
    }

    // Adds a root group on no output that holds a CheckerBoard, so it shows only where an entity wears it.
    private Composition AddWornGroup()
    {
        var group = (Composition)AddToRoot(typeof(Composition), 0);
        AddToStack(group, typeof(CheckerBoard));
        return group;
    }

    [Fact]
    public void GetSteps_AWornGroup_RendersInItsOwnContextBeforeItsWearer()
    {
        var wall = AddComposition(1);
        var worn = AddWornGroup();
        var scene = (Layer)Layers(wall)[0];
        Wear(scene, worn);

        Assert.Equal([-1, 1], processor.Outputs);
        var wornSteps = processor.GetSteps(-1);
        Assert.Equal([RenderStepKind.Texture, RenderStepKind.Blend], wornSteps.Select(step => step.Kind));
        AssertStep(wornSteps[1], RenderStepKind.Blend, worn.ID, processor.GetWornTarget(worn.ID), -1);
        var sceneStep = Assert.Single(processor.GetSteps(1), step => step.ItemId == scene.ID);
        Assert.True(processor.GetWornTarget(worn.ID) < sceneStep.Target);
        Assert.DoesNotContain(processor.OutputPictures, picture => picture.ItemId == worn.ID);
    }

    [Fact]
    public void GetWornTarget_AGroupThatNoEntityWears_IsMinusOne()
    {
        var wall = AddComposition(1);

        Assert.Equal(-1, processor.GetWornTarget(wall.ID));
        Assert.Equal(-1, processor.GetWornTarget(wall.ID));
        Assert.Equal([1], processor.Outputs);
    }

    [Fact]
    public void GetSteps_AWornGroupThatIsAlsoInAStack_RendersInBothContexts()
    {
        var worn = AddComposition(0);
        AddToStack(worn, typeof(CheckerBoard));
        var blur = AddToTop(worn, typeof(Blur));
        var wearer = AddComposition(1);
        Wear((Layer)Layers(wearer)[0], worn);

        Assert.Equal([-1, 1], processor.Outputs);
        var wornFilter = Assert.Single(processor.GetSteps(-1), step => step.Kind == RenderStepKind.Filter);
        var wallFilter = Assert.Single(processor.GetSteps(1), step => step.Kind == RenderStepKind.Filter);
        Assert.Equal([blur.ID], wornFilter.ItemIds);
        Assert.Equal([blur.ID], wallFilter.ItemIds);
        Assert.Equal(processor.GetWornTarget(worn.ID), wornFilter.Target);
        Assert.NotEqual(wornFilter.Key, wallFilter.Key);
        Assert.Contains(processor.OutputPictures, picture => picture.ItemId == worn.ID && picture.Target == wallFilter.Target);
    }

    [Fact]
    public void GetSteps_TwoWornGroupsWithTwoResolutions_RenderInTwoContexts()
    {
        var wall = AddComposition(1);
        var small = AddWornGroup();
        small.TextureResolution.Resolution.X.Value = 256;
        var large = AddWornGroup();
        large.TextureResolution.Resolution.X.Value = 2048;
        var scene = (Layer)Layers(wall)[0];
        Wear(scene, small);
        Wear(scene, large);

        Assert.Equal([-1, -2, 1], processor.Outputs);
        var smallStep = processor.GetSteps(-1)[^1];
        var largeStep = processor.GetSteps(-2)[^1];
        Assert.Equal(processor.GetWornTarget(small.ID), smallStep.Target);
        Assert.Equal(processor.GetWornTarget(large.ID), largeStep.Target);
        Assert.Equal(256, ((ComposableBase)repository.GetControl(smallStep.ItemId)).TextureResolution.Resolution.X.Value);
        Assert.Equal(2048, ((ComposableBase)repository.GetControl(largeStep.ItemId)).TextureResolution.Resolution.X.Value);
    }

    [Fact]
    public void Outputs_AWornGroupThatWearsAnother_ComesAfterIt()
    {
        var wall = AddComposition(1);
        var inner = AddWornGroup();
        var outer = (Composition)AddToRoot(typeof(Composition), 0);
        var outerScene = (Layer)AddToStack(outer, typeof(Layer));
        Wear(outerScene, inner);
        Wear((Layer)Layers(wall)[0], outer);

        Assert.Equal([-2, -1, 1], processor.Outputs);
        Assert.Equal(inner.ID, processor.GetSteps(-2)[^1].ItemId);
        Assert.Equal(outer.ID, processor.GetSteps(-1)[^1].ItemId);
        Assert.True(processor.GetWornTarget(inner.ID) < processor.GetWornTarget(outer.ID));
    }

    [Fact]
    public void Outputs_AWornGroupTakenOffAfterARead_DropsItsContext()
    {
        var wall = AddComposition(1);
        var worn = AddWornGroup();
        var entity = Wear((Layer)Layers(wall)[0], worn);
        Assert.Equal([-1, 1], processor.Outputs);

        entity.Texture.DiffuseTexture.TextureManager.Edits.RemoveItem(worn);

        Assert.Equal([1], processor.Outputs);
        Assert.Equal([1], processor.Outputs);
        Assert.Equal(-1, processor.GetWornTarget(worn.ID));
    }

    [Fact]
    public void Outputs_AWornGroupWithNoStep_GivesNoContextAndNoGapInTheNumbers()
    {
        var wall = AddComposition(1);
        var empty = (Composition)AddToRoot(typeof(Composition), 0);
        var worn = AddWornGroup();
        var scene = (Layer)Layers(wall)[0];
        Wear(scene, empty);
        Wear(scene, worn);

        Assert.Equal([-1, 1], processor.Outputs);
        Assert.Equal(-1, processor.GetWornTarget(empty.ID));
        Assert.Equal(worn.ID, processor.GetSteps(-1)[^1].ItemId);
    }

    [Fact]
    public void GetComposable_AWornGroup_GivesTheGroup()
    {
        var wall = AddComposition(1);
        var worn = AddWornGroup();
        Wear((Layer)Layers(wall)[0], worn);

        Assert.Same(worn, processor.GetComposable(-1));
        Assert.Same(worn, processor.GetComposable(-1));
    }

    [Fact]
    public void GetComposable_AWallOutput_IsNull()
    {
        var wall = AddComposition(1);
        Wear((Layer)Layers(wall)[0], AddWornGroup());

        Assert.Null(processor.GetComposable(0));
        Assert.Null(processor.GetComposable(1));
        Assert.Null(processor.GetComposable(-2));
    }

    [Fact]
    public void GetComposable_AGroupTakenOff_IsNull()
    {
        var wall = AddComposition(1);
        var worn = AddWornGroup();
        var entity = Wear((Layer)Layers(wall)[0], worn);
        Assert.Same(worn, processor.GetComposable(-1));

        entity.Texture.DiffuseTexture.TextureManager.Edits.RemoveItem(worn);

        Assert.Null(processor.GetComposable(-1));
    }

    [Fact]
    public void GetComposable_TheStackCases_GivesTheWornGroupOfEachContext()
    {
        StackCasesProject.FillStackCases(project);

        Assert.Equal("C10 W", processor.GetComposable(-1).Name.Value);
        Assert.Equal("C3 B", processor.GetComposable(-2).Name.Value);
    }

    private static RenderStepKind[] KindsOf(IReadOnlyList<RenderStep> steps) => steps.Select(step => step.Kind).ToArray();

    [Fact]
    public void GetSteps_APreviewItem_RendersInItsOwnContext()
    {
        var wall = AddComposition(0);
        var nested = (Composition)AddToStack(wall, typeof(Composition));
        AddToStack(nested, typeof(CheckerBoard));
        var blur = AddToTop(nested, typeof(Blur));
        processor.DrawsPreview = true;
        Assert.Equal([-1, 1], processor.Outputs);
        Assert.Equal(0, processor.PreviewContext);

        project.PreviewItem.Value = nested.ID;

        Assert.Equal([-1, -2, 1], processor.Outputs);
        Assert.Equal(-1, processor.PreviewContext);
        var steps = processor.GetSteps(processor.PreviewContext);
        Assert.Equal([RenderStepKind.Texture, RenderStepKind.Blend, RenderStepKind.Filter], KindsOf(steps));
        Assert.Equal([blur.ID], steps[^1].ItemIds);
        Assert.Equal(steps[^1].Target, processor.PreviewTarget);
        Assert.Equal(steps[^1].Target, processor.PreviewTarget);
        Assert.Same(nested, processor.GetComposable(processor.PreviewContext));
        var wallFilter = Assert.Single(processor.GetSteps(1), step => step.Kind == RenderStepKind.Filter);
        Assert.NotEqual(wallFilter.Key, steps[^1].Key);
    }

    [Fact]
    public void GetSteps_APreviewFilter_EndsAtThatFilter()
    {
        var group = AddComposition(0);
        var checker = AddToStack(group, typeof(CheckerBoard));
        var mosaic = AddToTop(group, typeof(Mosaic));
        var blur = AddToTop(group, typeof(Blur));
        var rectangle = AddToTop(group, typeof(Rectangle));
        processor.DrawsPreview = true;

        project.PreviewItem.Value = mosaic.ID;

        var steps = processor.GetSteps(processor.PreviewContext);
        Assert.Equal([RenderStepKind.Texture, RenderStepKind.Blend, RenderStepKind.Filter], KindsOf(steps));
        Assert.Equal(checker.ID, steps[0].ItemId);
        Assert.Equal([mosaic.ID], steps[^1].ItemIds);
        Assert.DoesNotContain(steps, step => step.ItemId == rectangle.ID || step.ItemIds.Contains(blur.ID));
        Assert.Equal(steps[^1].Target, processor.PreviewTarget);
        Assert.Same(group, processor.GetComposable(processor.PreviewContext));
    }

    [Fact]
    public void GetComposable_APreviewFilterOfTheRootStackAndOfAGroup_IsTheGroup()
    {
        var filter = AddToRoot(typeof(Mosaic));
        var group = AddComposition(1);
        ((IStack)group).Stack.Edits.AddExistingItem(filter);
        group.LayerManager.Edits.MoveItemTo(filter, 0);
        processor.DrawsPreview = true;

        project.PreviewItem.Value = filter.ID;

        Assert.Equal(2, repository.GetCollectionManagers(filter).Count);
        Assert.Same(group, processor.GetComposable(processor.PreviewContext));
    }

    [Fact]
    public void GetComposable_ThePreviewGoesToAGroupWithTheSameItems_GivesTheNewGroup()
    {
        processor.DrawsPreview = true;
        var first = AddComposition(0);
        var blur = AddToStack(first, typeof(Blur));
        var texture = AddToStack(first, typeof(CheckerBoard));
        var second = AddComposition(0);
        ((IStack)second).Stack.Edits.AddExistingItem(blur);
        ((IStack)second).Stack.Edits.AddExistingItem(texture);

        project.PreviewItem.Value = first.ID;
        Assert.Same(first, processor.GetComposable(processor.PreviewContext));

        project.PreviewItem.Value = second.ID;
        Assert.Same(second, processor.GetComposable(processor.PreviewContext));
    }

    [Fact]
    public void PreviewContext_AnEntity_RendersItsScene()
    {
        var wall = AddComposition(1);
        var scene = (Layer)Layers(wall)[0];
        scene.ModelEntityManager.Edits.AddItem(typeof(Entity));
        processor.DrawsPreview = true;

        project.PreviewItem.Value = scene.ModelEntityManager.SelectedItem.ID;

        var step = Assert.Single(processor.GetSteps(processor.PreviewContext));
        AssertStep(step, RenderStepKind.Scene, scene.ID, processor.PreviewTarget, -1);
    }

    [Fact]
    public void PreviewContext_ARootFilterWithNoItemBelow_IsZero()
    {
        AddComposition(1);
        var filter = AddToRoot(typeof(Blur));
        processor.DrawsPreview = true;

        project.PreviewItem.Value = filter.ID;

        Assert.Equal(0, processor.PreviewContext);
        Assert.Equal(-1, processor.PreviewTarget);
        Assert.Equal([-1, 1], processor.Outputs);
    }

    [Fact]
    public void PreviewContext_ARootFilter_ShowsTheOutputOfTheItemBelowItUpToThatFilter()
    {
        var above = AddToRoot(typeof(Layer), 1);
        var displace = AddToRoot(typeof(Displace));
        var scene = AddToRoot(typeof(Layer), 1);
        processor.DrawsPreview = true;

        project.PreviewItem.Value = displace.ID;

        Assert.Equal(-1, processor.PreviewContext);
        var steps = processor.GetSteps(processor.PreviewContext);
        Assert.Equal([RenderStepKind.Scene, RenderStepKind.Blend, RenderStepKind.Filter], KindsOf(steps));
        Assert.Equal(scene.ID, steps[0].ItemId);
        Assert.Equal([scene.ID], steps[1].ItemIds);
        Assert.Equal([displace.ID], steps[^1].ItemIds);
        Assert.Equal(steps[1].Target, steps[^1].Source);
        Assert.Equal(steps[^1].Target, processor.PreviewTarget);
        Assert.DoesNotContain(steps, step => step.ItemId == above.ID);
        Assert.Same(processor.HiddenGroup, processor.GetComposable(processor.PreviewContext));
        Assert.Equal($"preview/1/root/{scene.ID}", steps[^1].Key);

        project.PreviewItem.Value = above.ID;
        project.PreviewItem.Value = displace.ID;

        Assert.Equal([RenderStepKind.Scene, RenderStepKind.Blend, RenderStepKind.Filter], KindsOf(processor.GetSteps(processor.PreviewContext)));
    }

    [Fact]
    public void PreviewContext_ARootFilterOverAnItemOfAnotherOutput_ShowsTheOutputOfTheNearestItem()
    {
        var blur = AddToRoot(typeof(Blur));
        var near = AddToRoot(typeof(Layer), 2);
        var far = AddToRoot(typeof(Layer), 1);
        processor.DrawsPreview = true;

        project.PreviewItem.Value = blur.ID;

        var steps = processor.GetSteps(processor.PreviewContext);
        Assert.Equal([RenderStepKind.Scene, RenderStepKind.Blend, RenderStepKind.Filter], KindsOf(steps));
        Assert.Equal(near.ID, steps[0].ItemId);
        Assert.DoesNotContain(steps, step => step.ItemId == far.ID);
    }

    [Fact]
    public void GetSteps_AHiddenPreviewFilter_EndsAtThePlaceOfThatFilter()
    {
        var group = AddComposition(0);
        var checker = AddToStack(group, typeof(CheckerBoard));
        var mosaic = AddToTop(group, typeof(Mosaic));
        var rectangle = AddToTop(group, typeof(Rectangle));
        processor.DrawsPreview = true;
        project.PreviewItem.Value = mosaic.ID;

        mosaic.Hidden.Value = true;

        var steps = processor.GetSteps(processor.PreviewContext);
        Assert.Equal([RenderStepKind.Texture, RenderStepKind.Blend], KindsOf(steps));
        Assert.Equal(checker.ID, steps[0].ItemId);
        Assert.Equal([checker.ID], steps[1].ItemIds);
        Assert.DoesNotContain(steps, step => step.ItemId == rectangle.ID);

        mosaic.Hidden.Value = false;

        steps = processor.GetSteps(processor.PreviewContext);
        Assert.Equal([RenderStepKind.Texture, RenderStepKind.Blend, RenderStepKind.Filter], KindsOf(steps));
        Assert.Equal([mosaic.ID], steps[^1].ItemIds);
    }

    [Fact]
    public void Outputs_DrawsPreview_PutsThePreviewContextAfterTheWornContexts()
    {
        var wall = AddComposition(1);
        var worn = AddWornGroup();
        Wear((Layer)Layers(wall)[0], worn);
        project.PreviewItem.Value = wall.ID;

        processor.DrawsPreview = true;

        Assert.Equal(-2, processor.PreviewContext);
        Assert.Equal([-1, -2, -3, 1], processor.Outputs);
    }

    [Fact]
    public void Outputs_DrawsPreviewOff_HasNoPreviewContext()
    {
        var wall = AddComposition(1);
        project.PreviewItem.Value = wall.ID;
        var stepCount = processor.GetSteps(1).Count;

        Assert.Equal([1], processor.Outputs);
        Assert.Equal(0, processor.PreviewContext);
        Assert.Equal(-1, processor.PreviewTarget);
        Assert.Equal(stepCount, processor.TargetCount);

        processor.DrawsPreview = true;
        Assert.Equal([-1, -2, 1], processor.Outputs);
        Assert.Equal(-1, processor.PreviewContext);

        processor.DrawsPreview = false;
        Assert.Equal([1], processor.Outputs);
        Assert.Equal(0, processor.PreviewContext);
        Assert.Equal(-1, processor.PreviewTarget);
        Assert.Empty(processor.GetSteps(-1));
        Assert.Equal(stepCount, processor.TargetCount);

        processor.DrawsPreview = true;
        Assert.Equal([-1, -2, 1], processor.Outputs);
        Assert.Equal(-1, processor.PreviewContext);
    }

    [Fact]
    public void GetComposable_APreviewTexture_IsTheHiddenGroup()
    {
        var group = AddComposition(0);
        var checker = AddToStack(group, typeof(CheckerBoard));
        processor.DrawsPreview = true;

        project.PreviewItem.Value = checker.ID;

        var step = Assert.Single(processor.GetSteps(processor.PreviewContext));
        AssertStep(step, RenderStepKind.Texture, checker.ID, processor.PreviewTarget, -1);
        Assert.Same(processor.HiddenGroup, processor.GetComposable(processor.PreviewContext));
        Assert.Equal(-1, processor.GetWornTarget(processor.HiddenGroup.ID));
    }

    // The context of the final output: the one context in Outputs whose steps end in the target of that output.
    private int FinalContextOf(int output) =>
        Assert.Single(processor.Outputs, context =>
            context < 0 && processor.GetSteps(context).Count > 0 && processor.GetSteps(context)[^1].Target == processor.GetFinalOutputTarget(output));

    [Fact]
    public void GetResolution_TwoFinalContexts_IsTheResolutionOfEachOutput()
    {
        AddToRoot(typeof(Layer), 1);
        AddToRoot(typeof(Layer), 2);
        processor.DrawsPreview = true;

        Assert.Same(project.OutputMappingManager.Items[0].Resolution, processor.GetResolution(FinalContextOf(1)));
        Assert.Same(project.OutputMappingManager.Items[1].Resolution, processor.GetResolution(FinalContextOf(2)));
        Assert.Null(processor.GetResolution(1));
    }

    [Fact]
    public void GetResolution_AnOutputThatDoesNotExist_IsTheResolutionOfTheHiddenGroup()
    {
        AddToRoot(typeof(Layer), OutputMappingManager.SlotCount + 1);
        processor.DrawsPreview = true;

        var resolution = processor.GetResolution(FinalContextOf(OutputMappingManager.SlotCount + 1));

        Assert.Same(processor.HiddenGroup.TextureResolution.Resolution, resolution);
    }

    [Fact]
    public void GetResolution_APreviewItemUnderARootGroup_IsTheResolutionOfTheOutputOfThatGroup()
    {
        var wall = (Composition)AddToRoot(typeof(Composition), 2);
        var nested = (Composition)AddToStack(wall, typeof(Composition));
        var checker = AddToStack(nested, typeof(CheckerBoard));
        var blur = AddToTop(nested, typeof(Blur));
        processor.DrawsPreview = true;

        foreach (var item in new IPrefab[] { wall, nested, checker, blur })
        {
            project.PreviewItem.Value = item.ID;
            Assert.Same(project.OutputMappingManager.Items[1].Resolution, processor.GetResolution(processor.PreviewContext));
        }

        wall.SelectedOutput.Value = 3;

        Assert.Same(project.OutputMappingManager.Items[2].Resolution, processor.GetResolution(processor.PreviewContext));
    }

    [Fact]
    public void GetResolution_APreviewRootFilter_IsTheResolutionOfTheOutputBelowIt()
    {
        var blur = AddToRoot(typeof(Blur));
        AddToRoot(typeof(Layer), 2);
        processor.DrawsPreview = true;

        project.PreviewItem.Value = blur.ID;

        Assert.Same(project.OutputMappingManager.Items[1].Resolution, processor.GetResolution(processor.PreviewContext));
    }

    [Fact]
    public void GetResolution_AGroupThatIsOnlyWorn_IsItsOwnInTheWornContextAndInThePreview()
    {
        var wall = AddComposition(1);
        var worn = AddWornGroup();
        Wear((Layer)Layers(wall)[0], worn);
        processor.DrawsPreview = true;

        project.PreviewItem.Value = worn.ID;

        Assert.Same(worn.TextureResolution.Resolution, processor.GetResolution(-1));
        Assert.Same(worn.TextureResolution.Resolution, processor.GetResolution(processor.PreviewContext));
    }

    [Fact]
    public void FinalOutputs_TwoRootItemsOnTwoOutputs_GiveTwoFinalContextsAfterThePreviewContext()
    {
        var first = AddToRoot(typeof(Layer), 1);
        AddToRoot(typeof(Layer), 2);
        project.PreviewItem.Value = first.ID;

        processor.DrawsPreview = true;

        Assert.Equal([1, 2], processor.FinalOutputs);
        var firstContext = FinalContextOf(1);
        var secondContext = FinalContextOf(2);
        Assert.Equal([processor.PreviewContext, firstContext, secondContext, 1, 2], processor.Outputs);
        foreach (var output in processor.FinalOutputs)
        {
            var context = FinalContextOf(output);
            Assert.True(processor.GetFinalOutputTarget(output) >= 0);
            Assert.Equal(processor.GetSteps(context)[^1].Target, processor.GetFinalOutputTarget(output));
            Assert.Same(processor.HiddenGroup, processor.GetComposable(context));
        }
    }

    [Fact]
    public void FinalOutputs_DrawsPreviewOff_IsEmpty()
    {
        AddToRoot(typeof(Layer), 1);
        AddToRoot(typeof(Layer), 2);

        Assert.Empty(processor.FinalOutputs);
        Assert.Equal(-1, processor.GetFinalOutputTarget(1));
        Assert.Equal([1, 2], processor.Outputs);
    }

    [Fact]
    public void FinalOutputs_ARootItemOnOutputZero_GivesNoFinalContext()
    {
        AddToRoot(typeof(Layer), 0);
        AddToRoot(typeof(Layer), 1);

        processor.DrawsPreview = true;

        Assert.Equal([1], processor.FinalOutputs);
        Assert.Equal(-1, processor.GetFinalOutputTarget(0));
        Assert.Equal([-1, 1], processor.Outputs);
    }

    [Fact]
    public void GetFinalOutputTarget_ARootFilterAboveTwoItems_EndsWithTheFilter()
    {
        var filter = AddToRoot(typeof(Blur));
        var front = AddToRoot(typeof(Layer), 1);
        var back = AddToRoot(typeof(Layer), 1);

        processor.DrawsPreview = true;

        var steps = processor.GetSteps(FinalContextOf(1));
        Assert.Equal([RenderStepKind.Scene, RenderStepKind.Scene, RenderStepKind.Blend, RenderStepKind.Filter], KindsOf(steps));
        Assert.Equal([back.ID, front.ID], steps[2].ItemIds);
        Assert.Equal([filter.ID], steps[^1].ItemIds);
        Assert.Equal(steps[^1].Target, processor.GetFinalOutputTarget(1));
    }

    // The steps of a context with no target number: the kind, the item, the items and the place of each target that a step reads.
    private string[] ShapeOf(int context)
    {
        var steps = processor.GetSteps(context);
        var places = steps.Select((step, index) => (step.Target, index)).ToDictionary(pair => pair.Target, pair => pair.index);
        places.Add(-1, -1);
        return steps
            .Select(step => $"{step.Kind} {step.ItemId} [{string.Join(",", step.ItemIds)}] {places[step.Source]} [{string.Join(",", step.Targets.Select(target => places[target]))}] {step.IsHiddenGroup}")
            .ToArray();
    }

    [Fact]
    public void GetSteps_AFinalOutputUnderARootFilterBetweenTwoOutputs_RunsTheFilterAsTheWall()
    {
        var blur = AddToRoot(typeof(Blur));
        var a = AddToRoot(typeof(Layer), 1);
        AddToRoot(typeof(Layer), 2);
        var c = AddToRoot(typeof(Layer), 1);

        processor.DrawsPreview = true;

        var wall = ShapeOf(1);
        var final = ShapeOf(FinalContextOf(1));
        Assert.Equal(wall, final[..^1]);
        var filters = processor.GetSteps(FinalContextOf(1)).Where(step => step.Kind == RenderStepKind.Filter).ToArray();
        Assert.Equal(2, filters.Length);
        Assert.All(filters, step => Assert.Equal([blur.ID], step.ItemIds));
        Assert.Equal([$"final/1/root/{c.ID}", $"final/1/root/{a.ID}"], filters.Select(step => step.Key));
        var last = processor.GetSteps(FinalContextOf(1))[^1];
        AssertStep(last, RenderStepKind.Blend, processor.HiddenGroup.ID, processor.GetFinalOutputTarget(1), -1);
        Assert.Equal([Guid.Empty, Guid.Empty], last.ItemIds);
        Assert.Equal(filters.Select(step => step.Target), last.Targets);
    }

    [Fact]
    public void Key_AFinalContext_IsTheSameWithAndWithoutAPreviewItem()
    {
        var group = AddComposition(1);
        var blur = AddToTop(group, typeof(Blur));
        processor.DrawsPreview = true;
        var before = Assert.Single(processor.GetSteps(FinalContextOf(1)), step => step.Kind == RenderStepKind.Filter);

        project.PreviewItem.Value = group.ID;
        var after = Assert.Single(processor.GetSteps(FinalContextOf(1)), step => step.Kind == RenderStepKind.Filter);

        Assert.Equal($"final/1/{blur.ID}", before.Key);
        Assert.Equal(before.Key, after.Key);
        Assert.NotEqual(before.Target, after.Target);
        Assert.Equal($"preview/{blur.ID}", Assert.Single(processor.GetSteps(processor.PreviewContext), step => step.Kind == RenderStepKind.Filter).Key);

        project.PreviewItem.Value = Guid.Empty;

        Assert.Equal(before.Key, Assert.Single(processor.GetSteps(FinalContextOf(1)), step => step.Kind == RenderStepKind.Filter).Key);
    }

    [Fact]
    public void Key_AWornGroup_StaysWhenASecondGroupGetsWorn()
    {
        var wall = AddComposition(2);
        var worn = AddWornGroup();
        var blur = AddToTop(worn, typeof(Blur));
        Wear((Layer)Layers(wall)[0], worn);
        var before = Assert.Single(processor.GetSteps(-1), step => step.Kind == RenderStepKind.Filter);

        var second = AddWornGroup();
        Wear((Layer)Layers(wall)[1], second);
        var context = Assert.Single(processor.Outputs, output => ReferenceEquals(processor.GetComposable(output), worn));
        var after = Assert.Single(processor.GetSteps(context), step => step.Kind == RenderStepKind.Filter);

        Assert.Equal(-2, context);
        Assert.Equal($"worn/{worn.ID}/{blur.ID}", before.Key);
        Assert.Equal(before.Key, after.Key);
    }

    [Fact]
    public void FinalOutputs_AnOutputChange_RebuildsOnTheNextCall()
    {
        AddToRoot(typeof(Layer), 1);
        var second = AddToRoot(typeof(Layer), 2);
        processor.DrawsPreview = true;
        Assert.Equal([1, 2], processor.FinalOutputs);

        ((IComposable)second).SelectedOutput.Value = 1;

        Assert.Equal([1], processor.FinalOutputs);
        Assert.Equal(-1, processor.GetFinalOutputTarget(2));
        var steps = processor.GetSteps(FinalContextOf(1));
        Assert.Equal([RenderStepKind.Scene, RenderStepKind.Scene, RenderStepKind.Blend], KindsOf(steps));
        Assert.Equal([1], processor.FinalOutputs);
        Assert.Equal([-1, 1], processor.Outputs);
    }

    public static TheoryData<string> CaseFiles => new(StackCasesProject.Files.Keys);

    // Opens the case as the owner does: the case is saved, then loaded, so the twins get the shapes of a loaded file.
    private void LoadCase(string file)
    {
        var source = TestServiceProviderFactory.Create().GetRequiredService<Project>();
        StackCasesProject.Files[file](source);
        var saved = JsonSerializer.Serialize((ProjectModel)source.ToModel(), ProjectSerializer.Options);
        project.ApplySnapshot(JsonSerializer.Deserialize<ProjectModel>(saved, ProjectSerializer.Options));
    }

    [Theory]
    [MemberData(nameof(CaseFiles))]
    public void GetSteps_EveryCase_ReadsOnlyTargetsWrittenBefore(string file)
    {
        LoadCase(file);

        Assert.NotEmpty(processor.Outputs);
        foreach (var output in processor.Outputs)
        {
            var written = new HashSet<int>();
            var steps = processor.GetSteps(output);
            Assert.NotEmpty(steps);
            foreach (var step in steps)
            {
                Assert.True(step.Source < 0 || written.Contains(step.Source), $"Output {output}, target {step.Target} reads {step.Source}.");
                Assert.All(step.Targets, target => Assert.Contains(target, written));
                Assert.True(written.Add(step.Target), $"Output {output} writes target {step.Target} two times.");
            }
        }

        Assert.All(processor.OutputPictures, picture =>
            Assert.Contains(processor.GetSteps(picture.Output), step => step.Target == picture.Target));
    }

    [Theory]
    [MemberData(nameof(CaseFiles))]
    public void GetSteps_EveryCase_MatchesItsExpectedSteps(string file)
    {
        LoadCase(file);

        var text = RenderStepText.Of(processor, repository);

        Assert.Equal(StackCasesSteps.Files[file].ReplaceLineEndings(), text.ReplaceLineEndings());
    }

    [Fact]
    public void Changed_AChangeThatGivesTheSameList_IsNotRaised()
    {
        var composition = AddComposition(1);
        var before = processor.GetSteps(1);
        var count = 0;
        processor.Changed += () => count++;

        Layers(composition)[0].Solo.Value = true;
        var after = processor.GetSteps(1);

        Assert.Equal(0, count);
        Assert.Same(before, after);
    }

    [Fact]
    public void HiddenGroup_TwoReads_GiveTheSameObject()
    {
        Assert.Same(processor.HiddenGroup, processor.HiddenGroup);
    }

    [Fact]
    public void HiddenGroup_Read_IsNotInTheControlsOfTheRepository()
    {
        var hiddenGroup = processor.HiddenGroup;

        Assert.DoesNotContain(hiddenGroup, repository.Controls);
        Assert.Null(repository.GetControl(hiddenGroup.ID));
    }

    [Fact]
    public void HiddenGroup_Read_IsNotInTheSavedProject()
    {
        AddComposition(1);
        var hiddenGroup = processor.HiddenGroup;

        var saved = JsonSerializer.Serialize((ProjectModel)project.ToModel(), ProjectSerializer.Options);

        Assert.NotEqual(Guid.Empty, hiddenGroup.ID);
        Assert.DoesNotContain(hiddenGroup.ID.ToString(), saved, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void HiddenGroup_Read_IsVisibleNormalAndFullyOpaque()
    {
        var hiddenGroup = processor.HiddenGroup;

        Assert.False(hiddenGroup.Hidden.Value);
        Assert.False(hiddenGroup.Solo.Value);
        Assert.Equal(BlendMode.Normal, hiddenGroup.Compositing.BlendMode.Value);
        Assert.Equal(1f, hiddenGroup.Compositing.Opacity.Value);
        Assert.False(hiddenGroup.Mask.IsMask.Value);
    }
}
