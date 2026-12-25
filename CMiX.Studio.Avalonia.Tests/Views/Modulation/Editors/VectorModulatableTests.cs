// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Texturing.Filters;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Modulation;
using CMiX.UI.Controls.Number;
using CMiX.UI.Positioning;
using CMiX.UI.Values;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Modulation.Editors;

public class VectorModulatableTests : IDisposable
{
    private readonly TestWindows windows = new();
    private readonly ControlFactory factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();

    public void Dispose() => windows.Dispose();

    private T Create<T>() => (T)factory.Create(typeof(T));

    private TView Show<TView>(TView view) where TView : Control
    {
        // The assign button of a row shows only with a manager.
        if (UserControlModulatable.GetModulatorManager(view) is null)
            UserControlModulatable.SetModulatorManager(view, Create<Kaleidoscope>().ModulatorManager);
        var window = windows.Add(new Window { Content = view, Width = 400, Height = 400 });
        window.Show();
        window.Settle();
        return view;
    }

    private static Window WindowOf(Control view) => (Window)TopLevel.GetTopLevel(view)!;

    private static List<UserControlLimitedModulatable> Rows(Control view) =>
        view.GetVisualDescendants().OfType<UserControlLimitedModulatable>().Where(row => row is not VectorModulatable).ToList();

    private static T Inner<T>(Control row) where T : Control => row.GetVisualDescendants().OfType<T>().Single();

    private static Rect Box(Control part, Control root) => new(part.TranslatePoint(default, root)!.Value, part.Bounds.Size);

    private static void AssertCaptions(VectorModulatable view, string[] captions, string?[] titles)
    {
        Assert.Equal(captions, Rows(view).Select(row => row.Caption));
        Assert.Equal(captions, Rows(view).Select(row => Inner<DragValue>(row).Caption));
        Assert.Equal(titles, Rows(view).Select(ControlTitle.GetText));
        Assert.Equal(titles, Rows(view).Select(row => ControlTitle.GetText(Inner<DragValue>(row))));
    }

    private static void AssertLimits(VectorModulatable view, double minimum, double maximum)
    {
        Assert.All(Rows(view), row => Assert.Equal((minimum, maximum), (row.Minimum, row.Maximum)));
        Assert.All(Rows(view).Select(Inner<DragValue>), dragValue => Assert.Equal((minimum, maximum), (dragValue.Minimum, dragValue.Maximum)));
    }

    // The rows fill the window of 400. Each row is 24 high and shares one line with the row above it.
    private static void AssertPlaces(VectorModulatable view, ControlPosition[] places)
    {
        var rows = Rows(view);
        var dragValues = rows.Select(Inner<DragValue>).ToList();
        var boxes = places.Select((_, index) => new Rect(0, 23 * index, 400, 24)).ToList();

        foreach (IEnumerable<Control> parts in new IEnumerable<Control>[] { rows, dragValues })
        {
            Assert.Equal(places, parts.Select(PositionedControl.GetPosition));
            Assert.Equal(places, parts.Select(PositionedControl.GetColumnPosition));
            Assert.All(parts, part => Assert.True(PositionedControl.GetStitched(part)));
            Assert.Equal(boxes, parts.Select(part => Box(part, view)));
        }

        Assert.Equal(boxes.Select(box => new Rect(376, box.Y, 24, 24)), rows.Select(row => Box(Inner<ButtonModulatorAssign>(row), view)));
        Assert.Equal(boxes[^1].Bottom, view.DesiredSize.Height);
    }

    [AvaloniaTheory]
    [InlineData("Offset")]
    [InlineData("")]
    [InlineData(null)]
    public void Show_AVector2_HasTwoJoinedRowsWithTheLimitsOfTheEditor(string? caption)
    {
        var center = Create<Kaleidoscope>().Center;
        var view = Show(new VectorModulatable { Caption = caption!, DataContext = center, Minimum = -1, Maximum = 1 });

        Assert.Equal([center.X, center.Y], Rows(view).Select(row => row.DataContext));
        AssertCaptions(view, [$"{caption} X", "Y"], [null, $"{caption} Y"]);
        AssertLimits(view, -1, 1);
        AssertPlaces(view, [ControlPosition.Top, ControlPosition.Bottom]);
    }

    [AvaloniaTheory]
    [InlineData("Position")]
    [InlineData("")]
    [InlineData(null)]
    public void Show_AVector3_HasThreeJoinedRowsWithTheDefaultLimits(string? caption)
    {
        var translate = Create<TransformSRTModifier>().Translate;
        var view = Show(new VectorModulatable { Caption = caption!, DataContext = translate });

        Assert.Equal([translate.X, translate.Y, translate.Z], Rows(view).Select(row => row.DataContext));
        AssertCaptions(view, [$"{caption} X", "Y", "Z"], [null, $"{caption} Y", $"{caption} Z"]);
        AssertLimits(view, -10000, 10000);
        AssertPlaces(view, [ControlPosition.Top, ControlPosition.Middle, ControlPosition.Bottom]);
    }

    [AvaloniaTheory]
    [InlineData("Gain")]
    [InlineData("")]
    [InlineData(null)]
    public void Show_AVector4_HasFourJoinedRowsWithTheDefaultLimits(string? caption)
    {
        var scale = Create<ColorMatrix>().Scale;
        var view = Show(new VectorModulatable { Caption = caption!, DataContext = scale });

        Assert.Equal([scale.X, scale.Y, scale.Z, scale.W], Rows(view).Select(row => row.DataContext));
        AssertCaptions(view, [$"{caption} X", "Y", "Z", "W"], [null, $"{caption} Y", $"{caption} Z", $"{caption} W"]);
        AssertLimits(view, -10000, 10000);
        AssertPlaces(view, [ControlPosition.Top, ControlPosition.Middle, ControlPosition.Middle, ControlPosition.Bottom]);
    }

    [AvaloniaFact]
    public void Show_AWholeNumberVectorWithAMinimumOf1_HasThreeJoinedWholeNumberRows()
    {
        var count = Create<GridModifier>().Count;
        var view = Show(new VectorModulatable { DataContext = count, Minimum = 1 });

        Assert.Equal([count.X, count.Y, count.Z], Rows(view).Select(row => row.DataContext));
        Assert.All(Rows(view), row => Assert.IsType<DragValueIntegerModulatable>(row));
        Assert.All(Rows(view), row => Assert.IsType<DragValueInteger>(Inner<DragValue>(row)));
        AssertCaptions(view, ["Count X", "Y", "Z"], [null, "Count Y", "Count Z"]);
        AssertLimits(view, 1, 10000);
        AssertPlaces(view, [ControlPosition.Top, ControlPosition.Middle, ControlPosition.Bottom]);
    }

    [AvaloniaFact]
    public void Limits_ChangedAfterTheShow_ReachTheDragValuesOfXAndY()
    {
        var view = Show(new VectorModulatable { DataContext = Create<Kaleidoscope>().Center });

        view.Minimum = -1;
        view.Maximum = 1;

        Assert.Equal([-1.0, -1.0], Rows(view).Select(row => Inner<DragValue>(row).Minimum));
        Assert.Equal([1.0, 1.0], Rows(view).Select(row => Inner<DragValue>(row).Maximum));
    }

    [AvaloniaFact]
    public void Caption_NotSet_NamesEachRowWithTheLabelOfTheVector()
    {
        var rows = Rows(Show(new VectorModulatable { DataContext = Create<TransformSRTModifier>().Translate }));

        Assert.Equal(["Translate X", "Y", "Z"], rows.Select(row => row.Caption));
        Assert.Equal([null, "Translate Y", "Translate Z"], rows.Select(ControlTitle.GetText));
    }

    [AvaloniaFact]
    public void Caption_Written_WinsAndKeepsTheLabelsOfTheVector()
    {
        var translate = Create<TransformSRTModifier>().Translate;
        var rows = Rows(Show(new VectorModulatable { Caption = "Position", DataContext = translate }));

        Assert.Equal(["Position X", "Y", "Z"], rows.Select(row => row.Caption));
        Assert.Equal([null, "Position Y", "Position Z"], rows.Select(ControlTitle.GetText));
        Assert.Equal("Translate", translate.Label);
        Assert.Equal(["Translate X", "Translate Y", "Translate Z"], translate.Bindables.Select(part => part.Label));
    }

    [AvaloniaFact]
    public void ModulatorManager_OfTheEditor_ReachesEachAssignButton()
    {
        var filter = Create<ColorMatrix>();
        var view = new VectorModulatable { DataContext = filter.Scale };
        UserControlModulatable.SetModulatorManager(view, filter.ModulatorManager);
        Show(view);

        var buttons = view.GetVisualDescendants().OfType<ButtonModulatorAssign>().ToList();

        Assert.Equal(4, buttons.Count);
        Assert.All(buttons, button => Assert.Same(filter.ModulatorManager, button.ModulatorManager));
        Assert.Equal(filter.Scale.Bindables, buttons.Select(button => button.DataContext));
    }

    [AvaloniaFact]
    public void IsReadOnly_OfARowWithAModulator_IsTrueForThatRowOnly()
    {
        var filter = Create<Kaleidoscope>();
        var view = Show(new VectorModulatable { DataContext = filter.Center });
        filter.ModulatorManager.AddItem(typeof(RandomModulator));
        var modulator = (RandomModulator)filter.ModulatorManager.ManagerData.Items[0];

        filter.Center.Y.SetModulatorCommand.Execute(new ModulatorOutputSelection(modulator, modulator.Outputs[0]));
        TestServiceProviderFactory.Pump();

        Assert.Equal([false, true], Rows(view).Select(row => Inner<DragValue>(row).IsReadOnly));
        Assert.All(Rows(view), row => Assert.True(Inner<ButtonModulatorAssign>(row).IsEffectivelyEnabled));
    }

    [AvaloniaFact]
    public void DataContext_ChangedToAnotherVector_ShowsTheRowsOfThatVector()
    {
        var filter = Create<ColorMatrix>();
        var count = Create<GridModifier>().Count;
        var view = Show(new VectorModulatable { DataContext = filter.Scale });

        view.DataContext = filter.Translate;
        WindowOf(view).Settle();
        Assert.Equal(filter.Translate.Bindables, Rows(view).Select(row => row.DataContext));
        Assert.Equal(["Translate X", "Y", "Z", "W"], Rows(view).Select(row => row.Caption));

        view.DataContext = count;
        WindowOf(view).Settle();
        Assert.Equal(count.Bindables, Rows(view).Select(row => row.DataContext));
        Assert.All(Rows(view), row => Assert.IsType<DragValueIntegerModulatable>(row));
        Assert.Equal(["Count X", "Y", "Z"], Rows(view).Select(row => row.Caption));
        Assert.Equal(
            [ControlPosition.Top, ControlPosition.Middle, ControlPosition.Bottom],
            Rows(view).Select(row => PositionedControl.GetPosition(Inner<DragValueInteger>(row))));
    }

    [AvaloniaFact]
    public void Parts_BeforeAnyLayout_AreThePartsOfTheVectorInOrder()
    {
        var scale = Create<ColorMatrix>().Scale;
        var view = new VectorModulatable { DataContext = scale };

        Assert.Empty(Rows(view));
        Assert.Equal([scale.X, scale.Y, scale.Z, scale.W], view.Parts);
    }

    [AvaloniaFact]
    public void Parts_WithNoVector_AreEmpty()
    {
        Assert.Empty(new VectorModulatable().Parts);
    }

    // The badges of a section count the modulated values with the logical tree.
    [AvaloniaFact]
    public void LogicalTree_OfTheEditor_HoldsEachRow()
    {
        var view = Show(new VectorModulatable { DataContext = Create<ColorMatrix>().Scale });

        Assert.Equal(Rows(view), view.GetLogicalDescendants().OfType<DragValueModulatable>());
    }
}
