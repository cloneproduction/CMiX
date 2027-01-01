// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.IO;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Foundation;
using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Undo;
using CMiX.Studio.Avalonia.Shell.Editing;
using CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Curves;
using CMiX.UI.Controls.Curves;
using CMiX.UI.Controls.Number;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Menus;
using CMiX.UI.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using CoreCurve = CMiX.Core.Curves.Curve;
using CoreCurvePoint = CMiX.Core.Curves.CurvePoint;
using CoreCurvePointShape = CMiX.Core.Curves.CurvePointShape;

namespace CMiX.Studio.Avalonia.Tests.Views.Curves;

// The curve editor of a value: the sync of the value, one undo step for a drag, the tools under the graph, the fields of the active point and the keys of the map.
public class EditorCurveValueTests : IDisposable
{
    private const double EditorWidth = 300;
    private const float Near = 0.01f;

    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private sealed record Shown(Window Window, EditorCurveValue View, EditorCurve Editor);

    // The window holds the shortcut map, as the main window does.
    private sealed class WindowContextWithShortcuts
    {
        public WindowContextWithShortcuts(ShortcutMap shortcuts) => Shortcuts = shortcuts;

        public ShortcutMap Shortcuts { get; }
    }

    private static GenericValue<CoreCurve> CreateActiveCurve(IServiceProvider provider, CoreCurve curve)
    {
        var value = provider.GetRequiredService<GenericValue<CoreCurve>>();
        value.Value = curve;
        value.SetDefaults();
        provider.GetRequiredService<ControlRegistry>().ActivateAll();
        return value;
    }

    private static CoreCurve WithMiddlePoint() => new(
    [
        new CoreCurvePoint(0f, 0f, CoreCurvePointShape.Smooth, 0f),
        new CoreCurvePoint(0.5f, 0.5f, CoreCurvePointShape.Smooth, 0f),
        new CoreCurvePoint(1f, 1f, CoreCurvePointShape.Smooth, 0f),
    ]);

    // The view is in a stack, as in a card. The card reserves the trailing cell of its fields, as PanelShader does.
    // The window has room around it, so the mouse reaches the points at the edges.
    private Shown Show(GenericValue<CoreCurve> value, object? windowContext)
    {
        var view = new EditorCurveValue { Value = value, Width = EditorWidth };
        var card = new StackPanel();
        ContentControlSlots.SetKeepsEmptyTrailing(card, true);
        card.Children.Add(view);
        var window = windows.Add(new Window { Content = new Border { Padding = new Thickness(20), Child = card }, Width = 340, Height = 500, DataContext = windowContext });
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return new Shown(window, view, view.GetVisualDescendants().OfType<EditorCurve>().Single());
    }

    private Shown Show(GenericValue<CoreCurve> value) => Show(value, null);

    // The place of a point of unit space in the window, with Y up.
    private static Point At(Shown shown, double x, double y)
    {
        var size = shown.Editor.Bounds.Size;
        return shown.Editor.TranslatePoint(new Point(x * size.Width, size.Height - y * size.Height), shown.Window)!.Value;
    }

    private static ListBoxItem ItemOf(Shown shown, CurvePointShape shape) =>
        shown.View.GetVisualDescendants().OfType<ListBoxItem>().Single(item => Equals(item.Content, shape));

    [AvaloniaTheory]
    [InlineData(CurvePointShape.Smooth, "CurveSmooth", "Smooth")]
    [InlineData(CurvePointShape.Corner, "CurveCorner", "Corner")]
    [InlineData(CurvePointShape.Hold, "CurveHold", "Hold")]
    public void ItemOfAShape_Shown_IsItsIconWithItsNameAsTooltip(CurvePointShape shape, string iconKey, string tip)
    {
        var shown = Show(CreateActiveCurve(TestServiceProviderFactory.Create(), CoreCurve.Identity()));

        var icon = ItemOf(shown, shape).GetVisualDescendants().OfType<AppIcon>().Single();

        Assert.Equal(iconKey, icon.IconKey);
        Assert.Equal(tip, ToolTip.GetTip(icon)?.ToString());
    }

    [AvaloniaFact]
    public void ItemOfAShape_InChinese_HasAChineseTooltip()
    {
        var shown = Show(CreateActiveCurve(TestServiceProviderFactory.Create(), CoreCurve.Identity()));
        var icon = ItemOf(shown, CurvePointShape.Hold).GetVisualDescendants().OfType<AppIcon>().Single();

        LanguageScope.Run(new() { ["CurvePointShape|Hold"] = "保持" }, () => Assert.Equal("保持", ToolTip.GetTip(icon)));
    }

    [AvaloniaFact]
    public void Show_AValue_GivesTheEditorASyncOfThatValue()
    {
        var value = CreateActiveCurve(TestServiceProviderFactory.Create(), WithMiddlePoint());

        var shown = Show(value);

        var sync = Assert.IsType<CurveEditSync>(shown.Editor.DataContext);
        Assert.Same(sync.Editor, shown.Editor.Curve);
        Assert.Equal(3, shown.Editor.Curve!.Points.Count);
        Assert.Same(value.ResetCommand, shown.Editor.ResetCommand);
    }

    [AvaloniaFact]
    public void Value_ANewOne_BuildsANewSyncAndReleasesTheOld()
    {
        var provider = TestServiceProviderFactory.Create();
        var first = CreateActiveCurve(provider, CoreCurve.Identity());
        var shown = Show(first);
        var oldSync = Assert.IsType<CurveEditSync>(shown.Editor.DataContext);
        var second = CreateActiveCurve(provider, WithMiddlePoint());

        shown.View.Value = second;
        oldSync.Editor.Add(0.5f, 0.25f);

        var newSync = Assert.IsType<CurveEditSync>(shown.Editor.DataContext);
        Assert.NotSame(oldSync, newSync);
        Assert.Equal(3, shown.Editor.Curve!.Points.Count);
        Assert.Equal(CoreCurve.Identity(), first.Value);
    }

    [AvaloniaFact]
    public void Drag_OfAPoint_IsOneUndoStep()
    {
        var provider = TestServiceProviderFactory.Create();
        var undoManager = provider.GetRequiredService<UndoManager>();
        var value = CreateActiveCurve(provider, WithMiddlePoint());
        var shown = Show(value);

        PointerInput.Drag(shown.Window, At(shown, 0.5, 0.5), At(shown, 0.55, 0.6), At(shown, 0.6, 0.7), At(shown, 0.6, 0.75));

        Assert.Equal(0.6f, value.Value.Points[1].X, Near);
        Assert.Equal(0.75f, value.Value.Points[1].Y, Near);
        Assert.Equal(1, undoManager.StepCount);
        undoManager.Undo();
        Assert.Equal(WithMiddlePoint(), value.Value);
    }

    [AvaloniaFact]
    public void Click_OnAShapeItem_ChangesTheShapeOfTheSelectedPoint()
    {
        var value = CreateActiveCurve(TestServiceProviderFactory.Create(), WithMiddlePoint());
        var shown = Show(value);
        shown.Editor.Curve!.Select(1);
        Dispatcher.UIThread.RunJobs();
        Assert.True(ItemOf(shown, CurvePointShape.Smooth).IsSelected);

        PointerInput.Click(shown.Window, PointerInput.CenterOf(shown.Window, ItemOf(shown, CurvePointShape.Hold)));

        Assert.Equal(CoreCurvePointShape.Hold, value.Value.Points[1].Shape);
        Assert.True(ItemOf(shown, CurvePointShape.Hold).IsSelected);
        Assert.False(ItemOf(shown, CurvePointShape.Smooth).IsSelected);
    }

    [AvaloniaFact]
    public void RightClick_OnAShapeItem_KeepsTheShapeAndOpensTheMenuOfTheList()
    {
        var value = CreateActiveCurve(TestServiceProviderFactory.Create(), WithMiddlePoint());
        var shown = Show(value);
        shown.Editor.Curve!.Select(1);
        Dispatcher.UIThread.RunJobs();

        PointerInput.Click(shown.Window, ItemOf(shown, CurvePointShape.Hold), MouseButton.Right);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(WithMiddlePoint(), value.Value);
        Assert.True(shown.View.FindControl<ListBox>("listBoxShape")!.ContextMenu!.IsOpen);
    }

    // The real mouse: a disabled control takes no pointer event, so the click goes to the part around it.
    [AvaloniaFact]
    public void RightClick_OnTheXOfNoPoint_OpensTheMenuOfTheCard()
    {
        var shown = Show(CreateActiveCurve(TestServiceProviderFactory.Create(), WithMiddlePoint()));
        var card = (Panel)shown.View.Parent!;
        card.Background = Brushes.Black;
        ContextMenuOpener.Attach(card, () => new ContextMenu { Items = { new MenuItem { Header = "Card" } } });
        var field = shown.View.FindControl<DragValue>("dragValueX")!;
        Assert.False(field.IsEffectivelyEnabled);

        PointerInput.Click(shown.Window, PointerInput.CenterOf(shown.Window, field), MouseButton.Right);

        Assert.Null(field.ContextMenu);
        Assert.True(card.ContextMenu!.IsOpen);
    }

    [AvaloniaFact]
    public void Show_WithNoSelection_SelectsNoShapeItem()
    {
        var value = CreateActiveCurve(TestServiceProviderFactory.Create(), WithMiddlePoint());

        var shown = Show(value);

        Assert.All(shown.View.GetVisualDescendants().OfType<ListBoxItem>(), item => Assert.False(item.IsSelected));
    }

    [AvaloniaFact]
    public void Click_OnAShapeItemWithNoSelection_ChangesNothingAndSelectsNoShapeItem()
    {
        var value = CreateActiveCurve(TestServiceProviderFactory.Create(), WithMiddlePoint());
        var shown = Show(value);

        PointerInput.Click(shown.Window, PointerInput.CenterOf(shown.Window, ItemOf(shown, CurvePointShape.Hold)));
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(WithMiddlePoint(), value.Value);
        Assert.All(shown.View.GetVisualDescendants().OfType<ListBoxItem>(), item => Assert.False(item.IsSelected));
    }

    [AvaloniaFact]
    public void Click_OnTheShapeItemOfTheSelectedPoint_AddsNoUndoStep()
    {
        var provider = TestServiceProviderFactory.Create();
        var undoManager = provider.GetRequiredService<UndoManager>();
        var value = CreateActiveCurve(provider, WithMiddlePoint());
        var shown = Show(value);
        shown.Editor.Curve!.Select(1);
        Dispatcher.UIThread.RunJobs();

        PointerInput.Click(shown.Window, PointerInput.CenterOf(shown.Window, ItemOf(shown, CurvePointShape.Smooth)));

        Assert.Equal(0, undoManager.StepCount);
        Assert.True(ItemOf(shown, CurvePointShape.Smooth).IsSelected);
    }

    [AvaloniaFact]
    public void Detach_FromTheWindow_ReleasesTheSync()
    {
        var value = CreateActiveCurve(TestServiceProviderFactory.Create(), CoreCurve.Identity());
        var shown = Show(value);
        var sync = Assert.IsType<CurveEditSync>(shown.Editor.DataContext);

        ((StackPanel)shown.View.Parent!).Children.Remove(shown.View);
        Dispatcher.UIThread.RunJobs();
        sync.Editor.Add(0.5f, 0.25f);

        Assert.Null(shown.Editor.DataContext);
        Assert.Equal(CoreCurve.Identity(), value.Value);
    }

    private static CoreCurve WithTwoMiddlePoints() => new(
    [
        new CoreCurvePoint(0f, 0f, CoreCurvePointShape.Smooth, 0f),
        new CoreCurvePoint(0.3f, 0.7f, CoreCurvePointShape.Hold, 0f),
        new CoreCurvePoint(0.6f, 0.2f, CoreCurvePointShape.Hold, 0f),
        new CoreCurvePoint(1f, 1f, CoreCurvePointShape.Smooth, 0f),
    ]);

    private static void TakeOut(Shown shown)
    {
        ((StackPanel)shown.View.Parent!).Children.Clear();
        Dispatcher.UIThread.RunJobs();
    }

    private static void PutBack(Shown shown)
    {
        ((StackPanel)((Border)shown.Window.Content!).Child!).Children.Add(shown.View);
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void Return_ToTheWindow_ShowsTheSelectedPointsWithTheirShapeAndFields()
    {
        var provider = TestServiceProviderFactory.Create();
        var undoManager = provider.GetRequiredService<UndoManager>();
        var value = CreateActiveCurve(provider, WithTwoMiddlePoints());
        var shown = Show(value);
        shown.Editor.Curve!.Select(2);
        shown.Editor.Curve!.SelectAlso(1);

        TakeOut(shown);
        PutBack(shown);

        Assert.Equal([2, 1], shown.Editor.Curve!.Selection);
        Assert.Equal(1, shown.Editor.Curve!.ActiveIndex);
        Assert.True(ItemOf(shown, CurvePointShape.Hold).IsSelected);
        Assert.True(FieldOf(shown, "dragValueX").IsEnabled);
        Assert.Equal(0.3, FieldOf(shown, "dragValueX").Value, 4);
        Assert.Equal(0.7, FieldOf(shown, "dragValueY").Value, 4);
        Assert.True(RemoveOf(shown).IsEffectivelyEnabled);
        Assert.Equal(WithTwoMiddlePoints(), value.Value);
        Assert.Equal(0, undoManager.StepCount);
    }

    [AvaloniaFact]
    public void Return_AfterAnotherSelectionOrNone_ShowsTheLastOne()
    {
        var shown = Show(CreateActiveCurve(TestServiceProviderFactory.Create(), WithTwoMiddlePoints()));
        shown.Editor.Curve!.Select(2);
        shown.Editor.Curve!.Select(1);
        TakeOut(shown);
        PutBack(shown);
        Assert.Equal([1], shown.Editor.Curve!.Selection);

        shown.Editor.Curve!.ClearSelection();
        TakeOut(shown);
        PutBack(shown);

        Assert.Empty(shown.Editor.Curve!.Selection);
    }

    [AvaloniaFact]
    public void Return_AfterAnotherNumberOfPoints_ShowsNoSelection()
    {
        var value = CreateActiveCurve(TestServiceProviderFactory.Create(), WithTwoMiddlePoints());
        var shown = Show(value);
        shown.Editor.Curve!.Select(1);

        TakeOut(shown);
        value.Value = WithMiddlePoint();
        PutBack(shown);

        Assert.Empty(shown.Editor.Curve!.Selection);
        Assert.False(FieldOf(shown, "dragValueX").IsEnabled);
        Assert.All(shown.View.GetVisualDescendants().OfType<ListBoxItem>(), item => Assert.False(item.IsSelected));
    }

    [AvaloniaFact]
    public void Value_AnotherOneAndBack_ShowsTheSelectionOfEachValue()
    {
        var provider = TestServiceProviderFactory.Create();
        var first = CreateActiveCurve(provider, WithTwoMiddlePoints());
        var second = CreateActiveCurve(provider, WithTwoMiddlePoints());
        var shown = Show(first);
        shown.Editor.Curve!.Select(2);

        shown.View.Value = second;
        Assert.Empty(shown.Editor.Curve!.Selection);
        shown.Editor.Curve!.Select(0);

        shown.View.Value = first;
        Assert.Equal([2], shown.Editor.Curve!.Selection);
        shown.View.Value = second;
        Assert.Equal([0], shown.Editor.Curve!.Selection);
    }

    [AvaloniaFact]
    public void Gesture_RemappedInTheShortcutMap_ReachesTheEditor()
    {
        var shortcuts = new ShortcutMap(Path.Combine(Path.GetTempPath(), "cmix-no-file", ShortcutMap.FileName));
        var remapped = new KeyGesture(Key.X);
        shortcuts.Set("Curve.Remove", remapped);
        var value = CreateActiveCurve(TestServiceProviderFactory.Create(), CoreCurve.Identity());

        var shown = Show(value, new WindowContextWithShortcuts(shortcuts));

        Assert.Equal(remapped, shown.Editor.RemoveGesture);
        Assert.Equal(CurveGestureDefaults.Paste, shown.Editor.PasteGesture);
    }

    private static DragValue FieldOf(Shown shown, string name) => shown.View.FindControl<DragValue>(name)!;

    private static Button RemoveOf(Shown shown) => shown.View.FindControl<Button>("removeButton")!;

    [AvaloniaFact]
    public void Fields_WithNoActivePoint_AreDisabled()
    {
        var shown = Show(CreateActiveCurve(TestServiceProviderFactory.Create(), WithMiddlePoint()));

        Assert.False(FieldOf(shown, "dragValueX").IsEnabled);
        Assert.False(FieldOf(shown, "dragValueY").IsEnabled);
        Assert.False(RemoveOf(shown).IsEffectivelyEnabled);
    }

    [AvaloniaFact]
    public void Fields_OfASelectedPoint_ShowItsXAndY()
    {
        var shown = Show(CreateActiveCurve(TestServiceProviderFactory.Create(), WithMiddlePoint()));

        PointerInput.Click(shown.Window, At(shown, 1, 1));
        Dispatcher.UIThread.RunJobs();

        Assert.True(FieldOf(shown, "dragValueX").IsEnabled);
        Assert.Equal("X", FieldOf(shown, "dragValueX").Caption);
        Assert.Equal("Y", FieldOf(shown, "dragValueY").Caption);
        Assert.Equal(1, FieldOf(shown, "dragValueX").Value, 4);
        Assert.Equal(1, FieldOf(shown, "dragValueY").Value, 4);
    }

    [AvaloniaFact]
    public void Drag_OfTheFieldX_MovesTheActivePointAsOneUndoStep()
    {
        var provider = TestServiceProviderFactory.Create();
        var undoManager = provider.GetRequiredService<UndoManager>();
        var value = CreateActiveCurve(provider, WithMiddlePoint());
        var shown = Show(value);
        shown.Editor.Curve!.Select(1);
        Dispatcher.UIThread.RunJobs();
        var area = FieldOf(shown, "dragValueX").GetVisualDescendants().OfType<Border>().Single(border => border.Name == "borderValueDisplay");
        var start = PointerInput.CenterOf(shown.Window, area);

        PointerInput.Drag(shown.Window, start, start + new Point(20, 0), start + new Point(40, 0), start + new Point(60, 0));

        Assert.True(value.Value.Points[1].X > 0.5f + Near);
        Assert.Equal(0.5f, value.Value.Points[1].Y, Near);
        Assert.Equal(1, undoManager.StepCount);
        undoManager.Undo();
        Assert.Equal(WithMiddlePoint(), value.Value);
    }

    [AvaloniaFact]
    public void Click_OnRemove_RemovesTheSelectedPoint()
    {
        var value = CreateActiveCurve(TestServiceProviderFactory.Create(), WithMiddlePoint());
        var shown = Show(value);
        shown.Editor.Curve!.Select(1);
        Dispatcher.UIThread.RunJobs();

        PointerInput.Click(shown.Window, PointerInput.CenterOf(shown.Window, RemoveOf(shown)));

        Assert.Equal(CoreCurve.Identity(), value.Value);
        Assert.False(FieldOf(shown, "dragValueX").IsEnabled);
    }

    [AvaloniaFact]
    public void Remove_WithOnlyTheEndsSelected_IsDisabled()
    {
        var shown = Show(CreateActiveCurve(TestServiceProviderFactory.Create(), WithMiddlePoint()));

        shown.Editor.Curve!.Select(0);
        shown.Editor.Curve!.SelectAlso(2);
        Dispatcher.UIThread.RunJobs();

        Assert.False(RemoveOf(shown).IsEffectivelyEnabled);
        Assert.True(FieldOf(shown, "dragValueX").IsEnabled);
    }

    private static Rect BoundsIn(Shown shown, Control control) =>
        new(control.TranslatePoint(new Point(), shown.View)!.Value, control.Bounds.Size);

    [AvaloniaFact]
    public void CurveBrush_NotSet_GivesTheEditorTheTextBrush()
    {
        var shown = Show(CreateActiveCurve(TestServiceProviderFactory.Create(), CoreCurve.Identity()));

        Assert.Same(Application.Current!.FindResource("TextBrush"), shown.Editor.CurveBrush);
    }

    [AvaloniaFact]
    public void Lead_Empty_HidesTheTopLineWithItsGap()
    {
        var shown = Show(CreateActiveCurve(TestServiceProviderFactory.Create(), CoreCurve.Identity()));

        Assert.False(shown.View.FindControl<ContentPresenter>("presenterLead")!.IsVisible);
        Assert.Equal(0, BoundsIn(shown, shown.Editor).Y);
    }

    [AvaloniaFact]
    public void Lead_AContent_ShowsAboveTheGraph()
    {
        var lead = new Border { Width = 40, Height = 10 };
        var shown = Show(CreateActiveCurve(TestServiceProviderFactory.Create(), CoreCurve.Identity()));

        shown.View.Lead = lead;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(0, BoundsIn(shown, lead).Y);
        Assert.True(BoundsIn(shown, lead).Bottom < BoundsIn(shown, shown.Editor).Y);
    }

    [AvaloniaFact]
    public void Tools_Shown_AreTheShapesXYAndRemoveOnOneLineUnderTheGraph()
    {
        var shown = Show(CreateActiveCurve(TestServiceProviderFactory.Create(), CoreCurve.Identity()));

        var parts = new Control[]
        {
            ItemOf(shown, CurvePointShape.Smooth),
            ItemOf(shown, CurvePointShape.Hold),
            FieldOf(shown, "dragValueX"),
            FieldOf(shown, "dragValueY"),
            RemoveOf(shown),
        };
        var boxes = parts.Select(part => BoundsIn(shown, part)).ToList();

        Assert.All(boxes, box => Assert.True(box.Y > BoundsIn(shown, shown.Editor).Bottom));
        Assert.All(boxes, box => Assert.Equal(boxes[0].Center.Y, box.Center.Y, 1));
        for (var i = 1; i < boxes.Count; i++)
        {
            if (parts[i].Name == "dragValueY")
                continue;
            Assert.True(boxes[i].X >= boxes[i - 1].Right, $"{parts[i].Name ?? parts[i].GetType().Name} is not right of the part before it.");
        }
        // X and Y are one stitched pair: they share one line.
        Assert.True(boxes[3].X < boxes[2].Right);
        Assert.True(boxes[3].X > boxes[2].X);
        Assert.All(["dragValueX", "dragValueY"], name =>
            Assert.False(FieldOf(shown, name).GetVisualDescendants().OfType<Control>().Single(part => part.Name == "cellTrailing").IsVisible));
        Assert.Equal(BoundsIn(shown, shown.Editor).X, boxes[0].X, 1);
        Assert.Equal(BoundsIn(shown, shown.Editor).Right, boxes[^1].Right, 1);
    }

    [AvaloniaTheory]
    [InlineData("dragValueX")]
    [InlineData("dragValueY")]
    public void Field_Shown_ShowsItsCaptionInsideTheField(string name)
    {
        var shown = Show(CreateActiveCurve(TestServiceProviderFactory.Create(), CoreCurve.Identity()));

        Assert.Same(Application.Current!.FindResource("DragValueInlineCaption"), FieldOf(shown, name).Theme);
    }

    [AvaloniaFact]
    public void IsPlayheadDimmed_OnAndOffTwice_ReachesTheGraphAndDrawsItAgain()
    {
        var shown = Show(CreateActiveCurve(TestServiceProviderFactory.Create(), CoreCurve.Identity()));
        shown.View.Axis = CurveAxis.Time;
        shown.View.Playhead = 0.25;
        var window = new PixelRect(0, 0, (int)shown.Window.Width, (int)shown.Window.Height);
        var full = InkFrame.Capture(shown.Window);

        for (var round = 0; round < 2; round++)
        {
            shown.View.IsPlayheadDimmed = true;
            Assert.True(shown.Editor.IsPlayheadDimmed);
            Assert.NotNull(InkFrame.Capture(shown.Window).InkIn(full, window));

            shown.View.IsPlayheadDimmed = false;
            Assert.False(shown.Editor.IsPlayheadDimmed);
            Assert.Null(InkFrame.Capture(shown.Window).InkIn(full, window));
        }
    }
}
