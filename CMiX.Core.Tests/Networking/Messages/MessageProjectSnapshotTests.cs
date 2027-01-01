// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.Json;
using CMiX.Core.Compositing;
using CMiX.Core.Persistence;
using CMiX.Core.Tests.Support;
using CMiX.Foundation;
using CMiX.Foundation.Networking.Messages;
using Microsoft.Extensions.DependencyInjection;
using VL.Serialization.MessagePack;
using Xunit;

namespace CMiX.Core.Tests.Networking.Messages;

// The sync encodes the snapshot of a project through IControlModel. The decode gives the same ProjectModel back.
public class MessageProjectSnapshotTests
{
    private static ProjectModel ModelOfAProject()
    {
        var project = TestServiceProviderFactory.Create().GetRequiredService<Project>();
        foreach (var name in new[] { "A", "B" })
        {
            project.CompositionManager.Edits.AddItem(typeof(Composition));
            ((Composition)project.CompositionManager.SelectedItem).Name.Value = name;
        }
        return (ProjectModel)project.ToModel();
    }

    private static string Json(IControlModel model) =>
        JsonSerializer.Serialize(model, typeof(IControlModel), ProjectSerializer.Options);

    [Fact]
    public void Serialize_ThroughTheInterface_DecodesToAnEqualProjectModel()
    {
        var model = ModelOfAProject();

        var bytes = MessagePackSerialization.Serialize<IControlModel>(model);
        var read = MessagePackSerialization.Deserialize<IControlModel>(new ReadOnlyMemory<byte>(bytes));

        var readModel = Assert.IsType<ProjectModel>(read);
        Assert.Equal(Json(model), Json(readModel));
    }

    [Fact]
    public void Serialize_ThroughTheInterface_GivesOtherBytesThanThroughProjectModel()
    {
        var model = ModelOfAProject();

        var concrete = MessagePackSerialization.Serialize<ProjectModel>(model);
        var throughInterface = MessagePackSerialization.Serialize<IControlModel>(model);

        Assert.NotEqual(concrete, throughInterface);
    }

    [Fact]
    public void Envelope_OfASnapshot_ComesBackWithAnEqualProjectModel()
    {
        var model = ModelOfAProject();
        var envelope = MessageEnvelope.Of("peer", new MessageProjectSnapshot(Guid.NewGuid(), model));

        var read = MessagePackSerialization.Deserialize<MessageEnvelope>(
            new ReadOnlyMemory<byte>(MessagePackSerialization.Serialize(envelope)));

        var snapshot = Assert.IsType<MessageProjectSnapshot>(read.Payload);
        var readModel = Assert.IsType<ProjectModel>(snapshot.Model);
        Assert.Equal(Json(model), Json(readModel));
    }
}
