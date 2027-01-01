// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.Json;
using CMiX.Core.Compositing;
using CMiX.Core.Factories;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Persistence;
using CMiX.Core.Tests.Support;
using CMiX.Foundation;
using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Networking.Messages;
using Microsoft.Extensions.DependencyInjection;
using VL.Serialization.MessagePack;
using Xunit;

namespace CMiX.Core.Tests.Networking.Messages;

public class MessageEnvelopeTests
{
    private static string Json(IControlModel model) =>
        JsonSerializer.Serialize(model, typeof(IControlModel), ProjectSerializer.Options);

    [Fact]
    public void Envelope_OfATransaction_ComesBackTheSame()
    {
        var project = TestServiceProviderFactory.Create().GetRequiredService<Project>();
        project.CompositionManager.Edits.AddItem(typeof(Composition));
        var listID = project.CompositionManager.ManagerData.ID;
        var value = new MessageValueChanged(Guid.NewGuid(), new GenericValueModel<float>(0.25f));
        var add = new MessageAddItem(listID, project.CompositionManager.ManagerData.Items[0].ToModel(), 1);
        var remove = new MessageRemoveItem(listID, Guid.NewGuid(), -1);
        var envelope = MessageEnvelope.Of("peer", new MessageTransaction(ManagerIDs.Project, [value, add, remove]));

        var read = MessagePackSerialization.Deserialize<MessageEnvelope>(
            new ReadOnlyMemory<byte>(MessagePackSerialization.Serialize(envelope)));

        Assert.Equal((envelope.SenderID, envelope.MessageID, envelope.Protocol), (read.SenderID, read.MessageID, read.Protocol));
        var transaction = Assert.IsType<MessageTransaction>(read.Payload);
        Assert.Equal(ManagerIDs.Project, transaction.ID);
        Assert.Collection(transaction.Messages,
            message =>
            {
                var readValue = Assert.IsType<MessageValueChanged>(message);
                Assert.Equal(value.ID, readValue.ID);
                Assert.Equal(Json(value.Value), Json(readValue.Value));
            },
            message =>
            {
                var readAdd = Assert.IsType<MessageAddItem>(message);
                Assert.Equal((add.ID, add.SelectedIndex), (readAdd.ID, readAdd.SelectedIndex));
                Assert.Equal(Json(add.Model), Json(readAdd.Model));
            },
            message => Assert.Equal(remove, message));
    }

    [Fact]
    public void Envelope_OfAClosedModifier_ComesBackClosed()
    {
        var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();
        var modifier = (TranslateModifier)factory.Create(typeof(TranslateModifier));
        modifier.IsExpanded = false;
        var envelope = MessageEnvelope.Of("peer", new MessageAddItem(Guid.NewGuid(), modifier.ToModel(), 0));

        var read = MessagePackSerialization.Deserialize<MessageEnvelope>(
            new ReadOnlyMemory<byte>(MessagePackSerialization.Serialize(envelope)));

        var add = Assert.IsType<MessageAddItem>(read.Payload);
        Assert.False(Assert.IsType<TranslateModifierModel>(add.Model).IsExpanded);
    }
}
