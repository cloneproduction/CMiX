// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Shaders;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views.Compositing;
using CMiX.UI.Controls.Choices;
using CMiX.UI.Panels;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Layer = CMiX.Core.Compositing.Layer;
using SpreadingFilter = CMiX.Core.Texturing.Filters.Spreading;

namespace CMiX.Studio.Avalonia.Tests.Views.Texturing;

// Each view with a list of the blend modes shows them in the order of BlendModeOrder.
public class BlendModeListTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private static ComboBoxCaptioned ComboBoxOf(Control root, string caption) =>
        root.GetVisualDescendants().OfType<ComboBoxCaptioned>().Single(comboBox => Equals(comboBox.Caption, caption));

    private static ComboBox InnerBoxOf(ComboBoxCaptioned comboBox) =>
        comboBox.GetVisualDescendants().OfType<ComboBox>().Single();

    private (Layer Layer, ComboBoxCaptioned ComboBox) ShowLayer()
    {
        var layer = (Layer)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(Layer));
        var view = new SettingsComposableCompositing { DataContext = layer };
        windows.Add(new Window { Content = view, Width = 400, Height = 600 }).Show();
        TestServiceProviderFactory.Pump();
        return (layer, ComboBoxOf(view, "Blend Mode"));
    }

    private (SpreadingFilter Filter, Control Editor) ShowSpreading()
    {
        var screen = PanelInspectorScreen.Show(windows);
        screen.Layer.TextureModifierManager.AddItem(typeof(SpreadingFilter));
        TestServiceProviderFactory.Pump();
        var node = screen.Group<FiltersGroup>().Children.Single(child => child.Item is SpreadingFilter);
        screen.Select(node);
        screen.Editor.GetVisualDescendants().OfType<ExpanderIndented>().Single(section => Equals(section.Header, "Blend")).IsExpanded = true;
        TestServiceProviderFactory.Pump();
        return ((SpreadingFilter)node.Item!, screen.Editor);
    }

    [AvaloniaFact]
    public void Show_TheCompositingSettings_ListTheBlendModesInOrder()
    {
        var (_, comboBox) = ShowLayer();

        Assert.Equal(BlendModeOrder.All, InnerBoxOf(comboBox).Items.Cast<BlendMode>());
    }

    [AvaloniaFact]
    public void Show_TheBlendSectionOfAFilter_ListsTheBlendModesInOrder()
    {
        var (_, editor) = ShowSpreading();

        Assert.Equal(BlendModeOrder.All, InnerBoxOf(ComboBoxOf(editor, "Blend Mode")).Items.Cast<BlendMode>());
    }

    [AvaloniaFact]
    public void Show_TheTapBlendOfSpreading_ListsTheBlendModesInOrder()
    {
        var (filter, editor) = ShowSpreading();

        Assert.Equal(BlendModeOrder.All, InnerBoxOf(ComboBoxOf(editor, filter.TapBlend.Label)).Items.Cast<BlendMode>());
    }

    [AvaloniaFact]
    public void Show_TheThreeListsOfBlendModes_HaveTheGroupStarts()
    {
        var (_, layerComboBox) = ShowLayer();
        var (filter, editor) = ShowSpreading();

        Assert.Equal(BlendModeOrder.GroupStarts, layerComboBox.GroupStarts);
        Assert.Equal(BlendModeOrder.GroupStarts, ComboBoxOf(editor, "Blend Mode").GroupStarts);
        Assert.Equal(BlendModeOrder.GroupStarts, ComboBoxOf(editor, filter.TapBlend.Label).GroupStarts);
    }

    private static void AssertTheTopEntryIsWhole(ComboBox inner, ScrollViewer scroll)
    {
        var top = Enumerable.Range(0, inner.ItemCount)
            .Select(index => inner.ContainerFromIndex(index)!)
            .First(entry => entry.Bounds.Bottom > scroll.Offset.Y);

        Assert.Equal(top.Bounds.Y, scroll.Offset.Y);
    }

    [AvaloniaFact]
    public void Wheel_InTheOpenList_KeepsTheTopEntryWhole()
    {
        var (_, comboBox) = ShowLayer();
        var inner = InnerBoxOf(comboBox);
        inner.IsDropDownOpen = true;
        TestServiceProviderFactory.Pump();
        var popup = inner.GetVisualDescendants().OfType<Popup>().Single();
        var scroll = popup.Child!.GetVisualDescendants().OfType<ScrollViewer>().Single(viewer => viewer.Name == "DropDownScrollViewer");
        AssertTheTopEntryIsWhole(inner, scroll);

        foreach (var delta in new double[] { -1, -1, 1 })
        {
            var before = scroll.Offset.Y;
            var presenter = scroll.GetVisualDescendants().OfType<ScrollContentPresenter>().First();
            presenter.RaiseEvent(new PointerWheelEventArgs(
                presenter, new Pointer(Pointer.GetNextFreeId(), PointerType.Mouse, true), TopLevel.GetTopLevel(scroll)!,
                new Point(20, 20), 0, new PointerPointProperties(RawInputModifiers.None, PointerUpdateKind.Other),
                KeyModifiers.None, new Vector(0, delta))
            { RoutedEvent = InputElement.PointerWheelChangedEvent });
            TestServiceProviderFactory.Pump();

            Assert.NotEqual(before, scroll.Offset.Y);
            AssertTheTopEntryIsWhole(inner, scroll);
        }
    }

    [AvaloniaFact]
    public void Select_ABlendMode_KeepsTheValueInTheModelAndInTheList()
    {
        var (layer, comboBox) = ShowLayer();
        var inner = InnerBoxOf(comboBox);

        layer.Compositing.BlendMode.Value = BlendMode.Average;
        TestServiceProviderFactory.Pump();
        Assert.Equal(BlendMode.Average, inner.SelectedItem);

        inner.SelectedIndex = 2;
        TestServiceProviderFactory.Pump();
        Assert.Equal(BlendMode.Multiply, layer.Compositing.BlendMode.Value);

        comboBox.ResetCommand!.Execute(null);
        TestServiceProviderFactory.Pump();
        Assert.Equal(BlendMode.Normal, inner.SelectedItem);
    }
}
