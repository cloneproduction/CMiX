// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Specialized;
using CMiX.Core.Compositing;
using CMiX.Core.Modulation;
using CMiX.Core.Networking;
using CMiX.Core.Networking.Messages;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Tempo;
using CMiX.Core.Transactions;
using CMiX.Core.Undo;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using CMiX.Core.Tests.Support;
using static CMiX.Core.Tests.Support.SyncWaits;

namespace CMiX.Core.Tests.Networking
{
    // ApplySnapshot puts the model of a saved project into a project. It sends no message and writes no undo step.
    public class ProjectSnapshotTests
    {
        private static Project NewProject() => TestServiceProviderFactory.Create().GetRequiredService<Project>();

        private static Project ProjectWithThreeCompositions()
        {
            var project = NewProject();
            foreach (var name in new[] { "A", "B", "C" })
            {
                project.CompositionManager.AddItem(typeof(Composition));
                ((Composition)project.CompositionManager.SelectedItem).Name.Value = name;
            }
            return project;
        }

        private static ProjectModel Save(Project project) => (ProjectModel)project.ToModel();

        private static List<string> Names(Project project) =>
            project.CompositionManager.ManagerData.Items.Cast<Composition>().Select(c => c.Name.Value).ToList();

        private sealed class Scene
        {
            public Scene()
            {
                var provider = TestServiceProviderFactory.Create();
                Project = provider.GetRequiredService<Project>();
                Messenger = provider.GetRequiredService<ControlMessenger>();
                UndoManager = provider.GetRequiredService<UndoManager>();
                Origins = provider.GetRequiredService<ChangeOrigins>();
                Target = provider.GetRequiredService<ISyncTarget>();
                Sender = new RecordingMessageSender();
                Messenger.Register(Sender);
            }

            public Project Project { get; }
            public ControlMessenger Messenger { get; }
            public UndoManager UndoManager { get; }
            public ChangeOrigins Origins { get; }
            public ISyncTarget Target { get; }
            public RecordingMessageSender Sender { get; }

            public PrefabManager CompositionManager => Project.CompositionManager;
        }

        private static void AssertRecordsAgain(UndoManager undoManager)
        {
            var before = undoManager.StepCount;
            undoManager.Push(new EmptyUndoCommand());
            Assert.Equal(before + 1, undoManager.StepCount);
        }

        private sealed class EmptyUndoCommand : IUndoCommand
        {
            public void Execute() { }
            public void Undo() { }
        }

        private static Guid FirstCompositionId(ProjectModel model)
            => ((IItemModel)model.CompositionManager.ManagerData.Items[0]).ID;

        private static void AddAddress(Project project, string text)
        {
            var manager = project.RedisAddressRegistry.AddressManager;
            manager.AddItem(typeof(RedisAddress));
            ((RedisAddress)manager.SelectedItem).Value = text;
        }

        private static IEnumerable<string> Addresses(Project project) =>
            project.RedisAddressRegistry.Addresses.Select(address => address.Value);

        // A project and the messages it sends from now on.
        private static (Project Project, ControlMessenger Messenger, RecordingMessageSender Sender) NewRecordedProject()
        {
            var provider = TestServiceProviderFactory.Create();
            var messenger = provider.GetRequiredService<ControlMessenger>();
            var sender = new RecordingMessageSender();
            messenger.Register(sender);
            var project = provider.GetRequiredService<Project>();
            sender.Sent.Clear();
            return (project, messenger, sender);
        }

        private static ProjectModel ModelWithAddresses(params string[] texts)
        {
            var source = NewProject();
            foreach (var text in texts)
                AddAddress(source, text);
            return (ProjectModel)source.ToModel();
        }

        private static Project NewProjectWith(string text)
        {
            var project = NewProject();
            AddAddress(project, text);
            return project;
        }

        [Fact]
        public void ApplySnapshot_OfThreeCompositions_AddsThemInFileOrder()
        {
            var model = Save(ProjectWithThreeCompositions());
            var target = NewProject();

            target.ApplySnapshot(model);

            Assert.Equal(new List<string> { "A", "B", "C" }, Names(target));
        }

        [Fact]
        public void ApplySnapshot_OfASelection_SelectsTheSameComposition()
        {
            var source = ProjectWithThreeCompositions();
            source.CompositionManager.ManagerData.SelectAt(1);
            var model = Save(source);
            var target = NewProject();

            target.ApplySnapshot(model);

            Assert.Equal(1, target.CompositionManager.ManagerData.SelectedIndex);
            Assert.Same(target.CompositionManager.ManagerData.Items[1], target.CompositionManager.SelectedItem);
        }

        [Fact]
        public void ApplySnapshot_WhenTheFileHasNoSelection_LeavesNothingSelected()
        {
            var source = ProjectWithThreeCompositions();
            source.CompositionManager.ManagerData.ClearSelection();
            var model = Save(source);
            var target = NewProject();

            target.ApplySnapshot(model);

            Assert.Equal(-1, target.CompositionManager.ManagerData.SelectedIndex);
        }

        [Fact]
        public void ApplySnapshot_WhenTheSavedIndexIsOutsideTheList_LeavesNothingSelected()
        {
            var model = Save(ProjectWithThreeCompositions());
            model.CompositionManager.ManagerData.SelectedIndex = 7;
            var target = NewProject();

            target.ApplySnapshot(model);

            Assert.Equal(-1, target.CompositionManager.ManagerData.SelectedIndex);
        }

        [Fact]
        public void ApplySnapshot_OfASavedProject_RestoresTheMasterBeatAndTheName()
        {
            var source = NewProject();
            source.MasterBeat.Period.Value = 437.5f;
            source.Name.Value = "Saved project";
            var model = Save(source);
            var target = NewProject();

            target.ApplySnapshot(model);

            Assert.Equal(437.5f, target.MasterBeat.Period.Value);
            Assert.Equal("Saved project", target.Name.Value);
        }

        [Fact]
        public void ApplySnapshot_OfAProjectWithoutCompositions_LeavesNothingSelected()
        {
            var model = Save(NewProject());
            var target = NewProject();

            target.ApplySnapshot(model);

            Assert.Empty(target.CompositionManager.ManagerData.Items);
            Assert.Null(target.CompositionManager.SelectedItem);
        }

        [Fact]
        public void ApplySnapshot_OnTheTarget_SendsNothingRecordsNoUndoAndReplacesTheState()
        {
            var fixture = new Scene();
            fixture.Messenger.IsPeerGateClosed = false;
            fixture.CompositionManager.AddItem(typeof(Composition));
            fixture.Sender.Sent.Clear();

            var model = ModelWithOneComposition();
            fixture.Target.ApplySnapshot(model);

            Assert.Empty(fixture.Sender.Sent);
            Assert.False(fixture.Messenger.IsSendingBlocked);
            Assert.False(fixture.UndoManager.CanUndo);
            AssertRecordsAgain(fixture.UndoManager);
            var item = Assert.Single(fixture.CompositionManager.ManagerData.Items);
            Assert.Equal(FirstCompositionId(model), item.ID);
        }

        [Fact]
        public void ApplySnapshot_WhileSendingIsBlocked_LeavesItBlocked()
        {
            var fixture = new Scene();
            fixture.Messenger.IsPeerGateClosed = true;

            fixture.Target.ApplySnapshot(ModelWithOneComposition());

            Assert.True(fixture.Messenger.IsSendingBlocked);
            Assert.Empty(fixture.Sender.Sent);
        }

        [Fact]
        public void Apply_WithSnapshotMessage_BehavesLikeApplySnapshot()
        {
            var fixture = new Scene();
            fixture.Messenger.IsPeerGateClosed = false;
            fixture.CompositionManager.AddItem(typeof(Composition));
            fixture.Sender.Sent.Clear();

            var model = ModelWithOneComposition();
            fixture.Target.Apply(new MessageProjectSnapshot(Guid.NewGuid(), model));

            Assert.Empty(fixture.Sender.Sent);
            Assert.False(fixture.Messenger.IsSendingBlocked);
            Assert.False(fixture.UndoManager.CanUndo);
            var item = Assert.Single(fixture.CompositionManager.ManagerData.Items);
            Assert.Equal(FirstCompositionId(model), item.ID);
        }

        [Fact]
        public void ApplySnapshot_WhenTheApplyThrows_RestoresTheMessengerAndTheUndoManager()
        {
            var fixture = new Scene();
            fixture.Messenger.IsPeerGateClosed = false;

            Assert.ThrowsAny<Exception>(() => fixture.Target.ApplySnapshot(null));

            Assert.False(fixture.Messenger.IsSendingBlocked);
            AssertRecordsAgain(fixture.UndoManager);
            Assert.Empty(fixture.Sender.Sent);
        }

        [Fact]
        public void ApplySnapshot_ThatThrows_GivesTheOriginBack()
        {
            var fixture = new Scene();
            using var outer = fixture.Origins.Enter(ChangeOrigin.Peer);

            Assert.ThrowsAny<Exception>(() => fixture.Target.ApplySnapshot(null));

            Assert.Equal(ChangeOrigin.Peer, fixture.Origins.Current);
        }

        [Fact]
        public void ApplySnapshot_WithAddresses_SendsNothing()
        {
            var model = ModelWithAddresses("cmix:a");
            var (project, messenger, sender) = NewRecordedProject();
            messenger.IsPeerGateClosed = true;

            project.ApplySnapshot(model);

            Assert.Empty(sender.Sent);
            Assert.Equal(new[] { "cmix:a" }, Addresses(project));
        }

        [Fact]
        public void ApplySnapshot_OfAModelWithoutAddresses_KeepsTheID()
        {
            var project = NewProject();
            var id = project.RedisAddressRegistry.AddressManager.ManagerData.ID;

            project.ApplySnapshot(new ProjectModel());

            Assert.Equal(id, project.RedisAddressRegistry.AddressManager.ManagerData.ID);
            Assert.Empty(Addresses(project));
        }

        [Fact]
        public void Reset_OfAProjectWithAnAddress_LeavesNoAddress()
        {
            var project = NewProject();
            AddAddress(project, "cmix:a");

            project.Reset();

            Assert.Empty(Addresses(project));
        }

        [Fact]
        public void ApplySnapshot_WithAddressesAndCompositions_RestoresTheAddressesFirst()
        {
            var source = NewProjectWith("cmix:a");
            source.CompositionManager.AddItem(typeof(Composition));
            var snapshot = (ProjectModel)source.ToModel();
            var target = NewProject();
            var addressesWhenACompositionIsAdded = -1;
            target.CompositionManager.ManagerData.Items.CollectionChanged += (s, e) =>
            {
                if (e.Action == NotifyCollectionChangedAction.Add && addressesWhenACompositionIsAdded < 0)
                    addressesWhenACompositionIsAdded = target.RedisAddressRegistry.Addresses.Count();
            };

            target.ApplySnapshot(snapshot);

            Assert.Equal(1, addressesWhenACompositionIsAdded);
        }

        [Fact]
        public void ApplySnapshot_OverOldAddresses_ReplacesThem()
        {
            var project = NewProject();
            AddAddress(project, "cmix:old");
            var snapshot = (ProjectModel)NewProjectWith("cmix:new").ToModel();

            project.ApplySnapshot(snapshot);

            Assert.Equal(new[] { "cmix:new" }, Addresses(project));
        }
    }
}
