// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.Json;
using System.Text.Json.Nodes;
using CMiX.Core.Compositing;
using CMiX.Core.Networking;
using CMiX.Core.Networking.Messages;
using CMiX.Core.Persistence;
using CMiX.Core.Prefabs;
using CMiX.Core.Undo;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using CMiX.Core.Tests.Support;

namespace CMiX.Core.Tests
{
    public class PrefabServiceTests
    {
        private sealed class Fixture
        {
            public Project Project { get; init; }
            public Composition Composition { get; init; }
            public UndoManager UndoManager { get; init; }
            public RecordingMessageSender Sender { get; init; }

            public PrefabService PrefabService => Composition.PrefabService;
        }

        private static Fixture Create()
        {
            var provider = TestServiceProviderFactory.Create();
            var project = provider.GetRequiredService<Project>();
            project.CompositionManager.AddItem(typeof(Composition));
            var undoManager = provider.GetRequiredService<UndoManager>();
            undoManager.Clear();
            var sender = new RecordingMessageSender();
            provider.GetRequiredService<ControlMessenger>().Register(sender);
            return new Fixture
            {
                Project = project,
                Composition = (Composition)project.CompositionManager.ManagerData.SelectedItem,
                UndoManager = undoManager,
                Sender = sender,
            };
        }

        [Fact]
        public void FromModel_OfToModel_KeepsSolo()
        {
            var fixture = Create();
            fixture.PrefabService.Solo.Value = true;
            var model = (PrefabServiceModel)fixture.PrefabService.ToModel();

            var loaded = Create().PrefabService;
            loaded.FromModel(model);

            Assert.True(loaded.Solo.Value);
            Assert.Equal(fixture.PrefabService.Solo.ID, loaded.Solo.ID);
        }

        [Fact]
        public void FromModel_AProjectWithoutTheSoloKey_LoadsWithNoSolo()
        {
            var fixture = Create();
            fixture.PrefabService.Solo.Value = true;
            var json = JsonNode.Parse(JsonSerializer.Serialize((ProjectModel)fixture.Project.ToModel(), ProjectSerializer.Options));
            Assert.True(RemoveSolo(json) > 0);

            var model = JsonSerializer.Deserialize<ProjectModel>(json.ToJsonString(), ProjectSerializer.Options);
            var loaded = TestServiceProviderFactory.Create().GetRequiredService<Project>();
            loaded.FromModel(model);

            var composition = (Composition)Assert.Single(loaded.CompositionManager.ManagerData.Items);
            Assert.Equal(fixture.Composition.ID, composition.ID);
            Assert.False(composition.PrefabService.Solo.Value);
        }

        [Fact]
        public void Solo_SetWhenActive_SendsTheValueAndRecordsNoUndoStep()
        {
            var fixture = Create();

            fixture.PrefabService.Solo.Value = true;

            Assert.False(fixture.UndoManager.CanUndo);
            var message = Assert.IsType<MessageValueChanged>(Assert.Single(fixture.Sender.Sent));
            Assert.Equal(fixture.PrefabService.Solo.ID, message.ID);
        }

        [Fact]
        public void Visibility_SetWhenActive_SendsTheValueAndRecordsOneUndoStep()
        {
            var fixture = Create();

            fixture.PrefabService.Visibility.Value = true;

            Assert.Equal(1, fixture.UndoManager.StepCount);
            var message = Assert.IsType<MessageValueChanged>(Assert.Single(fixture.Sender.Sent));
            Assert.Equal(fixture.PrefabService.Visibility.ID, message.ID);
        }

        // Removes every Solo key of the tree and gives the count.
        private static int RemoveSolo(JsonNode node)
        {
            var count = 0;
            if (node is JsonObject obj)
            {
                if (obj.Remove("Solo")) count++;
                foreach (var (_, child) in obj)
                    count += RemoveSolo(child);
            }
            else if (node is JsonArray array)
            {
                foreach (var child in array)
                    count += RemoveSolo(child);
            }

            return count;
        }
    }
}
