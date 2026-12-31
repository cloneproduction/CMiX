// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.VisualTree;
using CMiX.Core.Compositing;
using CMiX.Core.Texturing.Filters;
using CMiX.Foundation;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Presets;
using CMiX.Studio.Avalonia.Views.Shell.Menus;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Performance;

// Measures the popups of the main window: the Add menu and each letter of its search, the list of presets and the context menu of an entry.
// The measured part holds the input, the entries of the popup and their layout, and no drawing of a frame and no fade.
public class PopupMeasureTests
{
    private const int WarmUpTurns = 5;

    // Each call of the first open takes a window of its own, so the small project measures it. The Add menu lists items of the project, so
    // each size measures it. The other popups do not depend on the size.
    [MeasureFact]
    public Task Open_ThePopups_WritesTheTimes() => UiThread.Run(() =>
    {
        ActionMeasure.WarmUp([FirstOpenOfTheAddMenu(MeasuredProject.Small)], WarmUpTurns);
        RunOn(MeasuredProject.Small, actions => ActionMeasure.WarmUp(actions, WarmUpTurns), measures => measures.MeasureEveryPopup());

        ActionMeasure.RunInTurn([FirstOpenOfTheAddMenu(MeasuredProject.Small)]);
        RunOn(MeasuredProject.Small, actions => ActionMeasure.RunInTurn(actions), measures => measures.MeasureAddMenu());
        RunOn(MeasuredProject.Medium, actions => ActionMeasure.RunInTurn(actions), measures => measures.MeasureAddMenu());
        RunOn(MeasuredProject.Large, actions => ActionMeasure.RunInTurn(actions), measures => measures.MeasureEveryPopup());
    });

    private static void RunOn(MeasuredProject project, Action<IReadOnlyList<ActionMeasure>> run, Action<Measures> measure)
    {
        using var screen = MeasuredScreen.Show(project);
        measure(new Measures(screen, run));
    }

    // The window makes its Add menu at the first open.
    private static ActionMeasure FirstOpenOfTheAddMenu(MeasuredProject project)
    {
        MeasuredScreen screen = null!;
        return new ActionMeasure
        {
            Project = project.Name,
            Name = "Open the Add menu, the first time in a window",
            Prepare = _ =>
            {
                screen = MeasuredScreen.Show(project);
                ReadyForTheAddMenu(screen);
            },
            Act = _ => OpenAddMenu(screen),
            Check = _ =>
            {
                AssertAddMenuIsOpen(screen);
                screen.Dispose();
            },
        };
    }

    // The first layer is selected, and the pointer is on it. The menu opens at the pointer.
    private static void ReadyForTheAddMenu(MeasuredScreen screen)
    {
        var layer = MeasuredScreen.LayersOf(screen.Compositions[0])[0];
        screen.CloseEveryLayer();
        new MeasuredTreeAdd(screen).Select(layer);
        screen.PointAt(screen.NodeOf(layer));
        screen.UndoManager.Clear();
    }

    private static void OpenAddMenu(MeasuredScreen screen)
    {
        Assert.True(screen.Tree.ViewCommands.AddAtTargetCommand.CanExecute(null));
        screen.Tree.ViewCommands.AddAtTargetCommand.Execute(null);
        TestServiceProviderFactory.Pump();
    }

    private static void AssertAddMenuIsOpen(MeasuredScreen screen)
    {
        var menu = screen.View.MenuAddPanel;
        Assert.True(menu.IsOpen);
        Assert.True(menu.Card.IsEffectivelyVisible);
        Assert.True(menu.Card.Bounds.Height > 0);
        Assert.Contains(menu.List.EntryVisuals, entry => entry.IsEffectivelyVisible && entry.Bounds.Height > 0);
    }

    private sealed class Measures(MeasuredScreen screen, Action<IReadOnlyList<ActionMeasure>> run)
    {
        private const string SearchWord = "blur";

        private readonly Layer layer = MeasuredScreen.LayersOf(screen.Compositions[0])[0];

        private PanelAdd AddMenu => screen.View.MenuAddPanel;
        private Mosaic Mosaic => layer.TextureModifierManager.ManagerData.Items.OfType<Mosaic>().Single();
        private Blur Blur => layer.TextureModifierManager.ManagerData.Items.OfType<Blur>().Single();
        private SelectorPreset Presets => screen.Inspector.GetVisualDescendants().OfType<SelectorPreset>().Single();

        public void MeasureEveryPopup()
        {
            MeasureAddMenu();
            MeasurePresets();
            MeasureContextMenu();
        }

        private ActionMeasure Measure(string name, Action prepare, Action act, Action check) =>
            new() { Project = screen.Project.Name, Name = name, Prepare = _ => prepare(), Act = _ => act(), Check = _ => check() };

        // One turn opens the menu and types the word, one letter for each action.
        public void MeasureAddMenu()
        {
            ReadyForTheAddMenu(screen);
            OpenAddMenu(screen);
            var open = Measure("Open the Add menu, after the first time",
                () =>
                {
                    AddMenu.Close();
                    TestServiceProviderFactory.Pump();
                    Assert.False(AddMenu.IsOpen);
                    ReadyForTheAddMenu(screen);
                },
                () => OpenAddMenu(screen),
                () =>
                {
                    AssertAddMenuIsOpen(screen);
                    Assert.Empty(AddMenu.List.SearchText);
                });
            var letters = Enumerable.Range(1, SearchWord.Length).Select(count =>
                Measure($"Type letter {count} in the Add menu", Settle, () => Type(SearchWord[count - 1]), () => AssertFinds(SearchWord[..count])));
            run([open, .. letters]);
            Assert.Equal(typeof(Blur), AddMenu.HighlightedAdd!.Type);
            AddMenu.Close();
            TestServiceProviderFactory.Pump();
        }

        private void Type(char letter)
        {
            screen.Input.Type(letter.ToString());
            TestServiceProviderFactory.Pump();
        }

        private void AssertFinds(string text)
        {
            AssertAddMenuIsOpen(screen);
            Assert.Equal(text, AddMenu.List.SearchText);
            Assert.NotNull(AddMenu.HighlightedAdd);
        }

        // The inspector makes a new list of presets for each filter that it shows after a filter of another type.
        private void MeasurePresets()
        {
            var point = default(Point);
            void Open()
            {
                screen.Input.Click(point);
                TestServiceProviderFactory.Pump();
            }

            void Ready()
            {
                Settle();
                point = screen.Window.CenterOf(Presets.Toggle);
                screen.MoveTo(point);
                Assert.False(Presets.Toggle.IsChecked);
            }

            run(
            [
                Measure("Open the preset list, the first time for a shown filter",
                    () =>
                    {
                        Inspect(Mosaic);
                        Inspect(Blur);
                        Ready();
                    },
                    Open,
                    AssertPresetsAreOpen),
                Measure("Open the preset list, after the first time",
                    () =>
                    {
                        Presets.Toggle.IsChecked = false;
                        TestServiceProviderFactory.Pump();
                        Ready();
                    },
                    Open,
                    AssertPresetsAreOpen),
            ]);
            Presets.Toggle.IsChecked = false;
            TestServiceProviderFactory.Pump();
        }

        private void AssertPresetsAreOpen()
        {
            Assert.True(Presets.Toggle.IsChecked);
            Assert.True(Presets.List.IsEffectivelyVisible);
            Assert.Equal(BlurPresets.All().Count(), Presets.List.EntryVisuals.Count);
            Assert.Contains(Presets.List.EntryVisuals, entry => entry.Bounds.Height > 0);
        }

        // A right click selects the entry too.
        private void MeasureContextMenu()
        {
            var node = screen.NodeOf(layer);
            var point = default(Point);
            run([Measure("Open the context menu of a layer",
                () =>
                {
                    screen.View.Menu?.Close();
                    TestServiceProviderFactory.Pump();
                    screen.Tree.Selection.SelectedNode = screen.NodeOf(screen.Compositions[0]);
                    screen.UndoManager.Clear();
                    point = screen.PointAt(node);
                },
                () =>
                {
                    screen.Input.RightClick(point);
                    TestServiceProviderFactory.Pump();
                },
                () =>
                {
                    Assert.Same(node, screen.Tree.Selection.SelectedNode);
                    var menu = screen.View.Menu!;
                    Assert.True(menu.IsOpen);
                    Assert.True(menu.Bounds.Height > 0);
                    Assert.All(menu.GetRealizedContainers(), entry => Assert.True(entry.Bounds.Height > 0));
                })]);
            screen.View.Menu!.Close();
            TestServiceProviderFactory.Pump();
        }

        private void Inspect(IControl item)
        {
            screen.Tree.Inspector.Inspect(screen.NodeOf(item));
            TestServiceProviderFactory.Pump();
        }

        private void Settle()
        {
            screen.Settle();
            TestWindows.StopPendingTimers();
        }
    }
}
