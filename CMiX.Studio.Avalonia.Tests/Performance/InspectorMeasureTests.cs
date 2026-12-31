// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.VisualTree;
using CMiX.Core.Compositing;
using CMiX.Core.Entities;
using CMiX.Core.Prefabs;
using CMiX.Core.Texturing.Filters;
using CMiX.Foundation;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Texturing;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Panels;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Performance;

// Measures the inspector, in the main window with an open tree: a middle click on an entry of the tree, until the editor of the item shows,
// then a click that opens a section. A plain click only selects. The measured part holds the input and the layout, and no drawing of a frame.
// The open of a section holds the first layout of its content, and not the frames of the animation.
public class InspectorMeasureTests
{
    private const int WarmUpTurns = 5;

    [MeasureFact]
    public Task Click_ItemsForTheInspector_WritesTheTimes() => UiThread.Run(() =>
    {
        RunOn(MeasuredProject.Small, actions => ActionMeasure.WarmUp(actions, WarmUpTurns));
        RunOn(MeasuredProject.Medium, actions => ActionMeasure.RunInTurn(actions));
        RunOn(MeasuredProject.Large, actions => ActionMeasure.RunInTurn(actions));
    });

    private static void RunOn(MeasuredProject project, Action<IReadOnlyList<ActionMeasure>> run)
    {
        using var screen = MeasuredScreen.Show(project);
        screen.OpenEveryEntry();
        new Measures(screen, run).Run();
    }

    private sealed class Measures(MeasuredScreen screen, Action<IReadOnlyList<ActionMeasure>> run)
    {
        private readonly Layer layer = MeasuredScreen.LayersOf(screen.Compositions[0])[0];
        private readonly Layer other = MeasuredScreen.LayersOf(screen.Compositions[0])[1];

        private MeasuredScreen Screen => screen;

        private ContentControl Editor => screen.Inspector.FindControl<ContentControl>("editor")!;

        private ActionMeasure ClickAnEntity => ClickOfTheSameKind("an entity, after another entity", EntityOf(layer), EntityOf(other));
        private ActionMeasure ClickAFilter => ClickOfAnotherKind("a filter, after an entity", EntityOf(other), FilterOf<Blur>(other));
        private IReadOnlyList<ActionMeasure> ClickAFilterWithModulators =>
            ClickThatShowsCards("a filter with 2 modulators, after another filter", FilterOf<Blur>(other), FilterOf<Wave>(other), 0);
        private IReadOnlyList<ActionMeasure> ClickALayer =>
            ClickThatShowsCards("a layer, after a filter with 2 modulators", FilterOf<Wave>(other), other, 1);
        private ActionMeasure ClickAnEntityAfterALayer => ClickOfAnotherKind("an entity, after a layer", other, EntityOf(layer));

        public void Run()
        {
            // The large project measures every case. The other one shows whether a click grows with the project.
            if (screen.Project == MeasuredProject.Medium)
            {
                run([ClickAnEntity, ClickAFilter]);
                return;
            }

            // Each click starts from the item of the click before it.
            run([ClickAnEntity, ClickAFilter, .. ClickAFilterWithModulators, .. ClickALayer, ClickAnEntityAfterALayer]);
            MeasureClickOnAModulator();
            MeasureOpen("the Material section of an entity", EntityOf(layer), () => SectionOf("Material"));
            MeasureOpen("the Transform section of a filter", FilterOf<Blur>(layer), () => SectionOf("Transform"));
            MeasureOpen("the card of a modulator", FilterOf<Wave>(layer), () => ExpanderOf(CardOf(ModulatorsOf(layer)[0])));
        }

        private static Entity EntityOf(Layer layer) => (Entity)layer.ModelEntityManager.ManagerData.Items[1];

        private static T FilterOf<T>(Layer layer) => layer.TextureModifierManager.ManagerData.Items.OfType<T>().Single();

        private static IReadOnlyList<IControl> ModulatorsOf(Layer layer) => FilterOf<Wave>(layer).ModulatorManager.ManagerData.Items;

        private ActionMeasure Measure(string name, Action prepare, Action act, Action check) =>
            new() { Project = screen.Project.Name, Name = $"{name}, open tree", Prepare = _ => prepare(), Act = _ => act(), Check = _ => check() };

        private ActionMeasure ClickOfTheSameKind(string name, IControl shown, IControl clicked) => Click(name, shown, clicked, 0);

        private ActionMeasure ClickOfAnotherKind(string name, IControl shown, IControl clicked) => Click(name, shown, clicked, 1);

        private ActionMeasure Click(string name, IControl shown, IControl clicked, int newViews)
        {
            var click = new EntryClick(this, shown, clicked, newViews);
            return Measure($"Click {name}", click.Prepare,
                () =>
                {
                    click.Act();
                    TestServiceProviderFactory.Pump();
                }, click.Check);
        }

        // The item has cards, so the first frame and the bodies of the cards have a line each.
        private IReadOnlyList<ActionMeasure> ClickThatShowsCards(string name, IControl shown, IControl clicked, int newViews)
        {
            var click = new EntryClick(this, shown, clicked, newViews);
            return ActionMeasure.InTwoParts(screen.Project.Name, $"Click {name}, open tree", _ => click.Prepare(), click.Act,
                _ =>
                {
                    click.Check();
                    AssertShowsTheBodyOfEachCard();
                });
        }

        private void AssertShowsTheBodyOfEachCard()
        {
            var cards = Editor.GetVisualDescendants().OfType<Card>().ToList();
            Assert.NotEmpty(cards);
            Assert.All(cards, card => Assert.Contains(card.GetVisualDescendants().OfType<UserControl>(),
                view => ReferenceEquals(view.DataContext, card.DataContext) && MeasuredInspector.IsShown(view)));
        }

        // A middle click on the entry of an item, while the inspector shows another item. An item of the same kind takes the view that shows.
        // Another item gets a new view. Two filters are of one kind: only the view in it is new.
        private sealed class EntryClick(Measures measures, IControl shown, IControl clicked, int newViews)
        {
            private readonly MeasuredScreen screen = measures.Screen;
            private int viewsBefore;
            private Point point;

            public void Prepare()
            {
                if (!ReferenceEquals(shown, measures.Editor.Content))
                    measures.Inspect(shown);
                measures.AssertShows(shown);
                screen.UndoManager.Clear();
                point = screen.PointAt(screen.NodeOf(clicked));
                viewsBefore = screen.Inspector.EditorViewsBuilt;
            }

            public void Act() => screen.Input.MiddleClick(point);

            public void Check()
            {
                var node = screen.NodeOf(clicked);
                Assert.Same(node, screen.Tree.Selection.SelectedNode);
                Assert.Same(node, screen.Tree.Inspector.InspectedNode);
                Assert.Equal(viewsBefore + newViews, screen.Inspector.EditorViewsBuilt);
                measures.AssertShows(clicked);
            }
        }

        // A modulator has no entry in the tree. A click on the name of its card selects it in the inspector.
        private void MeasureClickOnAModulator()
        {
            Inspect(FilterOf<Wave>(layer));
            var modulators = FilterOf<Wave>(layer).ModulatorManager;
            var card = CardOf(modulators.ManagerData.Items[1]);
            var name = card.HeaderToggle!.GetVisualDescendants().OfType<TextBlock>().First(text => text.Name == "textDisplay");
            var point = PointInViewOf(name);
            screen.MoveTo(point);
            run([Measure("Click a modulator in the inspector, after another modulator",
                () =>
                {
                    modulators.SelectedItem = (IPrefab)modulators.ManagerData.Items[0];
                    screen.UndoManager.Clear();
                    Settle();
                    Assert.False(card.IsSelected);
                },
                () =>
                {
                    screen.Input.Click(point);
                    TestServiceProviderFactory.Pump();
                },
                () =>
                {
                    Assert.Same(modulators.ManagerData.Items[1], modulators.SelectedItem);
                    Assert.True(card.IsSelected);
                })]);
        }

        // A click on the chevron of a closed section.
        private void MeasureOpen(string name, IControl shown, Func<Expander> find)
        {
            Inspect(shown);
            var section = find();
            var toggle = section.GetVisualDescendants().OfType<ToggleButton>().First(part => part.Name == "PART_toggle");
            var chevron = toggle.GetVisualDescendants().OfType<Chevron>().First(part => part.IsEffectivelyVisible);
            var body = section.GetVisualDescendants().OfType<PanelCollapse>().First();
            CloseAtOnce(section, body);
            var point = PointInViewOf(chevron);
            screen.MoveTo(point);
            run([Measure($"Open {name}",
                () =>
                {
                    CloseAtOnce(section, body);
                    Settle();
                    Assert.False(body.Child!.IsVisible);
                },
                () =>
                {
                    screen.Input.Click(point);
                    TestServiceProviderFactory.Pump();
                },
                () =>
                {
                    Assert.True(section.IsExpanded);
                    Assert.True(body.Child!.IsEffectivelyVisible);
                    Assert.True(body.Child.Bounds.Height > 0);
                    AssertShows(shown);
                })]);
        }

        // With no animation of the height.
        private static void CloseAtOnce(Expander section, PanelCollapse body)
        {
            var transitions = body.Transitions;
            body.Transitions = null;
            section.SetCurrentValue(Expander.IsExpandedProperty, false);
            TestServiceProviderFactory.Pump();
            Assert.Equal(0, body.Progress);
            body.Transitions = transitions;
        }

        // The inspector shows the item, and it is the selected one. A selection is an undo step, so the history starts after it.
        private void Inspect(IControl item)
        {
            var node = screen.NodeOf(item);
            screen.Tree.Selection.SelectedNode = node;
            screen.Tree.Inspector.Inspect(node);
            screen.UndoManager.Clear();
            screen.Settle();
            AssertShows(item);
        }

        private Point PointInViewOf(Control part)
        {
            part.BringIntoView();
            screen.Settle();
            return screen.Window.CenterOf(part);
        }

        private void Settle()
        {
            screen.Settle();
            TestWindows.StopPendingTimers();
        }

        private void AssertShows(IControl item)
        {
            Assert.Same(item, Editor.Content);
            var view = Editor.Presenter!.Child!;
            Assert.Same(item, view.DataContext);
            Assert.True(view.IsEffectivelyVisible);
            Assert.True(view.Bounds.Height > 0);
            if (item is ITextureFilter)
                Assert.Same(item, Editor.GetVisualDescendants().OfType<PanelFilter>().Single().DataContext);
        }

        private ExpanderIndented SectionOf(string header) =>
            Editor.GetVisualDescendants().OfType<ExpanderIndented>().Single(section => Equals(section.Header, header));

        private Card CardOf(IControl item) => Editor.GetVisualDescendants().OfType<Card>().Single(card => ReferenceEquals(card.DataContext, item));

        private static Expander ExpanderOf(Card card) => card.GetVisualDescendants().OfType<Expander>().First();
    }
}
