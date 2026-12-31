// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Input;
using CMiX.Core.Compositing;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Texturing.Filters;
using CMiX.Foundation;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.UI.Controls.Texts;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Performance;

// Measures an add, a removal and a rename of a filter in the main window, with no search and with a search that finds one filter in each layer.
// The new filter and the new name match the search too, so the search stays. With no search every entry is open. Before each action the inspector
// shows a composition. A measured part holds the layout, and no drawing of a frame.
public class TreeSearchEditMeasureTests
{
    private const int WarmUpTurns = 3;

    [MeasureFact]
    public Task Edit_AFilterWithAndWithoutASearch_WritesTheTimes() => UiThread.Run(() =>
    {
        RunOn(MeasuredProject.Small, actions => ActionMeasure.WarmUp(actions, WarmUpTurns));
        RunOn(MeasuredProject.Medium, actions => ActionMeasure.RunInTurn(actions));
        RunOn(MeasuredProject.Large, actions => ActionMeasure.RunInTurn(actions));
    });

    private static void RunOn(MeasuredProject project, Action<IReadOnlyList<ActionMeasure>> run)
    {
        using var screen = MeasuredScreen.Show(project);
        new Measures(screen, run).Run();
    }

    private sealed class Measures(MeasuredScreen screen, Action<IReadOnlyList<ActionMeasure>> run)
    {
        private const string SearchWord = "wave";
        private const string NewName = "Wave on the left";

        private readonly MeasuredTreeAdd add = new(screen);
        private readonly PrefabManager filters = MiddleLayerOf(screen).TextureModifierManager;
        private readonly Wave wave = MiddleLayerOf(screen).TextureModifierManager.ManagerData.Items.OfType<Wave>().Single();
        private readonly IReadOnlyList<IControl> before = [.. MiddleLayerOf(screen).TextureModifierManager.ManagerData.Items];
        private string search = string.Empty;

        private TreeNode Node => screen.NodeOf(wave);
        private TextBoxEditable NameBox => screen.View.Entries.EntryOf(Node)!.NameText;

        public void Run()
        {
            screen.OpenEveryEntry();
            MeasureEdits();
            search = SearchWord;
            MeasureEdits();
        }

        private static Layer MiddleLayerOf(MeasuredScreen screen)
        {
            var layers = MeasuredScreen.LayersOf(screen.Compositions[0]);
            return layers[layers.Count / 2];
        }

        private void MeasureEdits() => run([AddOfAFilter(), RemoveOfAFilter(), StartOfARename(), EndOfARename()]);

        private ActionMeasure Measure(string name, Action<int> prepare, Action act, Action check)
        {
            var place = search.Length == 0 ? "no search" : "with a search";
            return new() { Project = screen.Project.Name, Name = $"{name}, {place}", Prepare = prepare, Act = _ => act(), Check = _ => check() };
        }

        // The project as it was at the start. The filter is selected and has the cursor and the focus.
        private void Ready()
        {
            screen.Tree.Inspector.Inspect(screen.NodeOf(screen.Compositions[0]));
            screen.UndoEverything();
            screen.Tree.Search.SearchText = search;
            // A change of the search text gives the cursor to the first match.
            screen.Tree.Selection.SelectByClick(Node);
            add.Select(wave);
            screen.UndoManager.Clear();
            Assert.Equal(before, filters.ManagerData.Items);
            Assert.Same(Node, screen.Tree.Selection.TargetNode);
            AssertShows(screen.Project.Layers);
        }

        private ActionMeasure AddOfAFilter() =>
            Measure("Add a filter",
                _ =>
                {
                    Ready();
                    add.OpenMenu(SearchWord, typeof(Wave));
                },
                add.Enter,
                () =>
                {
                    add.AssertMenuIsClosed();
                    var item = Assert.IsType<Wave>(Assert.Single(filters.ManagerData.Items.Except(before)));
                    Assert.Equal(before.ToList().IndexOf(wave) + 1, filters.ManagerData.Items.IndexOf(item));
                    Assert.Same(screen.NodeOf(item), screen.Tree.Selection.SelectedNode);
                    Assert.Same(screen.NodeOf(item), screen.Tree.Inspector.InspectedNode);
                    AssertShows(screen.Project.Layers + 1);
                });

        private ActionMeasure RemoveOfAFilter() =>
            Measure("Remove a filter",
                _ => Ready(),
                () => PressKey(Key.Delete, PhysicalKey.Delete),
                () =>
                {
                    Assert.Equal(before.Where(item => !ReferenceEquals(item, wave)), filters.ManagerData.Items);
                    AssertShows(screen.Project.Layers - 1);
                });

        // The key that opens the name box.
        private ActionMeasure StartOfARename() =>
            Measure("Start the rename of a filter",
                _ => Ready(),
                () => screen.Run(screen.Tree.ItemCommands.RenameSelectedByKeyCommand),
                () => Assert.True(NameBox.IsEditing));

        // Enter with a new name in the open name box.
        private ActionMeasure EndOfARename() =>
            Measure("Rename a filter with Enter",
                _ =>
                {
                    screen.Input.Type(NewName);
                    screen.Settle();
                    Assert.NotEqual(NewName, wave.Name.Value);
                },
                () => PressKey(Key.Enter, PhysicalKey.Enter),
                () =>
                {
                    Assert.False(NameBox.IsEditing);
                    Assert.Equal(NewName, wave.Name.Value);
                    Assert.Equal(NewName, NameBox.Text);
                    Assert.Equal(1, screen.UndoManager.StepCount);
                    AssertShows(screen.Project.Layers);
                });

        private void PressKey(Key key, PhysicalKey physicalKey)
        {
            screen.Input.PressKey(key, physicalKey);
            TestServiceProviderFactory.Pump();
        }

        // With a search the tree shows each wave and its parents. With no search it shows every entry.
        private void AssertShows(int waves)
        {
            var nodes = TreeWalk.AllEntries(screen.Tree.Roots).Where(node => node.Item is Wave).ToList();
            Assert.Equal(waves, nodes.Count);
            if (search.Length == 0)
            {
                Assert.False(screen.Tree.Search.IsSearchActive);
                screen.AssertShowsTheProject();
                return;
            }

            Assert.Equal(search, screen.Tree.Search.SearchText);
            Assert.Equal(nodes, screen.Tree.Search.SearchMatches);
            Assert.Equal(nodes, screen.View.Entries.ShownNodes().Where(node => node.Item is Wave));
        }
    }
}
