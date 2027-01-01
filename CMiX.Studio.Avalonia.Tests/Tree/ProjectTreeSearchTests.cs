using Avalonia.Headless.XUnit;
using CMiX.Core.Prefabs;
using CMiX.Core.Texturing.Filters;
using CMiX.Studio.Avalonia.Language;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Tree.Nodes;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;

namespace CMiX.Studio.Avalonia.Tests.Tree;

// The search of the project tree: an entry matches on its name or on the kind of its item. While a search runs, the parents of a match hold a match below.
public class ProjectTreeSearchTests
{
    private static void Rename(object item, string name) => ((IPrefab)item).Name.Value = name;

    private static TreeNode NodeOf(Scene scene, object item) => scene.All().Single(node => ReferenceEquals(node.Item, item));

    // A with two layers. The first layer holds an Echo filter named Trail.
    private static (Scene Scene, Echo Echo) WithARenamedEcho()
    {
        Echo? echo = null;
        var scene = CreateScene([2], s =>
        {
            s.Layer.TextureModifierManager.Edits.AddItem(typeof(Echo));
            echo = (Echo)s.Layer.TextureModifierManager.ManagerData.Items[0];
            Rename(echo, "Trail");
        });
        return (scene, echo!);
    }

    // The first scene holds an Echo filter with its default name, Echo.001, then a Blur filter named Trail.
    private static (Scene Scene, TreeNode Echo, TreeNode Trail) WithTwoFilters()
    {
        var scene = CreateScene([2], s =>
        {
            s.Layer.TextureModifierManager.Edits.AddItem(typeof(Echo));
            s.Layer.TextureModifierManager.Edits.AddItem(typeof(Blur));
            Rename(s.Layer.TextureModifierManager.ManagerData.Items[0], "Echo.001");
            Rename(s.Layer.TextureModifierManager.ManagerData.Items[1], "Trail");
        });
        var items = scene.Layer.TextureModifierManager.ManagerData.Items;
        return (scene, NodeOf(scene, items[0]), NodeOf(scene, items[1]));
    }

    private static TreeNode[] MatchesOf(Scene scene, string text)
    {
        scene.Tree.Search.SearchText = text;
        return scene.Tree.Search.SearchMatches.ToArray();
    }

    // Runs the checks with the words of the language that the watcher of the Studio gives.
    private static void ChangeTwoTimes(Scene scene, Action inChinese, Action inEnglish)
    {
        scene.Provider.GetRequiredService<LanguageWatcher>().Attach();
        LanguageScope.ChangeTwoTimes(scene.Provider.GetRequiredService<InterfaceState>(), inChinese, inEnglish);
    }

    [AvaloniaFact]
    public void Search_InChineseThenInEnglish_FindsTheNamesOfTheLanguage()
    {
        var (scene, echo, trail) = WithTwoFilters();
        Assert.Equal([echo], MatchesOf(scene, "echo"));

        ChangeTwoTimes(scene,
            () =>
            {
                Assert.Equal([echo], MatchesOf(scene, "echo.001"));
                Assert.Equal([echo], MatchesOf(scene, "残影"));
                Assert.Equal([echo], MatchesOf(scene, "残影.001"));
                Assert.Equal([trail], MatchesOf(scene, "blur"));
                Assert.Equal([trail], MatchesOf(scene, "模糊"));
                Assert.Equal([trail], MatchesOf(scene, "trail"));
            },
            () =>
            {
                Assert.Equal([echo], MatchesOf(scene, "echo.001"));
                Assert.Empty(MatchesOf(scene, "残影"));
                Assert.Equal([trail], MatchesOf(scene, "blur"));
                Assert.Empty(MatchesOf(scene, "模糊"));
                Assert.Equal([trail], MatchesOf(scene, "trail"));
            });
    }

    [AvaloniaFact]
    public void Search_AChineseNameThatAUserTyped_IsFoundInTheTwoLanguages()
    {
        var (scene, _, trail) = WithTwoFilters();
        Rename(trail.Item!, "天空");

        ChangeTwoTimes(scene,
            () => Assert.Equal([trail], MatchesOf(scene, "天空")),
            () => Assert.Equal([trail], MatchesOf(scene, "天空")));
    }

    [AvaloniaFact]
    public void Rename_DuringASearchInChinese_ReadsTheNewShownName()
    {
        var (scene, echo, _) = WithTwoFilters();

        ChangeTwoTimes(scene,
            () =>
            {
                Assert.Equal([echo], MatchesOf(scene, "残影.001"));
                Rename(echo.Item!, "Echo.002");
                Assert.Empty(scene.Tree.Search.SearchMatches);
                Rename(echo.Item!, "Echo.001");
                Assert.Equal([echo], scene.Tree.Search.SearchMatches);
            },
            () => Assert.Empty(scene.Tree.Search.SearchMatches));
    }

    [AvaloniaFact]
    public void Search_OpenDuringAChangeOfLanguage_FindsAgainAndKeepsTheCursorAndTheSelection()
    {
        var (scene, echo, trail) = WithTwoFilters();
        Rename(trail.Item!, "残影 2");
        scene.Tree.Selection.SelectedNode = trail;
        var countChanges = 0;
        scene.Tree.Search.PropertyChanged += (_, e) => countChanges += e.PropertyName == nameof(TreeSearch.SearchMatchCount) ? 1 : 0;
        Assert.Equal([trail], MatchesOf(scene, "残影"));

        ChangeTwoTimes(scene,
            () =>
            {
                Assert.Equal([echo, trail], scene.Tree.Search.SearchMatches);
                Assert.Same(trail, scene.Tree.Selection.CursorNode);
                scene.Tree.Selection.CursorNode = echo;
            },
            () =>
            {
                Assert.Equal([trail], scene.Tree.Search.SearchMatches);
                Assert.Same(trail, scene.Tree.Selection.CursorNode);
            });

        Assert.Same(trail, scene.Tree.Selection.SelectedNode);
        Assert.Equal(3, countChanges);
    }

    [AvaloniaFact]
    public void Dispose_ThenAChangeOfLanguage_LeavesTheSearchAsItWas()
    {
        var (scene, _, _) = WithTwoFilters();
        Assert.Empty(MatchesOf(scene, "残影"));
        scene.Tree.Dispose();

        ChangeTwoTimes(scene, () => Assert.Empty(scene.Tree.Search.SearchMatches), () => Assert.Empty(scene.Tree.Search.SearchMatches));
    }

    [AvaloniaFact]
    public void Search_TheNameOfAnEntityOfASceneWithAFilter_FindsTheEntityDirectlyUnderTheScene()
    {
        var (scene, _) = WithARenamedEcho();
        scene.Layer.ModelEntityManager.Edits.AddItem(typeof(CMiX.Core.Entities.Entity));
        var entity = scene.Layer.ModelEntityManager.ManagerData.Items[0];
        Rename(entity, "Ghost");

        scene.Tree.Search.SearchText = "Ghost";
        var found = scene.Tree.Search.SearchMatches.ToArray();

        Assert.Equal([NodeOf(scene, entity)], found);
        Assert.Same(scene.LayerNode, found[0].Parent);
        Assert.True(scene.LayerNode.Search.HasSearchMatchBelow);
    }

    [AvaloniaFact]
    public void Search_AnEmptyText_MatchesNothing()
    {
        var (scene, _) = WithARenamedEcho();

        scene.Tree.Search.SearchText = "Echo";
        scene.Tree.Search.SearchText = "";

        Assert.Empty(scene.Tree.Search.SearchMatches);
        Assert.Equal(0, scene.Tree.Search.SearchMatchCount);
        Assert.All(scene.All(), node => Assert.False(node.Search.IsSearchMatch));
    }

    [AvaloniaFact]
    public void Search_AnEmptyText_ClearsTheParents()
    {
        var (scene, _) = WithARenamedEcho();

        scene.Tree.Search.SearchText = "Echo";
        Assert.Contains(scene.All(), node => node.Search.HasSearchMatchBelow);
        scene.Tree.Search.SearchText = "";

        Assert.All(scene.All(), node => Assert.False(node.Search.HasSearchMatchBelow));
    }

    [AvaloniaFact]
    public void Clear_ASearchWithNoMatch_MatchesNoEntry()
    {
        var (scene, _) = WithARenamedEcho();

        scene.Tree.Search.SearchText = "NoSuchName";
        Assert.Empty(scene.Tree.Search.SearchMatches);
        Assert.All(scene.All(), node => Assert.False(node.Search.IsSearchMatch || node.Search.HasSearchMatchBelow));

        scene.Tree.Search.SearchText = "";

        Assert.All(scene.All(), node => Assert.False(node.Search.IsSearchMatch || node.Search.HasSearchMatchBelow));
    }

    [AvaloniaFact]
    public void Search_AName_MatchesTheEntryWithThatName()
    {
        var scene = CreateScene([2]);
        Rename(scene.LayerOfA(1), "Kick");

        scene.Tree.Search.SearchText = "Kick";

        Assert.Equal([scene.LayerNodeOfA(1)], scene.Tree.Search.SearchMatches);
        Assert.True(scene.LayerNodeOfA(1).Search.IsSearchMatch);
    }

    [AvaloniaFact]
    public void Search_TheKindOfARenamedItem_FindsTheItem()
    {
        var (scene, echo) = WithARenamedEcho();

        scene.Tree.Search.SearchText = "Echo";

        Assert.Equal([NodeOf(scene, echo)], scene.Tree.Search.SearchMatches);
    }

    [AvaloniaFact]
    public void Search_ATextWithOtherCaseAndSpaces_IsTrimmedAndIgnoresTheCase()
    {
        var (scene, echo) = WithARenamedEcho();

        scene.Tree.Search.SearchText = "  eCHo ";

        Assert.Equal([NodeOf(scene, echo)], scene.Tree.Search.SearchMatches);
    }

    [AvaloniaFact]
    public void Search_AMatch_MatchesOnlyThatEntry()
    {
        var (scene, echo) = WithARenamedEcho();
        var match = NodeOf(scene, echo);

        scene.Tree.Search.SearchText = "Echo";

        Assert.All(scene.All().Where(node => !ReferenceEquals(node, match)), node => Assert.False(node.Search.IsSearchMatch));
        Assert.True(match.Search.IsSearchMatch);
    }

    [AvaloniaFact]
    public void Search_AName_MarksTheParentsOfTheMatch()
    {
        var (scene, echo) = WithARenamedEcho();
        var match = NodeOf(scene, echo);
        var parents = TreeWalk.ParentsOf(match).ToList();

        scene.Tree.Search.SearchText = "Echo";

        Assert.Contains(parents, parent => scene.Tree.Roots.Contains(parent));
        Assert.All(parents, parent => Assert.True(parent.Search.HasSearchMatchBelow));
        Assert.All(scene.All().Where(node => !parents.Contains(node)), node => Assert.False(node.Search.HasSearchMatchBelow));
    }

    [AvaloniaFact]
    public void IsSearchParent_AParentOfAMatch_IsTrue()
    {
        var (scene, echo) = WithARenamedEcho();
        var parents = TreeWalk.ParentsOf(NodeOf(scene, echo)).ToList();

        scene.Tree.Search.SearchText = "Echo";

        Assert.All(parents, parent => Assert.True(parent.Search.IsSearchParent));
        Assert.All(scene.All().Where(node => !parents.Contains(node)), node => Assert.False(node.Search.IsSearchParent));
    }

    [AvaloniaFact]
    public void IsSearchParent_AMatchWithAMatchBelow_IsFalse()
    {
        var scene = CreateScene([2]);
        Rename(scene.LayerOfA(0), "Kick");
        Rename(scene.A, "Kick set");

        scene.Tree.Search.SearchText = "Kick";

        Assert.True(scene.NodeA.Search.HasSearchMatchBelow);
        Assert.False(scene.NodeA.Search.IsSearchParent);
    }

    [AvaloniaFact]
    public void IsSearchParent_TheEndOfTheSearch_IsFalseEverywhere()
    {
        var (scene, _) = WithARenamedEcho();
        scene.Tree.Search.SearchText = "Echo";

        scene.Tree.Search.SearchText = "";

        Assert.All(scene.All(), node => Assert.False(node.Search.IsSearchParent));
    }

    [AvaloniaFact]
    public void IsSearchParent_ASearchThatMarksAParent_RaisesItsChange()
    {
        var (scene, _) = WithARenamedEcho();
        var changes = 0;
        scene.LayerNodeOfA(0).Search.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(TreeNodeSearch.IsSearchParent))
                changes++;
        };

        scene.Tree.Search.SearchText = "Echo";
        scene.Tree.Search.SearchText = "";

        Assert.Equal(2, changes);
    }

    [AvaloniaFact]
    public void SearchHighlight_AMatch_IsTheTrimmedSearchText()
    {
        var (scene, echo) = WithARenamedEcho();

        scene.Tree.Search.SearchText = " RAI ";

        Assert.Equal("RAI", NodeOf(scene, echo).Search.SearchHighlight);
        Assert.All(scene.All().Where(node => !node.Search.IsSearchMatch), node => Assert.Null(node.Search.SearchHighlight));
    }

    [AvaloniaFact]
    public void SearchHighlight_TheEndOfTheSearch_IsNull()
    {
        var (scene, _) = WithARenamedEcho();
        scene.Tree.Search.SearchText = "rai";

        scene.Tree.Search.SearchText = "";

        Assert.All(scene.All(), node => Assert.Null(node.Search.SearchHighlight));
    }

    [AvaloniaFact]
    public void SearchMatches_OfTwoEntries_AreCountedInTheOrderOfTheTree()
    {
        var scene = CreateScene([2], s =>
        {
            s.LayerOfA(1).TextureModifierManager.Edits.AddItem(typeof(Echo));
            s.LayerOfA(0).TextureModifierManager.Edits.AddItem(typeof(Echo));
        });
        var first = NodeOf(scene, scene.LayerOfA(0).TextureModifierManager.ManagerData.Items[0]);
        var second = NodeOf(scene, scene.LayerOfA(1).TextureModifierManager.ManagerData.Items[0]);

        scene.Tree.Search.SearchText = "echo";

        Assert.Equal(2, scene.Tree.Search.SearchMatchCount);
        Assert.Equal([first, second], scene.Tree.Search.SearchMatches);
    }

    [AvaloniaFact]
    public void Rename_DuringASearch_MakesAnEntryMatchAndStopMatching()
    {
        var scene = CreateScene([2]);
        scene.Tree.Search.SearchText = "Kick";
        Assert.Empty(scene.Tree.Search.SearchMatches);

        Rename(scene.LayerOfA(0), "Kick drum");
        Assert.Equal([scene.LayerNodeOfA(0)], scene.Tree.Search.SearchMatches);
        Assert.True(scene.LayerNodeOfA(0).Search.IsSearchMatch);

        Rename(scene.LayerOfA(0), "Snare");
        Assert.Empty(scene.Tree.Search.SearchMatches);
        Assert.False(scene.LayerNodeOfA(0).Search.IsSearchMatch);
    }

    [AvaloniaFact]
    public void AddItem_DuringASearch_CountsANewMatch()
    {
        var scene = CreateScene([1]);
        scene.Tree.Search.SearchText = "Echo";
        Assert.Equal(0, scene.Tree.Search.SearchMatchCount);

        scene.Layer.TextureModifierManager.Edits.AddItem(typeof(Echo));

        var added = NodeOf(scene, scene.Layer.TextureModifierManager.ManagerData.Items[0]);
        Assert.Equal(1, scene.Tree.Search.SearchMatchCount);
        Assert.True(added.Search.IsSearchMatch);
    }

    [AvaloniaFact]
    public void RemoveItem_DuringASearch_TakesTheMatchAway()
    {
        var (scene, echo) = WithARenamedEcho();
        scene.Tree.Search.SearchText = "Echo";
        Assert.Equal(1, scene.Tree.Search.SearchMatchCount);

        scene.Layer.TextureModifierManager.Edits.RemoveItem(echo);

        Assert.Equal(0, scene.Tree.Search.SearchMatchCount);
        Assert.Empty(scene.Tree.Search.SearchMatches);
    }

    [AvaloniaFact]
    public void LeaveSearch_WithAText_EmptiesTheTextAndKeepsTheFocus()
    {
        var scene = CreateScene([1]);
        var focusRequests = 0;
        scene.Tree.AttachView(new TreeViewHooks { FocusTree = () => focusRequests++ });
        scene.Tree.Search.SearchText = "Echo";

        scene.Tree.SearchCommands.LeaveSearch();

        Assert.Equal(string.Empty, scene.Tree.Search.SearchText);
        Assert.Equal(0, focusRequests);
    }

    [Fact]
    public void LeaveSearch_WithNoText_RequestsTheTreeFocus()
    {
        var scene = CreateScene([1]);
        var focusRequests = 0;
        scene.Tree.AttachView(new TreeViewHooks { FocusTree = () => focusRequests++ });

        scene.Tree.SearchCommands.LeaveSearch();

        Assert.Equal(1, focusRequests);
    }

    [AvaloniaFact]
    public void LeaveSearch_DuringADrag_CancelsTheDrag()
    {
        var scene = CreateScene([2]);
        var cancels = 0;
        scene.Tree.AttachView(new TreeViewHooks { CancelDrag = () => cancels++ });
        scene.Tree.Search.SearchText = "Echo";
        scene.Tree.Drag.BeginDrag(scene.LayerNodeOfA(0));

        scene.Tree.SearchCommands.LeaveSearch();

        Assert.Equal(1, cancels);
        Assert.Equal("Echo", scene.Tree.Search.SearchText);
    }

    [AvaloniaFact]
    public void MoveCursorToNextMatch_DuringADrag_CannotRun()
    {
        var scene = CreateScene([2]);
        scene.Tree.Drag.BeginDrag(scene.LayerNodeOfA(0));

        Assert.False(scene.Tree.SearchCommands.MoveCursorToNextMatchCommand.CanExecute(null));
        Assert.False(scene.Tree.SearchCommands.MoveCursorToPreviousMatchCommand.CanExecute(null));
    }

    [AvaloniaFact]
    public void MoveCursorToPreviousMatch_TwoMatches_MovesToTheMatchBefore()
    {
        var scene = CreateScene([2], s =>
        {
            s.LayerOfA(1).TextureModifierManager.Edits.AddItem(typeof(Echo));
            s.LayerOfA(0).TextureModifierManager.Edits.AddItem(typeof(Echo));
        });
        var first = NodeOf(scene, scene.LayerOfA(0).TextureModifierManager.ManagerData.Items[0]);
        var second = NodeOf(scene, scene.LayerOfA(1).TextureModifierManager.ManagerData.Items[0]);
        scene.Tree.Search.SearchText = "echo";
        scene.Tree.Selection.CursorNode = second;

        scene.Tree.SearchCommands.MoveCursorToPreviousMatch();

        Assert.Same(first, scene.Tree.Selection.CursorNode);
    }

    [AvaloniaFact]
    public void FocusTreeCommand_DuringADrag_CannotRun()
    {
        var scene = CreateScene([2]);
        scene.Tree.Drag.BeginDrag(scene.LayerNodeOfA(0));

        Assert.False(scene.Tree.SearchCommands.FocusTreeCommand.CanExecute(null));
    }
}
