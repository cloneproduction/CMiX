// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.Json;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using CMiX.Core.Compositing;
using CMiX.Core.Persistence;
using CMiX.Core.Tests.Support;
using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.Messages;
using CMiX.Foundation.Networking.Sync.Store;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Shell.Persistence;
using CMiX.Studio.Avalonia.Shell.Projects;
using CMiX.Studio.Avalonia.Shell.Prompts;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Tests.Support;
using HanumanInstitute.MvvmDialogs;
using HanumanInstitute.MvvmDialogs.Avalonia;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Projects;

// The open project has one composition, the last session has two, the next project has three, and the newer copy has four.
public class ProjectOpenerTests : IAsyncLifetime
{
    private const string Card = "a card";
    private const string Picture = "the large picture";
    private const string New = "New";
    private const string OpenFile = "Open File";
    private const string Recover = "Recover Last Session";
    private const string RecoverCopy = "Recover of the newer copy";

    private readonly TempFolder temp = TempFolder.Create("projectopener");
    private readonly InMemorySyncStore store = new();
    private readonly string shown;
    private readonly string next;
    private readonly string broken;
    private readonly string copy;
    private readonly string gone;
    private readonly Lazy<IServiceProvider> created;

    // What the file dialog gives. A test changes it before the first use of the Studio.
    private FakeFileDialogManager dialogs;

    public ProjectOpenerTests()
    {
        shown = WriteProject("shown.cmix", 1);
        next = WriteProject("next.cmix", 3);
        copy = WriteProject("shown_autosave.cmix", 4);
        broken = temp.File("broken.cmix", "not a project");
        gone = temp.PathOf("gone.cmix");
        File.Move(WriteProject("last.cmix", 2), ProjectCopyNames.QuitFile(temp.Path));
        dialogs = new FakeFileDialogManager(next);

        var recent = new[] { next, broken, gone }.Select(path => new { Path = path });
        var settingsPath = temp.File(StartPageSettings.FileName, JsonSerializer.Serialize(new { RecentProjects = recent }));
        created = new Lazy<IServiceProvider>(() => TestServiceProviderFactory.Create(services =>
        {
            services.AddSingleton<Func<SyncOptions, ISyncStore>>(_ => store);
            services.AddSingleton(_ => new SettingsFile<StartPageSettings>(settingsPath));
            services.AddSingleton(_ => new AutoSaveState { Folder = temp.Path });
            services.AddSingleton<IDialogService>(_ => new DialogService(dialogs));
        }));
    }

    private IServiceProvider Provider => created.Value;
    private SyncPeer Peer => Provider.GetRequiredService<SyncPeer>();
    private Project Project => Provider.GetRequiredService<Project>();
    private ProjectFile ProjectFile => Provider.GetRequiredService<ProjectFile>();
    private ProjectOpener Opener => Provider.GetRequiredService<ProjectOpener>();
    private StartPage Page => Provider.GetRequiredService<StartPage>();
    private FakeRunningShowPrompt ShowPrompt => Provider.GetRequiredService<FakeRunningShowPrompt>();
    private FakeUnsavedChangesPrompt UnsavedPrompt => Provider.GetRequiredService<FakeUnsavedChangesPrompt>();

    public Task InitializeAsync() => Task.CompletedTask;

    // A peer that still posts after its test can break the dispatcher of the next test.
    public async Task DisposeAsync()
    {
        Peer.Stop();
        await Peer.Stopped;
        temp.Dispose();
    }

    [AvaloniaTheory]
    [InlineData(Card, "The engines show this project. Open next on the wall? [Open]", 3)]
    [InlineData(Picture, "The engines show this project. Open next on the wall? [Open]", 3)]
    [InlineData(New, "The engines show this project. A new project makes the wall empty. [New]", 0)]
    [InlineData(OpenFile, "The engines show this project. Open next on the wall? [Open]", 3)]
    [InlineData(Recover, "The engines show this project. Recover the last session on the wall? [Recover]", 2)]
    [InlineData(RecoverCopy, "The engines show this project. Recover the newer copy on the wall? [Recover]", 4)]
    public async Task EachAction_WhileTheEnginesShowTheProject_AsksAndChangesItOnlyWithAYes(string action, string question, int compositions)
    {
        await ShowProjectOnTheWall();
        var tail = await store.ReadTailAsync();

        await Run(action);

        Assert.Equal([question], ShowPrompt.Asked);
        AssertShownProjectStays();
        Assert.False(ProjectFile.HasUnsavedChanges);
        Assert.Equal(tail, await store.ReadTailAsync());
        Assert.Equal(0, Peer.PendingMessages);

        ShowPrompt.Answer = true;
        await Run(action);

        Assert.Equal([question, question], ShowPrompt.Asked);
        Assert.False(Page.IsOpen);
        Assert.Equal(compositions, CompositionsOf(Project));
        await WaitUntil(() => store.ReadTailAsync().Result > tail);
    }

    [AvaloniaFact]
    public async Task FileMenu_WhileTheEnginesShowTheProject_DoesNotAsk()
    {
        await ShowProjectOnTheWall();
        UnsavedPrompt.Answer = UnsavedChangesChoice.DontSave;

        await ProjectFile.NewProjectCommand.ExecuteAsync(null);
        Assert.Equal(0, CompositionsOf(Project));
        await ProjectFile.OpenProjectCommand.ExecuteAsync(null);
        Assert.Equal(3, CompositionsOf(Project));
        await Provider.GetRequiredService<ProjectRecovery>().RecoverLastSessionCommand.ExecuteAsync(null);
        Assert.Equal(2, CompositionsOf(Project));

        Assert.Empty(ShowPrompt.Asked);
    }

    [AvaloniaTheory]
    [InlineData(Card)]
    [InlineData(Picture)]
    [InlineData(New)]
    [InlineData(OpenFile)]
    [InlineData(Recover)]
    [InlineData(RecoverCopy)]
    public async Task EachAction_WithUnsavedChangesAndCancel_StopsBeforeTheOtherQuestions(string action)
    {
        await ShowProjectOnTheWall();
        Provider.GetRequiredService<UnsavedChanges>().MarkUnsaved();

        await Run(action);

        Assert.Equal(1, UnsavedPrompt.TimesAsked);
        Assert.Equal(0, dialogs.TimesShown);
        Assert.Empty(ShowPrompt.Asked);
        AssertShownProjectStays();
        Assert.True(ProjectFile.HasUnsavedChanges);
    }

    [AvaloniaFact]
    public async Task OpenProjectCommand_ACancelledDialog_AsksNothingMore()
    {
        dialogs = new FakeFileDialogManager(null);
        await ShowProjectOnTheWall();

        await Run(OpenFile);

        Assert.Equal(1, dialogs.TimesShown);
        Assert.Empty(ShowPrompt.Asked);
        AssertShownProjectStays();
    }

    [AvaloniaFact]
    public async Task OpenCardAsync_AFileThatIsGone_DoesNothing()
    {
        await ShowProjectOnTheWall();
        var card = CardOf(gone);
        await WaitUntil(() => card.IsMissing);

        await Page.OpenCardCommand.ExecuteAsync(card);

        Assert.Empty(ShowPrompt.Asked);
        Assert.DoesNotContain(Provider.GetRequiredService<Log>().All, entry => entry.Level == LogLevel.Error);
        AssertShownProjectStays();
    }

    // The end of a read comes back through the UI thread, so the clicks of the same turn come during the read.
    [AvaloniaFact]
    public async Task OpenCardAsync_TwoClicksOnBWhileAOpens_OpensBOnlyAfterTheErrorOfA()
    {
        ShowPrompt.Answer = true;
        await ShowProjectOnTheWall();
        var (a, b) = (CardOf(broken), CardOf(next));

        var opening = Page.OpenCardCommand.ExecuteAsync(a);
        Assert.Same(a, Opener.OpeningCard);
        for (var click = 1; click <= 2; click++)
        {
            Assert.True(Page.OpenCardCommand.CanExecute(b));
            await Page.OpenCardCommand.ExecuteAsync(b);
        }
        Assert.Same(a, Opener.OpeningCard);
        await opening;

        Assert.Single(ShowPrompt.Asked);
        Assert.Null(Opener.OpeningCard);
        Assert.Equal(LogLevel.Error, Provider.GetRequiredService<Log>().Latest?.Level);
        AssertShownProjectStays();

        await Page.OpenCardCommand.ExecuteAsync(b);
        Assert.Equal(next, ProjectFile.ProjectPath);
        Assert.False(Page.IsOpen);
    }

    [AvaloniaTheory]
    [InlineData(New, 0)]
    [InlineData(OpenFile, 3)]
    public async Task EachButton_WhileACardOpens_WinsOverTheSlowCard(string action, int compositions)
    {
        ShowPrompt.Answer = true;
        await ShowProjectOnTheWall();
        // The card of another project: the last session, with two compositions.
        var slow = new ProjectCard(ProjectCopyNames.QuitFile(temp.Path));

        var opening = Opener.OpenCardAsync(slow);
        Assert.Same(slow, Opener.OpeningCard);
        await Run(action);
        await opening;

        Assert.Equal(compositions, CompositionsOf(Project));
        Assert.Null(Opener.OpeningCard);
    }

    [AvaloniaFact]
    public async Task OpenCardAsync_AHandlerThatThrows_LeavesNoOpeningCard()
    {
        Provider.GetRequiredService<UnsavedChanges>().MarkSaved();
        Page.Open();
        ProjectFile.Replaced += () => throw new InvalidOperationException("The handler failed.");

        await Assert.ThrowsAsync<InvalidOperationException>(() => Opener.OpenCardAsync(CardOf(next)));

        Assert.Null(Opener.OpeningCard);
    }

    [AvaloniaFact]
    public async Task OpenCardAsync_APeerThatNeverJoined_OpensWithNoQuestion()
    {
        Provider.GetRequiredService<UnsavedChanges>().MarkSaved();
        Page.Open();

        await Opener.OpenCardAsync(CardOf(next));

        Assert.Empty(ShowPrompt.Asked);
        Assert.Equal(next, ProjectFile.ProjectPath);
    }

    private async Task ShowProjectOnTheWall()
    {
        await ProjectFile.OpenProjectFromPath(shown);
        Peer.StartAsStudio(Provider.GetRequiredService<ControlMessenger>(), action => Dispatcher.UIThread.Post(action), SyncOptions.Defaults);
        await WaitUntil(() => Peer.IsJoined);
        Page.Open();
    }

    private Task Run(string action)
    {
        switch (action)
        {
            case Card:
                return Page.OpenCardCommand.ExecuteAsync(CardOf(next));
            case Picture:
                Page.PointedCard = CardOf(next);
                return Page.OpenCardCommand.ExecuteAsync(Page.Card);
            case New:
                return Opener.NewProjectCommand.ExecuteAsync(null);
            case OpenFile:
                return Opener.OpenProjectCommand.ExecuteAsync(null);
            case Recover:
                return Opener.RecoverLastSessionCommand.ExecuteAsync(null);
            case RecoverCopy:
                return Opener.RecoverCopyCommand.ExecuteAsync(new FoundProject(copy, DateTime.Now));
            default:
                throw new ArgumentOutOfRangeException(nameof(action), action, null);
        }
    }

    private void AssertShownProjectStays()
    {
        Assert.True(Page.IsOpen);
        Assert.Equal(shown, ProjectFile.ProjectPath);
        Assert.Equal(1, CompositionsOf(Project));
    }

    private ProjectCard CardOf(string path) => Page.Projects.Cards.Single(card => card.Path == path);

    private string WriteProject(string name, int compositions)
    {
        var source = TestServiceProviderFactory.Create().GetRequiredService<Project>();
        for (var i = 0; i < compositions; i++)
            source.CompositionManager.Edits.AddItem(typeof(Composition));
        var path = temp.PathOf(name);
        ProjectSerializer.Save((ProjectModel)source.ToModel(), path);
        return path;
    }

    private static int CompositionsOf(Project project) => project.CompositionManager.ManagerData.Items.Count;

    private static async Task WaitUntil(Func<bool> condition)
    {
        for (var i = 0; i < 1000 && !condition(); i++)
            await Task.Delay(10);
        Assert.True(condition());
    }
}
