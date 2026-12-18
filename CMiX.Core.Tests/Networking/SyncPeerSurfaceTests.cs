// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Concurrent;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Reflection;
using System.Windows.Input;
using CMiX.Core.Networking;
using CMiX.Core.Networking.Messages;
using CMiX.Core.Networking.Status;
using CMiX.Core.Networking.Store;
using CMiX.Core.Tests.Support;
using Xunit;
using static CMiX.Core.Tests.Support.SyncWaits;

namespace CMiX.Core.Tests.Networking
{
    // The public members of SyncPeer. The vvvv patch and the bindings of the Studio use them by name.
    public class SyncPeerSurfaceTests
    {
        private const BindingFlags Declared = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

        private static readonly Dictionary<string, Type> Properties = new()
        {
            ["AppliedMessages"] = typeof(long),
            ["CanPull"] = typeof(bool),
            ["CompactionDelay"] = typeof(TimeSpan),
            ["CompactionEnabled"] = typeof(bool),
            ["ErrorMessage"] = typeof(string),
            ["FollowerStalePause"] = typeof(TimeSpan),
            ["IsConnected"] = typeof(bool),
            ["IsInSync"] = typeof(bool),
            ["IsJoined"] = typeof(bool),
            ["IsWriter"] = typeof(bool),
            ["LastAppliedId"] = typeof(StreamPosition),
            ["LastSentId"] = typeof(StreamPosition),
            ["ListPeersEnabled"] = typeof(bool),
            ["Name"] = typeof(string),
            ["Options"] = typeof(SyncOptions),
            ["PeerID"] = typeof(Guid),
            ["Peers"] = typeof(ObservableCollection<PeerInfo>),
            ["PendingMessages"] = typeof(int),
            ["Phase"] = typeof(SyncPhase),
            ["PullCommand"] = typeof(ICommand),
            ["PushCommand"] = typeof(ICommand),
            ["ReadBatch"] = typeof(int),
            ["Role"] = typeof(string),
            ["SentMessages"] = typeof(long),
            ["Status"] = typeof(string),
            ["Stopped"] = typeof(Task),
            ["TailId"] = typeof(StreamPosition),
            ["Timings"] = typeof(SyncTimings),
        };

        private static readonly string[] Settable =
        {
            "CompactionDelay", "CompactionEnabled", "ErrorMessage", "FollowerStalePause", "IsJoined", "IsWriter",
            "ListPeersEnabled", "ReadBatch", "Timings",
        };

        // These have a public setter that only the peer uses, so the setter can go.
        private static readonly string[] SettableByThePeerOnly =
        {
            "AppliedMessages", "IsConnected", "LastAppliedId", "LastSentId", "SentMessages", "TailId",
        };

        private static readonly Dictionary<string, Type> Events = new()
        {
            ["MessageApplied"] = typeof(EventHandler<MessageAppliedEventArgs>),
            ["MessageSent"] = typeof(EventHandler<MessageSentEventArgs>),
            ["SnapshotApplied"] = typeof(EventHandler),
        };

        private static readonly string[] Methods =
        {
            "Task<StartCheck> CheckStartAsync()",
            "Task JoinAsync()",
            "Task PushAsync()",
            "Task PushWhenJoinedAsync()",
            "Void Dispose()",
            "Void SendMessage(IMessage)",
            "Void SetDispatcher(Action<Action>)",
            "Void Start(SyncOptions)",
            "Void StartAndJoin(SyncOptions)",
            "Void Stop()",
        };

        [Fact]
        public void Type_OfThePeer_KeepsItsNameAndItsInterfaces()
        {
            var type = typeof(SyncPeer);

            Assert.Equal("CMiX.Core.Networking.SyncPeer", type.FullName);
            Assert.True(type.IsPublic);
            Assert.True(typeof(IMessageSender).IsAssignableFrom(type));
            Assert.True(typeof(INotifyPropertyChanged).IsAssignableFrom(type));
            Assert.True(typeof(IDisposable).IsAssignableFrom(type));
        }

        [Fact]
        public void Constructors_OfThePeer_AreTheOneOfTheRegistrations()
        {
            var constructor = Assert.Single(typeof(SyncPeer).GetConstructors(Declared));
            var parameters = constructor.GetParameters().Select(parameter => parameter.ParameterType);

            Assert.Equal(new[] { typeof(ISyncTarget), typeof(ControlMessenger), typeof(Func<SyncOptions, ISyncStore>) }, parameters);
        }

        [Fact]
        public void Properties_OfThePeer_KeepTheirNamesAndTypes()
        {
            var actual = typeof(SyncPeer).GetProperties(Declared).Where(property => property.GetGetMethod() is not null)
                .ToDictionary(property => property.Name, property => property.PropertyType);

            Assert.Equal(Lines(Properties), Lines(actual));
        }

        [Fact]
        public void Setters_OfThePeer_AreTheOnesThatOthersUse()
        {
            var actual = typeof(SyncPeer).GetProperties(Declared).Where(property => property.GetSetMethod() is not null)
                .Select(property => property.Name).Except(SettableByThePeerOnly).Order(StringComparer.Ordinal);

            Assert.Equal(Settable, actual);
        }

        [Fact]
        public void Events_OfThePeer_KeepTheirNamesAndTypes()
        {
            var actual = typeof(SyncPeer).GetEvents(Declared).ToDictionary(e => e.Name, e => e.EventHandlerType);

            Assert.Equal(Lines(Events), Lines(actual));
        }

        [Fact]
        public void Methods_OfThePeer_KeepTheirSignatures()
        {
            var actual = typeof(SyncPeer).GetMethods(Declared).Where(method => !method.IsSpecialName)
                .Select(SignatureOf).Order(StringComparer.Ordinal);

            Assert.Equal(Methods.Order(StringComparer.Ordinal), actual);
        }

        [Fact]
        public void Fields_OfThePeer_AreNotPublic()
        {
            Assert.Empty(typeof(SyncPeer).GetFields(Declared));
            Assert.Empty(typeof(SyncPeer).GetNestedTypes(Declared));
        }

        [Theory]
        [InlineData("IsJoined")]
        [InlineData("Phase")]
        [InlineData("PendingMessages")]
        [InlineData("ErrorMessage")]
        [InlineData("LastAppliedId")]
        public async Task PropertyChanged_OfAProperty_HasThePeerAsSender(string property)
        {
            var store = new InMemorySyncStore();
            using var peer = CreatePeer(new RecordingSyncTarget(), store);
            var senders = new ConcurrentQueue<object>();
            ((INotifyPropertyChanged)peer).PropertyChanged += (sender, e) =>
            {
                if (e.PropertyName == property)
                    senders.Enqueue(sender);
            };

            peer.StartAndJoin(Options("A"));
            await WaitUntilAsync(() => peer.IsJoined);
            peer.SendMessage(new MessageOnClick(Guid.NewGuid()));
            await WaitUntilAsync(() => peer.SentMessages == 2);
            peer.ErrorMessage = "An error.";

            Assert.NotEmpty(senders);
            Assert.All(senders, sender => Assert.Same(peer, sender));
        }

        private static IEnumerable<string> Lines(Dictionary<string, Type> members)
            => members.Select(pair => pair.Key + " " + NameOf(pair.Value)).Order(StringComparer.Ordinal);

        private static string SignatureOf(MethodInfo method)
        {
            var parameters = method.GetParameters().Select(parameter => NameOf(parameter.ParameterType));
            return $"{NameOf(method.ReturnType)} {method.Name}({string.Join(", ", parameters)})";
        }

        private static string NameOf(Type type)
        {
            if (!type.IsGenericType)
                return type.Name;

            var arguments = type.GetGenericArguments().Select(NameOf);
            return $"{type.Name.Split('`')[0]}<{string.Join(", ", arguments)}>";
        }
    }
}
