// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Entities;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Prefabs.Visibility;
using CMiX.Core.Rendering.Cameras;
using CMiX.Core.Rendering.RenderSteps;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing.Sources;
using CMiX.Foundation;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests.Rendering.RenderSteps;

public class RenderStepWatcherTests
{
    private readonly Project project;
    private readonly VisibilityProcessor visibility;
    private readonly Composition group;
    private readonly Layer scene;
    private readonly Entity entity;
    private int raised;

    public RenderStepWatcherTests()
    {
        var provider = TestServiceProviderFactory.Create();
        project = provider.GetRequiredService<Project>();
        visibility = provider.GetRequiredService<VisibilityProcessor>();
        provider.GetRequiredService<RenderStepWatcher>().Changed += () => raised++;

        group = (Composition)Add(((IStack)project).Stack, typeof(Composition));
        scene = (Layer)Add(((IStack)group).Stack, typeof(Layer));
        entity = (Entity)Add(scene.ModelEntityManager, typeof(Entity));
    }

    private PrefabManager Textures => entity.Texture.DiffuseTexture.TextureManager;

    private static IPrefab Add(PrefabManager list, Type type)
    {
        IPrefab added = null;
        list.Edits.AddItem(type, item => added = (IPrefab)item);
        return added;
    }

    private bool Raises(Action change)
    {
        var before = raised;
        change();
        return raised > before;
    }

    private void AssertFollowsTheItems(PrefabManager list, Type type)
    {
        IPrefab added = null;
        Assert.True(Raises(() => added = Add(list, type)));
        Add(list, type);

        // Only the subscription to the list sees a move.
        Assert.True(Raises(() => list.Edits.MoveItem(0, 1)));
        Assert.True(Raises(() => added.Hidden.Value = true));
        Assert.True(Raises(() => list.Edits.RemoveItem(added)));
    }

    [Fact]
    public void Changed_AnEntityAddedMovedHiddenAndRemoved_IsRaised() => AssertFollowsTheItems(scene.ModelEntityManager, typeof(Entity));

    [Fact]
    public void Changed_AWornTextureAddedMovedHiddenAndRemoved_IsRaised() => AssertFollowsTheItems(Textures, typeof(CheckerBoard));

    [Fact]
    public void Changed_ASceneAddedMovedHiddenAndRemoved_IsRaised() => AssertFollowsTheItems(((IStack)group).Stack, typeof(Layer));

    [Fact]
    public void Changed_TheStackIsHidden_IsRaised() => Assert.True(Raises(() => ((IStack)group).Stack.Hidden.Value = true));

    [Fact]
    public void Changed_TheEntityListIsHidden_IsRaised() => Assert.True(Raises(() => scene.ModelEntityManager.Hidden.Value = true));

    [Fact]
    public void Changed_TheWornTextureListIsHidden_IsRaised() => Assert.True(Raises(() => Textures.Hidden.Value = true));

    [Fact]
    public void Changed_AnOutputChange_IsRaised() => Assert.True(Raises(() => group.SelectedOutput.Value = 2));

    [Fact]
    public void Changed_APreviewItemChange_IsRaised() => Assert.True(Raises(() => project.PreviewItem.Value = scene.ID));

    // The watch does not listen to a list of cameras, and the hold keeps the visibility silent.
    [Fact]
    public void Changed_AControlEntersAndLeavesTheProject_IsRaised()
    {
        using var hold = visibility.Hold();
        IPrefab camera = null;

        Assert.True(Raises(() => camera = Add(scene.CameraManager, typeof(Camera))));
        Assert.True(Raises(() => scene.CameraManager.Edits.RemoveItem(camera)));
    }

    [Fact]
    public void Changed_AControlEntersAndLeavesASecondList_IsRaised()
    {
        var second = (Layer)Add(((IStack)group).Stack, typeof(Layer));
        var camera = Add(scene.CameraManager, typeof(Camera));
        using var hold = visibility.Hold();

        Assert.True(Raises(() => second.CameraManager.Edits.AddExistingItem(camera)));
        Assert.True(Raises(() => second.CameraManager.Edits.RemoveItem(camera)));
    }

    [Fact]
    public void Changed_AControlThatLeftTheProjectChanges_IsNotRaised()
    {
        Add(((IStack)group).Stack, typeof(Layer));
        Add(scene.ModelEntityManager, typeof(Entity));
        Add(Textures, typeof(CheckerBoard));
        Add(Textures, typeof(CheckerBoard));
        scene.ModelEntityManager.Edits.RemoveItem(entity);
        ((IStack)group).Stack.Edits.RemoveItem(scene);
        ((IStack)project).Stack.Edits.RemoveItem(group);

        PrefabManager[] lists = [Textures, scene.ModelEntityManager, ((IStack)group).Stack];
        foreach (var list in lists)
        {
            Assert.False(Raises(() => list.Hidden.Value = true));
            Assert.False(Raises(() => list.ManagerData.Items.Insert(0, entity)));
        }

        Assert.False(Raises(() => scene.SelectedOutput.Value = 2));
        Assert.False(Raises(() => group.SelectedOutput.Value = 2));
    }
}
