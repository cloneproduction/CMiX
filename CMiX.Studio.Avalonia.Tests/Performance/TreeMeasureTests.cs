// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using CMiX.Core.Compositing;
using CMiX.Core.Texturing.Filters;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views.Tree;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Performance;

// Measures the tree in the main window: the open of its entries, a scroll, a selection of one entry and of 50 entries, and each letter of
// a search. The measured part holds the input and the layout, and no drawing of a frame. The inspector shows an item that does not change.
public class TreeMeasureTests
{
    private const int WarmUpTurns = 5;
    private const int SelectedEntries = 50;

    // The steps of a scroll that follow each other, then the scroll goes on at another part of the tree.
    private const int StepsPerPart = 10;
    private static double[] Parts => [0, 0.5, 0.9, 0.25, 0.75];

    [MeasureFact]
    public Task Use_TheTree_WritesTheTimes() => UiThread.Run(() =>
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
        private const string OpenTree = "open tree";
        private const string ClosedTree = "closed tree";
        private const string SearchWord = "wave";

        private readonly Composition composition = screen.Compositions[0];
        private string tree = ClosedTree;

        private ScrollViewer Scroller => screen.View.Scroller;

        private TextBox SearchField => screen.Window.GetVisualDescendants().OfType<TextBoxSearchTree>().Single().Field
            .GetVisualDescendants().OfType<TextBox>().First();

        public void Run()
        {
            screen.Tree.Inspector.Inspect(screen.NodeOf(composition));
            screen.CloseEveryLayer();
            screen.Settle();
            MeasureOpenEveryEntry();
            MeasureSearch();

            tree = OpenTree;
            screen.OpenEveryEntry();
            screen.Settle();
            MeasureScroll("one step of the wheel", () => screen.Input.WheelDown(screen.Window.CenterOf(Scroller)));
            MeasureScroll("one page", Scroller.PageDown);
            MeasureSelectOne();
            MeasureSelectMany();
        }

        private ActionMeasure Measure(string name, Action<int> prepare, Action act, Action check) =>
            new() { Project = screen.Project.Name, Name = $"{name}, {tree}", Prepare = prepare, Act = _ => act(), Check = _ => check() };

        // The command of the key that opens one more level, two times: the layers, then the items in them.
        private void MeasureOpenEveryEntry()
        {
            screen.MoveTo(screen.Window.CenterOf(Scroller));
            run(
            [
                Measure("Open every layer",
                    _ =>
                    {
                        screen.CloseEveryLayer();
                        foreach (var node in Entries().Where(node => node.Item is not Composition))
                            Assert.False(node.IsExpanded);
                        Settle();
                    },
                    OpenLevel,
                    () =>
                    {
                        Assert.All(Entries().Where(node => node.Item is Layer), node => Assert.True(node.IsExpanded));
                        screen.AssertShowsTheProject();
                    }),
                Measure("Open every item in the open layers",
                    _ => Settle(),
                    OpenLevel,
                    () =>
                    {
                        Assert.All(Entries().Where(node => node.Children.Count > 0), node => Assert.True(node.IsExpanded));
                        Assert.Equal(Entries(), screen.View.Entries.ShownNodes());
                        screen.AssertShowsTheProject();
                    }),
            ]);
            screen.CloseEveryLayer();
        }

        private void OpenLevel()
        {
            Assert.True(screen.Tree.OpenCommands.OpenLevelCommand.CanExecute(null));
            screen.Tree.OpenCommands.OpenLevelCommand.Execute(null);
            TestServiceProviderFactory.Pump();
        }

        // Each letter is one action. Escape ends the search, and the tree is as it was.
        private void MeasureSearch()
        {
            screen.Tree.Selection.SelectedNode = screen.NodeOf(composition);
            screen.Tree.SearchCommands.FocusSearch();
            TestServiceProviderFactory.Pump();
            Assert.True(SearchField.IsFocused);

            var letters = Enumerable.Range(1, SearchWord.Length).Select(count =>
                Measure($"Type letter {count} of a search", _ => Settle(), () => Type(SearchWord[count - 1]), () => AssertFinds(SearchWord[..count])));
            var end = Measure("End a search with Escape",
                _ =>
                {
                    Assert.Equal(screen.Project.Layers, screen.Tree.Search.SearchMatches.Count(node => node.Item is Wave));
                    Settle();
                },
                () =>
                {
                    screen.Input.PressKey(Key.Escape, PhysicalKey.Escape);
                    TestServiceProviderFactory.Pump();
                },
                () =>
                {
                    Assert.False(screen.Tree.Search.IsSearchActive);
                    screen.AssertShowsTheProject();
                    screen.Tree.Selection.SelectedNode = screen.NodeOf(composition);
                    screen.CloseEveryLayer();
                });
            run([.. letters, end]);
        }

        private void Type(char letter)
        {
            screen.Input.Type(letter.ToString());
            TestServiceProviderFactory.Pump();
        }

        private void AssertFinds(string text)
        {
            Assert.Equal(text, screen.Tree.Search.SearchText);
            Assert.NotEmpty(screen.Tree.Search.SearchMatches);
            Assert.All(screen.Tree.Search.SearchMatches, node => Assert.Contains(text, node.ShownName, StringComparison.OrdinalIgnoreCase));
            Assert.Empty(screen.Tree.Search.SearchMatches.Except(screen.View.Entries.ShownNodes()));
        }

        private void MeasureScroll(string name, Action scroll)
        {
            var before = 0.0;
            screen.MoveTo(screen.Window.CenterOf(Scroller));
            run([Measure($"Scroll {name}",
                number =>
                {
                    if (number % StepsPerPart == 0)
                        screen.View.Context.ScrollTo(Scroller.Extent.Height * Parts[number / StepsPerPart % Parts.Length]);
                    Settle();
                    before = Scroller.Offset.Y;
                },
                () =>
                {
                    scroll();
                    TestServiceProviderFactory.Pump();
                },
                () =>
                {
                    Assert.True(Scroller.Offset.Y > before || IsAtTheEnd);
                    screen.AssertShowsTheProject();
                })]);
        }

        private bool IsAtTheEnd => Scroller.Offset.Y >= Scroller.Extent.Height - Scroller.Viewport.Height;

        // A plain click. It does not change the inspector.
        private void MeasureSelectOne()
        {
            var layers = MeasuredScreen.LayersOf(composition);
            var point = default(Point);
            TreeNode clicked = null!;
            run([Measure("Select one entry",
                number =>
                {
                    clicked = screen.NodeOf(layers[number % 2].ModelEntityManager.ManagerData.Items[1]);
                    screen.UndoManager.Clear();
                    point = screen.PointAt(clicked);
                    Assert.NotSame(clicked, screen.Tree.Selection.SelectedNode);
                },
                () =>
                {
                    screen.Input.Click(point);
                    TestServiceProviderFactory.Pump();
                },
                () =>
                {
                    Assert.Same(clicked, screen.Tree.Selection.SelectedNode);
                    Assert.Equal([clicked], screen.Tree.Selection.SelectedNodes);
                    Assert.Same(screen.NodeOf(composition), screen.Tree.Inspector.InspectedNode);
                })]);
        }

        // A Shift click on the last entry, after a click on the first one.
        private void MeasureSelectMany()
        {
            var entries = screen.View.Entries.ShownNodes().Skip(1).Take(SelectedEntries).ToList();
            var point = default(Point);
            run([Measure($"Select {entries.Count} entries",
                _ =>
                {
                    screen.Tree.Selection.SelectByClick(entries[0]);
                    screen.UndoManager.Clear();
                    point = screen.PointAt(entries[^1]);
                    Assert.Equal([entries[0]], screen.Tree.Selection.SelectedNodes);
                },
                () =>
                {
                    screen.Input.ShiftClick(point);
                    TestServiceProviderFactory.Pump();
                },
                () => Assert.Equal(entries, screen.Tree.Selection.SelectedNodes))]);
        }

        private IReadOnlyList<TreeNode> Entries() => TreeWalk.AllEntries(screen.Tree.Roots).ToList();

        private void Settle()
        {
            screen.Settle();
            TestWindows.StopPendingTimers();
        }
    }
}
