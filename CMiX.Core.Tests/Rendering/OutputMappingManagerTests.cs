using CMiX.Core.Compositing;
using CMiX.Core.Persistence;
using CMiX.Core.Rendering;
using CMiX.Core.Tests.Support;
using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Networking.Messages;
using CMiX.Foundation.Undo;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests.Rendering;

public class OutputMappingManagerTests : IDisposable
{
    private readonly TempFolder _tempDir = TempFolder.Create("outputmapping");
    private string _directory => _tempDir.Path;

    public void Dispose() => _tempDir.Dispose();

    [Fact]
    public void SaveThenLoad_OfASlot_KeepsItsValues()
    {
        var provider1 = TestServiceProviderFactory.Create();
        var project1 = provider1.GetRequiredService<Project>();
        project1.OutputMappingManager.Items[3].Resolution.X.Value = 640;
        project1.OutputMappingManager.Items[3].Name.Value = "Renamed";

        var path = Path.Combine(_directory, "roundtrip.cmix");
        var model = (ProjectModel)project1.ToModel();
        ProjectSerializer.Save(model, path);
        var loadedModel = ProjectSerializer.Load(path);

        var provider2 = TestServiceProviderFactory.Create();
        var project2 = provider2.GetRequiredService<Project>();
        project2.FromModel(loadedModel);

        Assert.Equal(640, project2.OutputMappingManager.Items[3].Resolution.X.Value);
        Assert.Equal("Renamed", project2.OutputMappingManager.Items[3].Name.Value);
    }

    [Fact]
    public void Create_ANewManager_RecordsNoUndoStepAndSendsNothing()
    {
        var provider = TestServiceProviderFactory.Create();
        var sender = new RecordingMessageSender();
        provider.GetRequiredService<ControlMessenger>().Register(sender);

        provider.GetRequiredService<Project>();

        Assert.Equal(0, provider.GetRequiredService<UndoManager>().StepCount);
        Assert.Empty(sender.Sent);
    }

    [Fact]
    public void Create_ANewManager_HasTheDefaultNamesAndResolutions()
    {
        var provider = TestServiceProviderFactory.Create();
        var manager = provider.GetRequiredService<Project>().OutputMappingManager;

        for (int i = 0; i < OutputMappingManager.SlotCount; i++)
        {
            var slot = manager.Items[i];
            Assert.Equal($"Output {i + 1}", slot.Name.Value);
            Assert.Equal(1920, slot.Resolution.X.Value);
            Assert.Equal(1080, slot.Resolution.Y.Value);
            Assert.Equal((TexcoordSemantic)i, slot.TexcoordSemantic.Value);
        }
    }

    [Theory]
    [InlineData(0, "Output 1")]
    [InlineData(OutputMappingManager.SlotCount - 1, "Output 9")]
    public void DefaultNameOf_AnIndex_GivesTheNumberFromOne(int index, string expected)
    {
        Assert.Equal(expected, OutputMappingManager.DefaultNameOf(index));
    }

    // A reset gives every slot the values of a new project. The slot instances stay.
    [Fact]
    public void Reset_OfTheManager_RestoresTheDefaultsAndKeepsTheInstances()
    {
        var provider = TestServiceProviderFactory.Create();
        var manager = provider.GetRequiredService<Project>().OutputMappingManager;
        var slot3 = manager.Items[3];
        slot3.Name.Value = "LeftWall";
        slot3.Resolution.X.Value = 3840;

        manager.Reset();

        Assert.Same(slot3, manager.Items[3]);
        Assert.Equal("Output 4", slot3.Name.Value);
        Assert.Equal(1920, slot3.Resolution.X.Value);
        Assert.Equal(1080, slot3.Resolution.Y.Value);
        Assert.Same(manager.Items[0], manager.SelectedItem);
    }
}
