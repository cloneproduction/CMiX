using CMiX.Core.Compositing;
using CMiX.Core.Entities;
using CMiX.Core.Modulation;
using CMiX.Core.Persistence;
using CMiX.Core.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests.Persistence;

public class ProjectStateHashTests
{
    private static Project NewProject() => TestServiceProviderFactory.Create().GetRequiredService<Project>();

    [Fact]
    public void Compute_OfTheModelOfAProject_GivesTheHashOfTheProject()
    {
        var project = NewProject();
        project.CompositionManager.Edits.AddItem(typeof(Composition));

        Assert.Equal(ProjectStateHash.Compute(project), ProjectStateHash.Compute((ProjectModel)project.ToModel()));
    }

    [Fact]
    public void Compute_OfTwoNewProjects_GivesTheSameHash()
    {
        Assert.Equal(ProjectStateHash.Compute(NewProject()), ProjectStateHash.Compute(NewProject()));
    }

    [Fact]
    public void ComputeWithoutSelection_AfterAChangeOfThePreviewItem_GivesTheSameHash()
    {
        var project = NewProject();
        project.CompositionManager.Edits.AddItem(typeof(Composition));
        var before = ProjectStateHash.ComputeWithoutSelection(project);

        project.PreviewItem.Value = project.CompositionManager.ManagerData.Items[0].ID;

        Assert.Equal(before, ProjectStateHash.ComputeWithoutSelection(project));
        Assert.Equal(before, ProjectStateHash.ComputeWithoutSelection((ProjectModel)project.ToModel()));
        Assert.NotEqual(Guid.Empty, ((ProjectModel)project.ToModel()).PreviewItem.Value);
    }

    // The sync compares with this hash, and the preview item travels to the engine.
    [Fact]
    public void Compute_AfterAChangeOfThePreviewItem_GivesAnotherHash()
    {
        var project = NewProject();
        project.CompositionManager.Edits.AddItem(typeof(Composition));
        var before = ProjectStateHash.Compute(project);

        project.PreviewItem.Value = project.CompositionManager.ManagerData.Items[0].ID;

        Assert.NotEqual(before, ProjectStateHash.Compute(project));
    }

    // The sync compares with this hash, and the selection of a list travels to the engine.
    [Fact]
    public void Compute_AfterASelectionInAList_GivesAnotherHash()
    {
        var project = ProjectWithTwoCompositions();
        var before = ProjectStateHash.Compute(project);

        project.CompositionManager.SelectAt(0);

        Assert.NotEqual(before, ProjectStateHash.Compute(project));
    }

    [Fact]
    public void ComputeWithoutSelection_AfterASelectionInAList_GivesTheSameHash()
    {
        var project = ProjectWithTwoCompositions();
        var before = ProjectStateHash.ComputeWithoutSelection(project);

        project.CompositionManager.SelectAt(0);

        Assert.Equal(before, ProjectStateHash.ComputeWithoutSelection(project));
        Assert.Equal(before, ProjectStateHash.ComputeWithoutSelection((ProjectModel)project.ToModel()));
        Assert.Equal(0, ((ProjectModel)project.ToModel()).CompositionManager.ManagerData.SelectedIndex);
    }

    [Fact]
    public void ComputeWithoutSelection_AfterAnEdit_GivesAnotherHash()
    {
        var project = ProjectWithTwoCompositions();
        var before = ProjectStateHash.ComputeWithoutSelection(project);

        project.OutputMappingManager.Items[0].Resolution.X.Value = 640;

        Assert.NotEqual(before, ProjectStateHash.ComputeWithoutSelection(project));
    }

    // The second composition is the selected one.
    private static Project ProjectWithTwoCompositions()
    {
        var project = NewProject();
        project.CompositionManager.Edits.AddItem(typeof(Composition));
        project.CompositionManager.Edits.AddItem(typeof(Composition));
        return project;
    }

    [Fact]
    public void Compute_AfterAnEdit_GivesAnotherHash()
    {
        var project = NewProject();
        var before = ProjectStateHash.Compute(project);

        project.OutputMappingManager.Items[0].Resolution.X.Value = 640;

        Assert.NotEqual(before, ProjectStateHash.Compute(project));
    }

    // A model property that nothing writes gets new IDs on every save, and the project then always counts as changed.
    [Theory]
    [InlineData(typeof(Entity))]
    [InlineData(typeof(FullscreenQuad))]
    [InlineData(typeof(TextEntity))]
    [InlineData(typeof(CMiX.Core.Rendering.Cameras.Camera))]
    [InlineData(typeof(CMiX.Core.Rendering.Lights.LightEntity))]
    public void Compute_AProjectWithAnItemOfEachKind_HashesTheSameTwice(Type kind)
    {
        var project = NewProject();
        project.CompositionManager.Edits.AddItem(typeof(Composition));
        var composition = (Composition)project.CompositionManager.SelectedItem;
        composition.LayerManager.Edits.AddItem(typeof(Layer));
        var layer = (Layer)composition.LayerManager.SelectedItem;
        if (kind == typeof(CMiX.Core.Rendering.Cameras.Camera))
            layer.CameraManager.Edits.AddItem(kind);
        else if (kind == typeof(CMiX.Core.Rendering.Lights.LightEntity))
            layer.LightManager.Edits.AddItem(kind);
        else
            layer.ModelEntityManager.Edits.AddItem(kind);

        Assert.Equal(ProjectStateHash.Compute(project), ProjectStateHash.Compute(project));
    }

    [Fact]
    public void Compute_AfterARedisAddressIsAdded_GivesAnotherHash()
    {
        var project = NewProject();
        var before = ProjectStateHash.Compute(project);

        var manager = project.RedisAddressRegistry.AddressManager;
        manager.Edits.AddItem(typeof(RedisAddress));
        ((RedisAddress)manager.SelectedItem).Value = "cmix:a";

        Assert.NotEqual(before, ProjectStateHash.Compute(project));
    }
}
