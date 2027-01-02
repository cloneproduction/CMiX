// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Xml.Linq;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Tempo;
using CMiX.Core.Tests.Support;
using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.LiveValues;
using Microsoft.Extensions.DependencyInjection;
using VL.Lib.Collections;
using VL.Serialization.MessagePack;
using Xunit;

namespace CMiX.Core.Tests.Networking.LiveValues;

// Sends a message with each name of the engine patch, and pins that the reader of the Studio finds it.
public sealed class EngineMessageNamesTests : IAsyncLifetime
{
    private const string PatchPath = "CMiX.Engine/CMiX_ENGINE.Definitions.vl";
    private const string Prefix = "cmix:test:names";
    private static readonly Guid ModulatorID = Guid.Parse("0A1B2C3D-4E5F-6071-8293-A4B5C6D7E8F9");

    private readonly FakeTimeProvider _time = new();
    private readonly FakeLatestMessages _messages = new();
    private readonly SyncPeer _peer = SyncWaits.CreatePeer(new RecordingSyncTarget(), new InMemorySyncStore());
    private readonly EngineMessageReader _reader;

    public EngineMessageNamesTests()
    {
        var engineMessages = new EngineMessages(_messages, _time);
        engineMessages.Attach(_peer);
        _peer.Start(SyncWaits.Options("A") with { KeyPrefix = Prefix });
        _reader = new EngineMessageReader(engineMessages, _time);
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        _peer.Stop();
        await _peer.Stopped;
    }

    [Theory]
    [InlineData("LFOModulator")]
    [InlineData("StepModulator")]
    [InlineData("CurveModulator")]
    public void PlayheadOf_TheNamesOfAModulatorPatch_IsThePlayhead(string modulator)
    {
        var names = MessageNamesOf(modulator);
        var payload = MessagePackSerialization.Serialize(Spread.Create(0.25, 3.0)).ToArray();
        foreach (var name in names)
            Receive($"{name}:{ModulatorID}", payload);

        var playhead = new ModulatorPlayheadReader(_reader).PlayheadOf(ModulatorID);

        Assert.True(playhead is not null, $"The Studio finds no playhead in the messages of the patch {modulator}: {TextOf(names)}.");
    }

    [Fact]
    public void Beats_TheNamesOfTheSyncPatch_IsTheBeats()
    {
        var names = MessageNamesOf("Sync");
        var payload = MessagePackSerialization.Serialize(1260.25).ToArray();
        foreach (var name in names)
            Receive(name, payload);

        var masterBeat = TestServiceProviderFactory.Create().GetRequiredService<MasterBeat>();
        var beats = new MasterBeatReader(_reader, masterBeat).Beats();

        Assert.True(beats is not null, $"The Studio finds no beats in the messages of the patch Sync: {TextOf(names)}.");
    }

    private void Receive(string name, byte[] payload) =>
        _messages.Set($"{Prefix}:engine:{name}", new LatestMessage(payload, _time.Now));

    private static string TextOf(IReadOnlyList<string> names)
    {
        if (names.Count == 0)
            return "no name";

        return string.Join(", ", names.Select(name => $"\"{name}\""));
    }

    // The text of each IOBox that has a link to the pin Name of a Create node of EngineMessage.
    private static IReadOnlyList<string> MessageNamesOf(string className)
    {
        var patch = ClassPatch(className);
        var namePins = patch.Descendants("Node").Where(IsCreateMessage).Select(NamePinID).ToHashSet();
        var linkedIDs = patch.Descendants("Link")
            .Select(link => Text(link, "Ids").Split(','))
            .Where(ids => namePins.Contains(ids[^1]))
            .Select(ids => ids[0])
            .ToHashSet();

        return patch.Descendants("Pad")
            .Where(pad => Text(pad, "isIOBox") == "true" && linkedIDs.Contains(Text(pad, "Id")))
            .Select(pad => Text(pad, "Value"))
            .ToList();
    }

    private static XElement ClassPatch(string className)
    {
        var document = XDocument.Load(Path.Combine(RepositoryRoot.Find(), PatchPath));
        return Assert.Single(document.Descendants("Node"), node => Text(node, "Name") == className && IsClass(node));
    }

    private static bool IsCreateMessage(XElement node)
    {
        return Text(ReferenceOf(node), "LastCategoryFullName") == "CMiX.Engine.Networking.EngineMessage"
            && ChoicesOf(node).Any(choice => Text(choice, "Kind") == "OperationCallFlag" && Text(choice, "Name") == "Create");
    }

    private static bool IsClass(XElement node) => ChoicesOf(node).Any(choice => Text(choice, "Kind") == "ClassDefinition");

    private static IEnumerable<XElement> ChoicesOf(XElement node) => ReferenceOf(node)?.Elements("Choice") ?? [];

    private static string NamePinID(XElement node) =>
        Text(node.Elements("Pin").Single(pin => Text(pin, "Name") == "Name"), "Id");

    private static XElement ReferenceOf(XElement node) =>
        node.Elements().FirstOrDefault(element => element.Name.LocalName == "NodeReference");

    private static string Text(XElement element, string attribute) => (string)element?.Attribute(attribute);
}
