// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.VisualTree;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using CMiX.Foundation;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Panels;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Performance;

// The inspector of the main window for a measure: a middle click on an entry of the tree shows its item, a click uses a part of it.
internal sealed class MeasuredInspector(MeasuredScreen screen)
{
    private Point target;

    public ContentControl Editor => screen.Inspector.FindControl<ContentControl>("editor")!;

    // The views of the Studio in the shown item, with the ones that are hidden.
    public int ViewCount => Editor.GetVisualDescendants().Count(part => part.GetType().Assembly == typeof(ViewsAssemblyMarker).Assembly);

    public int VisualCount => Editor.GetVisualDescendants().Count();

    // Not for the measured time. A selection is an undo step, so the history is empty after it.
    public void Show(IControl item)
    {
        var node = screen.NodeOf(item);
        screen.Tree.Selection.SelectedNode = node;
        screen.Tree.Inspector.Inspect(node);
        screen.UndoManager.Clear();
        Settle();
        AssertShows(item);
    }

    public void AimAtEntry(IControl item) => target = screen.PointAt(screen.NodeOf(item));

    public void MiddleClick()
    {
        screen.Input.MiddleClick(target);
        TestServiceProviderFactory.Pump();
    }

    // The pointer goes to the middle of the part.
    public void AimAt(Control part)
    {
        part.BringIntoView();
        Settle();
        target = screen.PointOn(part);
        screen.MoveTo(target);
    }

    public void Click()
    {
        screen.Input.Click(target);
        TestServiceProviderFactory.Pump();
    }

    public void Settle()
    {
        screen.Settle();
        TestWindows.StopPendingTimers();
    }

    // Runs the change with no animation of the sections.
    public void ChangeAtOnce(Action change)
    {
        var bodies = Editor.GetVisualDescendants().OfType<PanelCollapse>().ToList();
        var transitions = bodies.Select(body => body.Transitions).ToList();
        foreach (var body in bodies)
            body.Transitions = null;
        change();
        TestServiceProviderFactory.Pump();
        for (var i = 0; i < bodies.Count; i++)
            bodies[i].Transitions = transitions[i];
    }

    public Control PartOf(string caption, object? dataContext) =>
        Editor.GetVisualDescendants().OfType<Control>()
            .First(part => part is ICaptioned captioned && captioned.Caption == caption && ReferenceEquals(part.DataContext, dataContext));

    public T PartOf<T>(object? dataContext) where T : Control =>
        Editor.GetVisualDescendants().OfType<T>().First(part => ReferenceEquals(part.DataContext, dataContext));

    // A part that never showed can miss from the view.
    public bool ShowsPart(string caption, object? dataContext) =>
        Editor.GetVisualDescendants().OfType<Control>()
            .Any(part => part is ICaptioned captioned && captioned.Caption == caption && ReferenceEquals(part.DataContext, dataContext) && IsShown(part));

    public bool ShowsPart<T>(object? dataContext) where T : Control =>
        Editor.GetVisualDescendants().OfType<T>().Any(part => ReferenceEquals(part.DataContext, dataContext) && IsShown(part));

    public static bool IsShown(Control part) => part.IsEffectivelyVisible && part.Bounds.Height > 0;

    public void AssertShows(MeasuredKind kind)
    {
        AssertShows(kind.Item);
        if (kind.Modulator is null)
            return;

        var card = Editor.GetVisualDescendants().OfType<Card>().Single(part => ReferenceEquals(part.DataContext, kind.Modulator));
        Assert.True(IsShown(card));
        AssertHoldsTheViewOf(kind.Modulator, card);
    }

    private void AssertShows(IControl item)
    {
        Assert.Same(item, Editor.Content);
        var view = Editor.Presenter!.Child!;
        Assert.Same(item, view.DataContext);
        Assert.True(view.IsEffectivelyVisible);
        Assert.True(view.Bounds.Height > 0 || IsEmpty(view), $"The view of {item.GetType().Name} has no height.");
        if (item is ITextureFilter or ITextureSource or IModifier)
            AssertHoldsTheViewOf(item, Editor);
    }

    // The view of an item has the name of its type.
    private static void AssertHoldsTheViewOf(IControl item, Control parent) =>
        Assert.Contains(parent.GetVisualDescendants().OfType<Control>(), part => part.GetType().Name == item.GetType().Name && ReferenceEquals(part.DataContext, item));

    // A modifier with no setting has a view with no part.
    private static bool IsEmpty(Control view) => view.GetVisualDescendants().All(part => part is ContentPresenter or UserControl or Panel);
}
