// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Networking;
using CMiX.Foundation.Networking.Messages;
using Xunit;

namespace CMiX.Core.Tests.Networking.Messages;

public class MessageNamesTests
{
    // MessagePack writes the full name of a message, the name of its assembly and its members on the wire.
    // A change of this list changes the wire: raise SyncProtocol.Version in the same commit.
    private static readonly string[] Shapes =
    [
        "CMiX.Foundation, CMiX.Foundation.Networking.Messages.MessageAddItem: System.Guid ID, CMiX.Foundation.IControlModel Model, System.Int32 SelectedIndex",
        "CMiX.Foundation, CMiX.Foundation.Networking.Messages.MessageClearSelection: System.Guid ID",
        "CMiX.Foundation, CMiX.Foundation.Networking.Messages.MessageEnvelope: System.Guid MessageID, CMiX.Foundation.Networking.Messages.IMessage Payload, System.Int32 Protocol, System.String SenderID",
        "CMiX.Foundation, CMiX.Foundation.Networking.Messages.MessageMoveItem: System.Guid ID, System.Int32 NewIndex, System.Int32 OldIndex",
        "CMiX.Foundation, CMiX.Foundation.Networking.Messages.MessageOnClick: System.Guid ID",
        "CMiX.Foundation, CMiX.Foundation.Networking.Messages.MessageProjectSnapshot: System.Guid ID, CMiX.Foundation.IControlModel Model",
        "CMiX.Foundation, CMiX.Foundation.Networking.Messages.MessageRemoveItem: System.Guid ID, System.Guid ModelID, System.Int32 SelectedIndex",
        "CMiX.Foundation, CMiX.Foundation.Networking.Messages.MessageSelectItem: System.Guid ControlID, System.Guid ID, System.Int32 Index",
        "CMiX.Foundation, CMiX.Foundation.Networking.Messages.MessageTransaction: System.Guid ID, System.Collections.Generic.IReadOnlyList`1[CMiX.Foundation.Networking.Messages.IMessage] Messages",
        "CMiX.Foundation, CMiX.Foundation.Networking.Messages.MessageValueChanged: System.Guid ID, CMiX.Foundation.IControlModel Value",
    ];

    private static bool IsOnTheWire(Type type) =>
        type == typeof(MessageEnvelope) || (typeof(IMessage).IsAssignableFrom(type) && !type.IsInterface);

    private static string ShapeOf(Type type)
    {
        var members = type.GetProperties().OrderBy(property => property.Name, StringComparer.Ordinal)
            .Select(property => $"{property.PropertyType} {property.Name}");
        return $"{type.Assembly.GetName().Name}, {type.FullName}: {string.Join(", ", members)}";
    }

    [Fact]
    public void Shape_OfEachTypeOnTheWire_IsTheShapeOfTheProtocol()
    {
        var shapes = typeof(IMessage).Assembly.GetTypes().Concat(typeof(ProjectSyncTarget).Assembly.GetTypes())
            .Where(IsOnTheWire)
            .Select(ShapeOf)
            .Order(StringComparer.Ordinal)
            .ToArray();

        Assert.True(Shapes.SequenceEqual(shapes),
            $"The types on the wire changed. Raise SyncProtocol.Version, then write this list:{Environment.NewLine}{string.Join(Environment.NewLine, shapes)}");
    }
}
