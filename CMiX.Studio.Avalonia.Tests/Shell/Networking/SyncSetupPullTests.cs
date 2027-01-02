// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Reflection;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using CMiX.Core.Compositing;
using CMiX.Core.Tests.Support;
using CMiX.Foundation;
using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.Messages;
using CMiX.Foundation.Networking.Sync;
using CMiX.Foundation.Networking.Sync.Status;
using CMiX.Foundation.Networking.Sync.Store;
using CMiX.Studio.Avalonia.Shell.Networking;
using CMiX.Studio.Avalonia.Shell.Persistence;
using CMiX.Studio.Avalonia.Shell.Projects;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using VL.Serialization.MessagePack;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Networking;

// The pull of a real peer on a store in memory. The store holds another project than the Studio, and one engine runs it.
public class SyncSetupPullTests : IAsyncLifetime
{
    private const string OldPath = @"Y:\shows\old.cmix";
    private static readonly Action<Action> OnTheUiThread = action => Dispatcher.UIThread.Post(action);

    private readonly InMemorySyncStore memory = new();
    private readonly WrappingSyncStore store;
    private readonly IServiceProvider provider;
    private readonly SyncPeer peer;
    private readonly NetworkStatus status;
    private readonly ProjectFile projectFile;
    private readonly StartPage page;

    public SyncSetupPullTests()
    {
        store = new WrappingSyncStore(memory);
        provider = TestServiceProviderFactory.Create(services => services.AddSingleton<Func<SyncOptions, ISyncStore>>(_ => store));
        peer = provider.GetRequiredService<SyncPeer>();
        status = provider.GetRequiredService<NetworkStatus>();
        projectFile = provider.GetRequiredService<ProjectFile>();
        page = provider.GetRequiredService<StartPage>();
    }

    public async Task InitializeAsync()
    {
        await memory.ConnectAsync(default);
        var other = TestServiceProviderFactory.Create().GetRequiredService<Project>();
        other.CompositionManager.Edits.AddItem(typeof(Composition));
        var model = MessagePackSerialization.Serialize<IControlModel>(other.ToModel());
        var tail = await memory.AppendAsync([0]);
        await memory.WriteSnapshotAsync(new Snapshot(model, tail, "other", DateTime.UtcNow, SyncProtocol.Version));
        await memory.WritePeerAsync("wall", PeerInfoFields.Of("wall", "engine", tail, null), TimeSpan.FromMinutes(5));
    }

    // A peer that still posts after its test can break the dispatcher of the next test.
    public async Task DisposeAsync()
    {
        status.Detach();
        peer.Stop();
        await peer.Stopped;
    }

    [AvaloniaFact]
    public async Task Pull_ThatEndsWell_ClearsThePathAndClosesThePage()
    {
        await StartWithAnOldFileAsync();

        await PullAsync();

        Assert.True(peer.IsJoined);
        AssertHoldsTheProjectOfRedisWithNoPath();
    }

    [AvaloniaFact]
    public async Task Pull_ThatFailsAfterTheSnapshot_ClearsThePathAndTheBoxComesBack()
    {
        await StartWithAnOldFileAsync();
        store.BeforeReadRange = Fail;

        await PullAsync();

        Assert.False(peer.IsJoined);
        AssertHoldsTheProjectOfRedisWithNoPath();
        page.Open();
        await WaitUntil(() => page.RunningShow.IsShown);
        Assert.Equal(SyncPhase.NotInSync, peer.Phase);
        Assert.True(page.IsOpen);
    }

    [AvaloniaFact]
    public async Task Pull_ThatFailsBeforeTheSnapshot_KeepsThePathAndThePage()
    {
        await StartWithAnOldFileAsync();
        store.BeforeReadSnapshot = Fail;

        await PullAsync();

        AssertKeepsTheOldFile();
    }

    [AvaloniaFact]
    public async Task Pull_ASecondOneAfterAFailedOne_StartsClean()
    {
        await StartWithAnOldFileAsync();
        store.BeforeReadRange = Fail;
        await PullAsync();
        Assert.Null(projectFile.ProjectPath);
        projectFile.ProjectPath = OldPath;
        page.Open();
        store.BeforeReadSnapshot = Fail;

        await PullAsync();

        Assert.Equal(OldPath, projectFile.ProjectPath);
        Assert.True(page.IsOpen);

        store.BeforeReadSnapshot = null;
        store.BeforeReadRange = null;
        await PullAsync();
        Assert.True(peer.IsJoined);
        AssertHoldsTheProjectOfRedisWithNoPath();
    }

    // A dispatcher that is gone makes the join throw.
    [AvaloniaFact]
    public async Task Pull_AJoinThatThrows_EndsTheSubscription()
    {
        await StartWithAnOldFileAsync();
        var before = SnapshotHandlers();
        peer.SetDispatcher(_ => throw new InvalidOperationException("The dispatcher is gone."));

        await Assert.ThrowsAsync<InvalidOperationException>(PullAsync);

        peer.SetDispatcher(OnTheUiThread);
        Assert.Equal(before, SnapshotHandlers());
        AssertKeepsTheOldFile();

        await peer.JoinAsync();
        Assert.True(peer.IsJoined);
        Assert.Equal(OldPath, projectFile.ProjectPath);
    }

    private static Task Fail() => throw new InvalidOperationException("The read failed.");

    private async Task StartWithAnOldFileAsync()
    {
        status.Attach();
        peer.Timings = SyncTimings.Default with { StoreCheckInterval = TimeSpan.FromMilliseconds(20) };
        peer.StartAsStudio(provider.GetRequiredService<ControlMessenger>(), OnTheUiThread, SyncOptions.Defaults);
        await WaitUntil(() => page.RunningShow.IsShown);
        projectFile.ProjectPath = OldPath;
        provider.GetRequiredService<UnsavedChanges>().MarkSaved();
        page.Open();
    }

    private Task PullAsync()
    {
        provider.GetRequiredService<UnsavedChanges>().MarkSaved();
        return provider.GetRequiredService<SyncSetup>().PullCommand.ExecuteAsync(null);
    }

    private IEnumerable<object> ItemsOfTheProject() => provider.GetRequiredService<Project>().CompositionManager.ManagerData.Items;

    private void AssertHoldsTheProjectOfRedisWithNoPath()
    {
        Assert.Single(ItemsOfTheProject());
        Assert.Null(projectFile.ProjectPath);
        Assert.True(projectFile.HasUnsavedChanges);
        Assert.False(page.IsOpen);
    }

    private void AssertKeepsTheOldFile()
    {
        Assert.Empty(ItemsOfTheProject());
        Assert.Equal(OldPath, projectFile.ProjectPath);
        Assert.False(projectFile.HasUnsavedChanges);
        Assert.True(page.IsOpen);
    }

    private int SnapshotHandlers()
    {
        var field = typeof(SyncPeer).GetField(nameof(SyncPeer.SnapshotApplied), BindingFlags.Instance | BindingFlags.NonPublic)!;
        return (field.GetValue(peer) as Delegate)?.GetInvocationList().Length ?? 0;
    }

    private static async Task WaitUntil(Func<bool> condition)
    {
        for (var i = 0; i < 1000 && !condition(); i++)
            await Task.Delay(10);
        Assert.True(condition());
    }
}
