// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.Json;
using CMiX.Core.BaseControls;
using CMiX.Core.Compositing;
using CMiX.Core.Networking;
using CMiX.Core.Networking.Messages;
using CMiX.Core.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing.Filters;

namespace CMiX.Core.Tests
{
    // A peer can get the same message two times. The second apply must not change the project.
    public class MessageApplyTwiceTests
    {
        // The kinds that are not safe to apply twice today, with the reason.
        internal static readonly HashSet<string> UnsafeKinds = new(StringComparer.Ordinal)
        {
            // A move gives two indexes. A second apply moves the item again.
            nameof(MessageMoveItem),
        };

        private sealed class Scene
        {
            public ISyncTarget Target { get; init; } = null!;
            public Project Project { get; init; } = null!;

            public Guid ListID => Project.CompositionManager.ManagerData.ID;
            public Composition CompositionAt(int index) => (Composition)Project.CompositionManager.ManagerData.Items[index];
        }

        // The target builds the project, so the target comes first. The list holds three compositions.
        private static Scene CreateScene()
        {
            var provider = TestServiceProviderFactory.Create();
            var target = provider.GetRequiredService<ISyncTarget>();
            var project = provider.GetRequiredService<Project>();
            for (var i = 0; i < 3; i++)
                project.CompositionManager.AddItem(typeof(Composition));
            provider.GetRequiredService<ControlRegistry>().ActivateAll();
            return new Scene { Target = target, Project = project };
        }

        private static IControlModel NewCompositionModel()
        {
            var project = TestServiceProviderFactory.Create().GetRequiredService<Project>();
            project.CompositionManager.AddItem(typeof(Composition));
            return project.CompositionManager.ManagerData.Items[0].ToModel();
        }

        private static ProjectModel NewProjectModel()
        {
            var provider = TestServiceProviderFactory.Create();
            var target = provider.GetRequiredService<ISyncTarget>();
            provider.GetRequiredService<Project>().CompositionManager.AddItem(typeof(Composition));
            return target.Capture();
        }

        private static readonly Dictionary<string, Func<Scene, IMessage>> Messages = new(StringComparer.Ordinal)
        {
            [nameof(MessageAddItem)] = scene => new MessageAddItem(scene.ListID, NewCompositionModel(), 1),
            [nameof(MessageRemoveItem)] = scene => new MessageRemoveItem(scene.ListID, scene.CompositionAt(1).ID, 0),
            [nameof(MessageMoveItem)] = scene => new MessageMoveItem(scene.ListID, 0, 2),
            [nameof(MessageSelectItem)] = scene => new MessageSelectItem(scene.ListID, scene.CompositionAt(0).ID, 0),
            [nameof(MessageClearSelection)] = scene => new MessageClearSelection(scene.ListID),
            [nameof(MessageValueChanged)] = scene =>
            {
                var output = scene.CompositionAt(0).SelectedOutputMappingID;
                return new MessageValueChanged(output.ID, new GenericValueModel<Guid>(Guid.NewGuid()) { ID = output.ID });
            },
            [nameof(MessageSetPresetName)] = scene =>
            {
                var filters = scene.CompositionAt(0).TextureModifierManager;
                filters.AddItem(typeof(Mosaic));
                return new MessageSetPresetName(filters.ManagerData.ID, filters.SelectedItem.ID, "Dots");
            },
            [nameof(MessageProjectSnapshot)] = _ => new MessageProjectSnapshot(Guid.NewGuid(), NewProjectModel()),
        };

        public static TheoryData<string> MessageKinds()
        {
            var data = new TheoryData<string>();
            foreach (var kind in Messages.Keys.Where(kind => !UnsafeKinds.Contains(kind)))
                data.Add(kind);
            return data;
        }

        private static string Json(Project project) =>
            JsonSerializer.Serialize(project.ToModel(), typeof(IControlModel), ProjectSerializer.Options);

        [Theory, MemberData(nameof(MessageKinds))]
        public void Apply_TheSameMessageTwice_GivesTheSameProject(string kind)
        {
            var scene = CreateScene();
            var message = Messages[kind](scene);
            var before = Json(scene.Project);

            scene.Target.Apply(message);
            var once = Json(scene.Project);
            scene.Target.Apply(message);
            var twice = Json(scene.Project);

            Assert.NotEqual(before, once);
            Assert.Equal(once, twice);
        }
    }
}
