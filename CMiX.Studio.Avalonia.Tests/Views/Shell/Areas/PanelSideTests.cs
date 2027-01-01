// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Input.Raw;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;
using CMiX.Core.Rendering;
using CMiX.Studio.Avalonia.Preview;
using CMiX.Studio.Avalonia.Preview.Guides;
using CMiX.Studio.Avalonia.Shell.Areas;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Shell.Windows;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views;
using CMiX.Studio.Avalonia.Views.Preview;
using CMiX.Studio.Avalonia.Views.Shell.Areas;
using CMiX.Studio.Avalonia.Views.Tempo;
using CMiX.Studio.Avalonia.Views.Tree;
using CMiX.UI.Areas;
using CMiX.UI.Areas.Menus;
using CMiX.UI.Areas.Tree;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Controls.Toggles;
using CMiX.UI.Entries;
using CMiX.UI.Menus;
using CMiX.UI.Popups.Frames;
using CMiX.UI.Popups.Placement;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Composition = CMiX.Core.Compositing.Composition;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Areas;

// PanelSide: Ctrl and the wheel over the picker button move the choice of the panel by one item. A plain wheel keeps the choice.
// A right click on the surface opens the Area menu. The menu of the tree ends with the Area entry. The panel with the keyboard
// focus shows a white frame.
public class PanelSideTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private sealed record Scene(CMiX.Studio.Avalonia.Views.Shell.Windows.MainWindow Window, Main ViewModel, PanelSide Left)
    {
        public PanelChoice LeftChoice => TestServiceProviderFactory.ChoiceAt(ViewModel, PanelSidePosition.Left);
    }

    private Scene Show(PanelChoice choice)
    {
        var (_, window, viewModel) = windows.ShowMainWindow();
        TestServiceProviderFactory.ShowChoice(viewModel, choice, PanelSidePosition.Left);
        var left = TestServiceProviderFactory.PanelSideAt(window, PanelSidePosition.Left);
        return new Scene(window, viewModel, left);
    }

    private static void WheelOverPicker(Scene screen, RawInputModifiers modifiers, double delta)
    {
        var picker = screen.Left.FindControl<ComboBox>("picker")!;
        var point = picker.TranslatePoint(new Point(picker.Bounds.Width / 2, picker.Bounds.Height / 2), screen.Window)!.Value;
        screen.Window.MouseMove(point);
        screen.Window.MouseWheel(point, new Vector(0, delta), modifiers);
        TestServiceProviderFactory.Pump();
    }

    [AvaloniaFact]
    public void Wheel_CtrlDownOverThePicker_ShowsTheNextChoice()
    {
        var screen = Show(PanelChoice.Tabs);

        WheelOverPicker(screen, RawInputModifiers.Control, -1);

        Assert.Same(PanelChoice.Assets, screen.LeftChoice);
        Assert.Single(screen.Left.GetVisualDescendants().OfType<AssetManager>());
    }

    [AvaloniaFact]
    public void Pick_TheEntryProject_SavesTheKeySettings()
    {
        var screen = Show(PanelChoice.Tabs);
        var picker = screen.Left.FindControl<ComboBox>("picker")!;

        picker.SelectedItem = PanelChoice.Settings;
        TestServiceProviderFactory.Pump();

        Assert.Equal("Settings", screen.ViewModel.Areas.Leaves()[(int)PanelSidePosition.Left].Key);
        Assert.Equal("Project", ToolTip.GetTip(picker));
    }

    // The main window sets the words of its own language, so the change comes after it is there.
    [AvaloniaFact]
    public void Show_AChangeOfLanguage_ChangesTheNameOfTheChoiceAndKeepsItsKey()
    {
        var screen = Show(PanelChoice.Tabs);
        var picker = screen.Left.FindControl<ComboBox>("picker")!;

        LanguageScope.RunInChinese(() =>
        {
            Assert.Equal("标签页", ToolTip.GetTip(picker));
            Assert.Equal(PanelChoice.Tabs.Key, screen.ViewModel.Areas.Leaves()[(int)PanelSidePosition.Left].Key);
        });
    }

    [AvaloniaFact]
    public void Wheel_CtrlUpOverThePicker_ShowsTheChoiceBefore()
    {
        var screen = Show(PanelChoice.Tabs);

        WheelOverPicker(screen, RawInputModifiers.Control, 1);

        Assert.Same(PanelChoice.Tree, screen.LeftChoice);
    }

    private static void RightClick(Scene screen, Control control, Point local)
    {
        var point = control.TranslatePoint(local, screen.Window)!.Value;
        screen.Window.MouseMove(point);
        TestServiceProviderFactory.Pump();
        screen.Window.MouseDown(point, MouseButton.Right);
        TestServiceProviderFactory.Pump();
        screen.Window.MouseUp(point, MouseButton.Right);
        TestServiceProviderFactory.Pump();
    }

    private static Border HostOf(Scene screen) => Assert.IsType<Border>(screen.Left.Parent);

    private static ContextMenu? AreaMenuOf(Scene screen) => screen.Left.FindAncestorOfType<PanelAreas>()!.OpenMenuOf(HostOf(screen));

    [AvaloniaFact]
    public void RightClick_OnTheSurfaceOfTabs_OpensTheAreaMenu()
    {
        var screen = Show(PanelChoice.Tabs);
        var bar = screen.Left.FindControl<Border>("bar")!;

        RightClick(screen, bar, new Point(bar.Bounds.Width * 3 / 4, bar.Bounds.Height / 2));

        var menu = Assert.IsType<ContextMenu>(AreaMenuOf(screen));
        Assert.True(menu.IsOpen);
        var entries = menu.ItemsSource!.OfType<MenuItem>().ToList();
        Assert.Equal(MenuArea.Title, PopupTitle.GetText(menu));
        Assert.Equal("Vertical Split", entries.First(entry => MenuAnchor.GetId(entry) is not null).Header);
        menu.Close();
    }

    [AvaloniaFact]
    public void RightClick_InTheTree_OpensTheMenuOfTheTreeThatEndsWithTheAreaEntry()
    {
        var screen = Show(PanelChoice.Tree);
        var center = new Point(screen.Left.Bounds.Width / 2, screen.Left.Bounds.Height / 2);

        RightClick(screen, screen.Left, center);

        var menu = screen.Left.GetVisualDescendants().OfType<Control>().Select(control => control.ContextMenu).OfType<ContextMenu>().Single(open => open.IsOpen);
        var items = menu.ItemsSource!.OfType<MenuItem>().ToList();
        Assert.Equal(ContextMenuTitled.LineHeader, items[^2].Header);
        Assert.Equal(MenuArea.EntryId, MenuAnchor.GetId(items[^1]));
        Assert.Equal(5, items[^1].ItemsSource!.OfType<MenuItem>().Count());
        Assert.Null(AreaMenuOf(screen));
        menu.Close();
    }

    [AvaloniaFact]
    public void TreeViewSettings_AToggleChanges_WritesThePanelSettingsOfTheArea()
    {
        var screen = Show(PanelChoice.Tree);
        var leaf = screen.ViewModel.Areas.Leaves()[(int)PanelSidePosition.Left];
        Assert.Null(leaf.PanelSettings);

        screen.Left.TreeViewSettings.ShowsFilters = false;

        Assert.False(CMiX.Studio.Avalonia.Tree.TreeViewSettings.Read(leaf.PanelSettings).ShowsFilters);
        Assert.Same(screen.Left.TreeViewSettings, screen.Left.GetVisualDescendants().OfType<PanelProjectTree>().Single().ViewSettings);
    }

    [AvaloniaFact]
    public void PanelSettings_OfTheArea_GivesTheTogglesOfTheTree()
    {
        var screen = Show(PanelChoice.Tree);
        var leaf = screen.ViewModel.Areas.Leaves()[(int)PanelSidePosition.Left];

        leaf.PanelSettings = new CMiX.Studio.Avalonia.Tree.TreeViewSettings { ShowsModifiers = true }.Write();
        TestServiceProviderFactory.Pump();

        Assert.True(screen.Left.TreeViewSettings.ShowsModifiers);
        Assert.Same(screen.Left.TreeViewSettings, screen.Left.GetVisualDescendants().OfType<PanelProjectTree>().Single().ViewSettings);
    }

    [AvaloniaFact]
    public void Choice_Tree_ShowsNoModifierRowInANewArea()
    {
        var screen = Show(PanelChoice.Tree);

        Assert.False(screen.Left.TreeViewSettings.ShowsModifiers);
        Assert.Same(screen.Left.TreeViewSettings, screen.Left.GetVisualDescendants().OfType<PanelProjectTree>().Single().ViewSettings);
    }

    private static (ToggleButton Toggle, Popup Popup) OpenTreeFilter(Scene screen)
    {
        var toggle = screen.Left.GetVisualDescendants().OfType<ToggleButton>().Single(control => control.Name == "treeFilterToggle");
        toggle.IsChecked = true;
        TestServiceProviderFactory.Pump();
        return (toggle, toggle.GetLogicalDescendants().OfType<Popup>().Single());
    }

    private static ToggleButtonCaptioned RowOf(Popup popup, string name) =>
        popup.Child!.GetVisualDescendants().OfType<ToggleButtonCaptioned>().Single(row => row.Name == name);

    [AvaloniaFact]
    public void Open_TheTreeFilterPopover_IsAPopoverUnderItsButtonWithTheTogglesOfTheArea()
    {
        var screen = Show(PanelChoice.Tree);

        var (toggle, popup) = OpenTreeFilter(screen);

        Assert.True(popup.IsOpen);
        Assert.Equal(PopupPlace.UnderButton, PopupAnchoring.GetPlace(popup));
        Assert.True(PopupTip.GetShows(toggle));
        Assert.Equal("Shown Rows", PopupTitle.GetText(toggle));
        Assert.Contains(toggle.GetVisualDescendants().OfType<AppIcon>(), icon => icon.IconKey == "TreeFilter");
        Assert.False(RowOf(popup, "showsModifiersToggle").IsChecked);
        Assert.True(RowOf(popup, "showsFiltersToggle").IsChecked);
        AssertTheTipPointsAtTheMiddleOf(toggle, popup);
        toggle.IsChecked = false;
    }

    private static void AssertTheTipPointsAtTheMiddleOf(ToggleButton toggle, Popup popup)
    {
        var tip = popup.Child!.GetVisualDescendants().OfType<PopupTip>().Single();
        var card = PopupSurface.CardOf(popup.Child!)!;
        Assert.True(tip.IsVisible);
        Assert.Equal(PopupSide.Top, tip.Edge);
        Assert.Equal(PopupTip.Depth, card.PointToScreen(default).Y - toggle.PointToScreen(new Point(0, toggle.Bounds.Height)).Y, 0.51);
        Assert.Equal(MiddleXOnScreen(toggle), MiddleXOnScreen(tip), 1.0);
    }

    private static double MiddleXOnScreen(Visual visual) => visual.PointToScreen(new Point(visual.Bounds.Width / 2, 0)).X;

    [AvaloniaFact]
    public void Check_TheFiltersRowOff_HidesTheFiltersOfTheTreeAndSavesTheArea()
    {
        var screen = Show(PanelChoice.Tree);
        var composition = AddRootGroup(screen.ViewModel, 1);
        composition.LayerManager.Edits.AddItem(typeof(CMiX.Core.Texturing.Filters.Blur));
        TestServiceProviderFactory.Pump();
        var (toggle, popup) = OpenTreeFilter(screen);
        var tree = screen.Left.GetVisualDescendants().OfType<PanelProjectTree>().Single();
        Assert.Contains(tree.Entries.ShownNodes(), node => node.Item is CMiX.Core.Texturing.Filters.ITextureFilter);

        RowOf(popup, "showsFiltersToggle").IsChecked = false;
        TestServiceProviderFactory.Pump();

        Assert.DoesNotContain(tree.Entries.ShownNodes(), node => node.Item is CMiX.Core.Texturing.Filters.ITextureFilter);
        Assert.False(CMiX.Studio.Avalonia.Tree.TreeViewSettings.Read(screen.ViewModel.Areas.Leaves()[(int)PanelSidePosition.Left].PanelSettings).ShowsFilters);
        toggle.IsChecked = false;
    }

    [AvaloniaFact]
    public void Choice_Tempo_ShowsThePanelTempoOfTheContext()
    {
        var screen = Show(PanelChoice.Tempo);

        var tempo = Assert.Single(screen.Left.GetVisualDescendants().OfType<PanelTempo>());
        Assert.Same(screen.ViewModel.Tempo, tempo.DataContext);
    }

    [AvaloniaFact]
    public void Wheel_PlainOverThePicker_KeepsTheChoice()
    {
        var screen = Show(PanelChoice.Tabs);

        WheelOverPicker(screen, RawInputModifiers.None, -1);

        Assert.Same(PanelChoice.Tabs, screen.LeftChoice);
    }

    [AvaloniaFact]
    public void LeastHeight_OfAPanelSide_IsTheMeasuredBarAndTheOutlineAroundIt()
    {
        var screen = Show(PanelChoice.Tabs);
        var bar = screen.Left.FindControl<Border>("bar")!;
        var surface = screen.Left.FindControl<Border>("surface")!;
        var outline = surface.BorderThickness.Top + surface.BorderThickness.Bottom;

        Assert.True(bar.DesiredSize.Height > 0, $"The bar is {bar.DesiredSize.Height} high.");
        Assert.True(outline > 0, $"The outline is {outline} thick.");
        Assert.Equal(bar.DesiredSize.Height + outline, AreaLeastHeight.GetValue(screen.Left));
    }

    // The room of the area clamps the bounds of the bar, not its measured size: the least height stays.
    [AvaloniaFact]
    public void LeastHeight_WhenTheAreaIsLowerThanTheBar_KeepsTheMeasuredHeight()
    {
        var screen = Show(PanelChoice.Tabs);
        var least = AreaLeastHeight.GetValue(screen.Left);

        screen.Left.Measure(new Size(400, least / 2));
        screen.Left.Arrange(new Rect(0, 0, 400, least / 2));

        Assert.Equal(least, AreaLeastHeight.GetValue(screen.Left));
    }

    // The focus of a control makes its panel the active area. The active area shows a white frame all around, as in Cubase.
    [AvaloniaFact]
    public void Focus_APanel_PaintsTheActiveOutlineOnItsSurface()
    {
        var screen = Show(PanelChoice.Tabs);
        var right = TestServiceProviderFactory.PanelSideAt(screen.Window, PanelSidePosition.Right);

        screen.Left.FindControl<ComboBox>("picker")!.Focus();
        TestServiceProviderFactory.Pump();

        Assert.Same(Application.Current!.FindResource("OutlineActiveBrush"), screen.Left.FindControl<Border>("surface")!.BorderBrush);
        Assert.Same(Application.Current!.FindResource("OutlinePanelBrush"), right.FindControl<Border>("surface")!.BorderBrush);
    }

    private static PanelPreview PreviewOf(PanelSide panel) => panel.GetVisualDescendants().OfType<PanelPreview>().Single();

    private static ListBox NumbersOf(PanelSide panel) =>
        panel.GetVisualDescendants().OfType<ListBox>().Single(list => list.Name == "outputNumbers");

    private static ListBoxItem[] NumberItemsOf(PanelSide panel) => NumbersOf(panel).GetVisualDescendants().OfType<ListBoxItem>().ToArray();

    private static RadioButton PreviewToggleOf(PanelSide panel) =>
        panel.GetVisualDescendants().OfType<RadioButton>().Single(toggle => toggle.Name == "previewToggle");

    private static void Click(Scene screen, Control control)
    {
        var point = control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), screen.Window)!.Value;
        screen.Window.MouseMove(point);
        screen.Window.MouseDown(point, MouseButton.Left);
        screen.Window.MouseUp(point, MouseButton.Left);
        TestServiceProviderFactory.Pump();
    }

    private static Composition AddRootGroup(Main viewModel, int output)
    {
        viewModel.Project.CompositionManager.Edits.AddItem(typeof(Composition));
        var group = (Composition)viewModel.Project.CompositionManager.SelectedItem;
        group.SelectedOutput.Value = output;
        TestServiceProviderFactory.Pump();
        return group;
    }

    [AvaloniaTheory]
    [InlineData(0)]
    [InlineData(2)]
    public void Numbers_WhateverTheUsedOutputs_AreTheNineSlots(int output)
    {
        var screen = Show(PanelChoice.Preview);
        AddRootGroup(screen.ViewModel, output);
        var items = NumberItemsOf(screen.Left);

        Assert.Equal(Enumerable.Range(1, OutputMappingManager.SlotCount).Select(n => n.ToString()),
                     items.Select(item => item.GetVisualDescendants().OfType<TextBlock>().Single().Text));
        Assert.Equal("Output 3", ToolTip.GetTip(items[2]));
    }

    [AvaloniaFact]
    public void Numbers_OneUsedOutput_EnablesOnlyItsNumber()
    {
        var screen = Show(PanelChoice.Preview);
        AddRootGroup(screen.ViewModel, 2);

        Assert.Equal([false, true, false], NumberItemsOf(screen.Left).Take(3).Select(item => item.IsEnabled));
    }

    [AvaloniaFact]
    public void Click_AUsedNumber_SavesTheSourceAndShowsItsReceiverWithNoName()
    {
        var screen = Show(PanelChoice.Preview);
        AddRootGroup(screen.ViewModel, 1);

        Click(screen, NumberItemsOf(screen.Left)[0]);

        Assert.Equal("Output 1", screen.ViewModel.Areas.Leaves()[(int)PanelSidePosition.Left].Source);
        Assert.Same(screen.ViewModel.PreviewReceivers.ReceiverOf("CMiX Output 1"), PreviewOf(screen.Left).DataContext);
        Assert.False(screen.Left.GetVisualDescendants().OfType<EntryContent>().Single(entry => entry.Name == "headerContent").IsVisible);
        Assert.False(PreviewToggleOf(screen.Left).IsChecked);

        Click(screen, PreviewToggleOf(screen.Left));

        Assert.Null(screen.ViewModel.Areas.Leaves()[(int)PanelSidePosition.Left].Source);
        Assert.Same(screen.ViewModel.PreviewReceivers.ReceiverOf("CMiX Preview"), PreviewOf(screen.Left).DataContext);
        Assert.Null(NumbersOf(screen.Left).SelectedItem);
    }

    [AvaloniaFact]
    public void Click_ThePreviewToggleWhileOn_KeepsItOn()
    {
        var screen = Show(PanelChoice.Preview);
        var toggle = PreviewToggleOf(screen.Left);
        Assert.True(toggle.IsChecked);

        Click(screen, toggle);
        Assert.True(toggle.IsChecked);

        Click(screen, toggle);
        Assert.True(toggle.IsChecked);
        Assert.Null(screen.ViewModel.Areas.Leaves()[(int)PanelSidePosition.Left].Source);
    }

    // An unused output shows Preview and keeps the Source. The toggle is already on, and the click still removes the kept output.
    [AvaloniaFact]
    public void Click_ThePreviewToggleOverAKeptOutput_ClearsTheSourceAndStaysOnPreviewWhenTheOutputComesBack()
    {
        var screen = Show(PanelChoice.Preview);
        var leaf = screen.ViewModel.Areas.Leaves()[(int)PanelSidePosition.Left];
        leaf.Source = "Output 2";
        TestServiceProviderFactory.Pump();
        var toggle = PreviewToggleOf(screen.Left);
        Assert.True(toggle.IsChecked);

        Click(screen, toggle);

        Assert.Null(leaf.Source);
        Assert.True(toggle.IsChecked);

        AddRootGroup(screen.ViewModel, 2);

        Assert.Same(screen.ViewModel.PreviewReceivers.ReceiverOf("CMiX Preview"), PreviewOf(screen.Left).DataContext);
        Assert.Null(NumbersOf(screen.Left).SelectedItem);
        Assert.True(toggle.IsChecked);

        Click(screen, toggle);

        Assert.Null(leaf.Source);
        Assert.True(toggle.IsChecked);
        Assert.Same(screen.ViewModel.PreviewReceivers.ReceiverOf("CMiX Preview"), PreviewOf(screen.Left).DataContext);
    }

    [AvaloniaFact]
    public void Select_AnUnusedNumber_WritesNothing()
    {
        var screen = Show(PanelChoice.Preview);
        AddRootGroup(screen.ViewModel, 1);

        NumbersOf(screen.Left).SelectedItem = screen.ViewModel.PreviewSources.Outputs[2];
        TestServiceProviderFactory.Pump();

        Assert.Null(screen.ViewModel.Areas.Leaves()[(int)PanelSidePosition.Left].Source);
        Assert.Same(screen.ViewModel.PreviewReceivers.ReceiverOf("CMiX Preview"), PreviewOf(screen.Left).DataContext);
    }

    [AvaloniaFact]
    public void Source_AnUnusedOutput_ShowsThePreviewReceiverAndKeepsTheSource()
    {
        var screen = Show(PanelChoice.Preview);
        var leaf = screen.ViewModel.Areas.Leaves()[(int)PanelSidePosition.Left];

        leaf.Source = "Output 2";
        TestServiceProviderFactory.Pump();

        Assert.Same(screen.ViewModel.PreviewReceivers.ReceiverOf("CMiX Preview"), PreviewOf(screen.Left).DataContext);
        Assert.Null(NumbersOf(screen.Left).SelectedItem);
        Assert.True(PreviewToggleOf(screen.Left).IsChecked);
        Assert.Equal("Output 2", leaf.Source);
    }

    // The file keeps the English name of the output in each language.
    [AvaloniaFact]
    public void Source_SavedInOneLanguageAndLoadedInTheOther_ShowsTheSameOutput()
    {
        var screen = Show(PanelChoice.Preview);
        AddRootGroup(screen.ViewModel, 3);
        var leaf = screen.ViewModel.Areas.Leaves()[(int)PanelSidePosition.Left];

        var fromChinese = "";
        LanguageScope.RunInChinese(() => fromChinese = PickAndSave());
        LoadAndCheck(fromChinese);

        var fromEnglish = PickAndSave();
        LanguageScope.RunInChinese(() => LoadAndCheck(fromEnglish));

        string PickAndSave()
        {
            leaf.Source = null;
            TestServiceProviderFactory.Pump();
            Click(screen, NumberItemsOf(screen.Left)[2]);
            var json = JsonSerializer.Serialize(AreaSettings.From(leaf));
            Assert.Contains("\"Source\":\"Output 3\"", json);
            return json;
        }

        void LoadAndCheck(string json)
        {
            leaf.Source = null;
            TestServiceProviderFactory.Pump();
            Assert.Null(NumbersOf(screen.Left).SelectedItem);

            leaf.Source = JsonSerializer.Deserialize<AreaSettings>(json)!.Source;
            TestServiceProviderFactory.Pump();

            Assert.Same(screen.ViewModel.PreviewSources.Outputs[2], NumbersOf(screen.Left).SelectedItem);
            Assert.Same(screen.ViewModel.PreviewReceivers.ReceiverOf("CMiX Output 3"), PreviewOf(screen.Left).DataContext);
        }
    }

    [AvaloniaFact]
    public void Source_TheOutputGoesAndComesBack_ShowsPreviewThenTheOutput()
    {
        var screen = Show(PanelChoice.Preview);
        var group = AddRootGroup(screen.ViewModel, 1);
        screen.ViewModel.Areas.Leaves()[(int)PanelSidePosition.Left].Source = "Output 1";
        TestServiceProviderFactory.Pump();
        Assert.Same(screen.ViewModel.PreviewSources.Outputs[0], NumbersOf(screen.Left).SelectedItem);

        group.SelectedOutput.Value = 0;
        TestServiceProviderFactory.Pump();
        Assert.Same(screen.ViewModel.PreviewReceivers.ReceiverOf("CMiX Preview"), PreviewOf(screen.Left).DataContext);
        Assert.Null(NumbersOf(screen.Left).SelectedItem);
        Assert.True(PreviewToggleOf(screen.Left).IsChecked);

        group.SelectedOutput.Value = 1;
        TestServiceProviderFactory.Pump();
        Assert.Same(screen.ViewModel.PreviewReceivers.ReceiverOf("CMiX Output 1"), PreviewOf(screen.Left).DataContext);
        Assert.Same(screen.ViewModel.PreviewSources.Outputs[0], NumbersOf(screen.Left).SelectedItem);
    }

    [AvaloniaFact]
    public void Source_TwoPanelsOnOneSource_ShareOneReceiver()
    {
        var screen = Show(PanelChoice.Preview);
        TestServiceProviderFactory.ShowChoice(screen.ViewModel, PanelChoice.Preview, PanelSidePosition.Right);
        AddRootGroup(screen.ViewModel, 1);
        foreach (var position in new[] { PanelSidePosition.Left, PanelSidePosition.Right })
            screen.ViewModel.Areas.Leaves()[(int)position].Source = "Output 1";
        TestServiceProviderFactory.Pump();

        var right = TestServiceProviderFactory.PanelSideAt(screen.Window, PanelSidePosition.Right);
        var receiver = Assert.IsType<PreviewReceiver>(PreviewOf(screen.Left).DataContext);

        Assert.Same(receiver, PreviewOf(right).DataContext);
        Assert.Equal("CMiX Output 1", receiver.SenderName);
    }

    private static PreviewReceiver ReceiverIn(PanelSide panel) => Assert.IsType<PreviewReceiver>(PreviewOf(panel).DataContext);

    private static void SetChannel(PanelSide panel, PreviewChannel channel)
    {
        panel.PreviewArea!.Channel = channel;
        TestServiceProviderFactory.Pump();
    }

    [AvaloniaFact]
    public void Channel_TwoPanelsOnOneSource_ShareAReceiverOnlyOnOneChannel()
    {
        var screen = Show(PanelChoice.Preview);
        TestServiceProviderFactory.ShowChoice(screen.ViewModel, PanelChoice.Preview, PanelSidePosition.Right);
        TestServiceProviderFactory.Pump();
        var right = TestServiceProviderFactory.PanelSideAt(screen.Window, PanelSidePosition.Right);
        var all = ReceiverIn(right);
        Assert.Equal(2, all.AttachedCount);

        SetChannel(screen.Left, PreviewChannel.Alpha);
        var alpha = ReceiverIn(screen.Left);
        Assert.NotSame(all, alpha);
        Assert.Same(all, ReceiverIn(right));
        Assert.Equal(PreviewChannel.All, right.PreviewArea!.Channel);
        Assert.Equal(1, all.AttachedCount);
        Assert.Equal(1, alpha.AttachedCount);

        SetChannel(right, PreviewChannel.Alpha);
        Assert.Same(alpha, ReceiverIn(right));
        Assert.Equal(0, all.AttachedCount);
        Assert.Equal(2, alpha.AttachedCount);
    }

    [AvaloniaFact]
    public void Channel_ChangedThereAndBackTwoTimes_LeavesTheOldReceiver()
    {
        var screen = Show(PanelChoice.Preview);
        var all = ReceiverIn(screen.Left);
        var red = screen.ViewModel.PreviewReceivers.ChannelReceiverOf("CMiX Preview", PreviewChannel.Red);

        for (var round = 0; round < 2; round++)
        {
            SetChannel(screen.Left, PreviewChannel.Red);
            Assert.Same(red, ReceiverIn(screen.Left));
            Assert.Equal(0, all.AttachedCount);
            Assert.Equal(1, red.AttachedCount);

            SetChannel(screen.Left, PreviewChannel.All);
            Assert.Same(all, ReceiverIn(screen.Left));
            Assert.Equal(1, all.AttachedCount);
            Assert.Equal(0, red.AttachedCount);
        }
    }

    [AvaloniaFact]
    public void Choice_Preview_GivesTheGuidesAndTheZoomToItsViews()
    {
        var screen = Show(PanelChoice.Preview);
        var area = screen.Left.PreviewArea!;
        var view = PreviewOf(screen.Left);
        var guides = view.GetVisualDescendants().OfType<FrameGuides>().Single();

        Assert.Same(area.Guides, view.Guides);
        Assert.Same(area.Zoom, view.Zoom);
        Assert.Same(area.Guides, guides.Guides);
        Assert.Same(area.Zoom, guides.Zoom);
    }

    // The new receiver has no image yet, so the zoom shows no scale until an image comes.
    [AvaloniaFact]
    public void Channel_Changed_KeepsTheZoom()
    {
        var screen = Show(PanelChoice.Preview);
        var zoom = screen.Left.PreviewArea!.Zoom;
        void GiveImage() => zoom.Update(new Size(400, 300), new PixelSize(200, 100), 1);
        GiveImage();
        zoom.SetScale(3);
        zoom.PanBy(new Vector(30, 20));
        var place = zoom.ImageRect;

        foreach (var channel in new[] { PreviewChannel.Green, PreviewChannel.All })
        {
            SetChannel(screen.Left, channel);
            Assert.Equal(0, zoom.Scale);
            GiveImage();

            Assert.Same(zoom, PreviewOf(screen.Left).Zoom);
            Assert.Equal(PreviewZoomMode.Free, zoom.Mode);
            Assert.Equal(3, zoom.Scale);
            Assert.Equal(place, zoom.ImageRect);
        }
    }

    [AvaloniaFact]
    public void Source_Changed_KeepsTheChannel()
    {
        var screen = Show(PanelChoice.Preview);
        AddRootGroup(screen.ViewModel, 1);
        AddRootGroup(screen.ViewModel, 2);
        SetChannel(screen.Left, PreviewChannel.Blue);

        foreach (var output in new[] { "Output 1", "Output 2" })
        {
            screen.Left.Source = output;
            TestServiceProviderFactory.Pump();

            Assert.Equal(PreviewChannel.Blue, screen.Left.PreviewArea!.Channel);
            Assert.Same(screen.ViewModel.PreviewReceivers.ChannelReceiverOf("CMiX " + output, PreviewChannel.Blue), ReceiverIn(screen.Left));
        }
    }

    [AvaloniaFact]
    public void Channel_ChangedOutsideTheWindow_ShowsAtOnceAndWhenThePanelComesBack()
    {
        var screen = Show(PanelChoice.Preview);
        var panel = new PanelSide { Context = screen.ViewModel, Choice = PanelChoice.Preview };
        var window = windows.Add(new Window { Content = panel, Width = 600, Height = 400 });
        window.Show();
        TestServiceProviderFactory.Pump();
        var alpha = screen.ViewModel.PreviewReceivers.ChannelReceiverOf("CMiX Preview", PreviewChannel.Alpha);
        Assert.NotSame(alpha, ReceiverIn(panel));

        window.Content = null;
        TestServiceProviderFactory.Pump();
        SetChannel(panel, PreviewChannel.Alpha);
        Assert.Same(alpha, panel.PreviewArea!.Receiver);

        window.Content = panel;
        TestServiceProviderFactory.Pump();
        Assert.Same(alpha, ReceiverIn(panel));
    }

    private static AreaLeaf LeafOf(Scene screen) => screen.ViewModel.Areas.Leaves()[(int)PanelSidePosition.Left];

    private static PreviewGuides GuidesIn(string? text)
    {
        var guides = new PreviewGuides();
        guides.ReadFrom(text);
        return guides;
    }

    private static CMiX.Studio.Avalonia.Tree.TreeViewSettings TogglesIn(string? text) => CMiX.Studio.Avalonia.Tree.TreeViewSettings.Read(text);

    [AvaloniaFact]
    public void PanelSettings_AToggleAGuideAndTheToggleAgain_KeepsBothAndTheToggles()
    {
        var screen = Show(PanelChoice.Preview);
        var leaf = LeafOf(screen);
        var toggles = screen.Left.TreeViewSettings;
        var guides = screen.Left.PreviewArea!.Guides;

        toggles.ShowsFilters = false;
        guides.Shown.Add(PreviewGuide.Thirds);
        Assert.False(TogglesIn(leaf.PanelSettings).ShowsFilters);
        Assert.Equal([PreviewGuide.Thirds], GuidesIn(leaf.PanelSettings).Shown);

        toggles.ShowsFilters = true;
        toggles.ShowsLights = false;

        Assert.True(TogglesIn(leaf.PanelSettings).ShowsFilters);
        Assert.False(TogglesIn(leaf.PanelSettings).ShowsLights);
        Assert.Equal([PreviewGuide.Thirds], GuidesIn(leaf.PanelSettings).Shown);
        Assert.Equal([PreviewGuide.Thirds], guides.Shown);
        Assert.Same(toggles, screen.Left.TreeViewSettings);
    }

    [AvaloniaFact]
    public void PanelSettings_EachSavedValue_ReachesTheArea()
    {
        var screen = Show(PanelChoice.Preview);
        var leaf = LeafOf(screen);
        var guides = screen.Left.PreviewArea!.Guides;

        guides.Shown.Add(PreviewGuide.Grid);
        guides.GridCells = 8;
        Assert.Equal(8, GuidesIn(leaf.PanelSettings).GridCells);
        guides.GridGap = PreviewGridGap.Small;
        Assert.Equal(PreviewGridGap.Small, GuidesIn(leaf.PanelSettings).GridGap);
        guides.RadialParts = 4;
        Assert.Equal(4, GuidesIn(leaf.PanelSettings).RadialParts);
        guides.IsHidden = true;
        Assert.True(GuidesIn(leaf.PanelSettings).IsHidden);

        guides.Shown.Add(PreviewGuide.Center);
        Assert.False(GuidesIn(leaf.PanelSettings).IsHidden);
        Assert.Equal([PreviewGuide.Center, PreviewGuide.Grid], GuidesIn(leaf.PanelSettings).Shown.Order());
        guides.Shown.Clear();
        Assert.Empty(GuidesIn(leaf.PanelSettings).Shown);
    }

    [AvaloniaFact]
    public void PanelSettings_AZoomAndAChannel_AreNotInTheText()
    {
        var screen = Show(PanelChoice.Preview);
        var leaf = LeafOf(screen);
        var area = screen.Left.PreviewArea!;
        ChangeZoomAndChannel(PreviewChannel.Red, 3);
        Assert.Null(leaf.PanelSettings);

        area.Guides.Shown.Add(PreviewGuide.Thirds);
        var text = leaf.PanelSettings!;
        Assert.DoesNotContain("Zoom", text);
        Assert.DoesNotContain("Channel", text);
        Assert.DoesNotContain("Red", text);

        ChangeZoomAndChannel(PreviewChannel.Blue, 2);
        Assert.Same(text, leaf.PanelSettings);

        void ChangeZoomAndChannel(PreviewChannel channel, double scale)
        {
            SetChannel(screen.Left, channel);
            area.Zoom.Update(new Size(400, 300), new PixelSize(200, 100), 1);
            area.Zoom.SetScale(scale);
            Assert.Equal(scale, area.Zoom.Scale);
        }
    }

    [AvaloniaFact]
    public void SplitArea_WithGuides_CopiesThemAndThenEachPanelHasItsOwn()
    {
        var screen = Show(PanelChoice.Preview);
        var leaf = LeafOf(screen);
        screen.Left.PreviewArea!.Guides.Shown.Add(PreviewGuide.Thirds);
        screen.Left.PreviewArea!.Guides.Shown.Add(PreviewGuide.Grid);
        screen.Left.PreviewArea!.Guides.GridCells = 32;

        var split = screen.ViewModel.Areas.SplitArea(leaf, SplitDirection.Vertical);
        TestServiceProviderFactory.Pump();
        var first = PanelOf(leaf).PreviewArea!.Guides;
        var second = PanelOf((AreaLeaf)split.Second).PreviewArea!.Guides;

        Assert.NotSame(first, second);
        Assert.Equal([PreviewGuide.Thirds, PreviewGuide.Grid], first.Shown.Order());
        Assert.Equal([PreviewGuide.Thirds, PreviewGuide.Grid], second.Shown.Order());
        Assert.Equal(32, second.GridCells);

        second.Shown.Remove(PreviewGuide.Thirds);
        second.GridCells = 8;
        first.Shown.Add(PreviewGuide.Center);
        TestServiceProviderFactory.Pump();

        Assert.Equal([PreviewGuide.Center, PreviewGuide.Thirds, PreviewGuide.Grid], first.Shown.Order());
        Assert.Equal(32, first.GridCells);
        Assert.Equal([PreviewGuide.Grid], second.Shown);
        Assert.Equal(8, second.GridCells);

        PanelSide PanelOf(AreaLeaf area) => (PanelSide)screen.Window.FindControl<PanelAreas>("panelAreas")!.HostOf(area)!.Child!;
    }

    [AvaloniaFact]
    public void PanelSettings_AnOlderTextWithOnlyToggles_GivesNoGuideAndStays()
    {
        var screen = Show(PanelChoice.Preview);
        var leaf = LeafOf(screen);
        screen.Left.PreviewArea!.Guides.Shown.Add(PreviewGuide.Thirds);
        var text = new CMiX.Studio.Avalonia.Tree.TreeViewSettings { ShowsFilters = false }.Write();

        leaf.PanelSettings = text;
        TestServiceProviderFactory.Pump();

        Assert.Empty(screen.Left.PreviewArea!.Guides.Shown);
        Assert.False(screen.Left.TreeViewSettings.ShowsFilters);
        Assert.Same(text, leaf.PanelSettings);
    }

    [AvaloniaFact]
    public void Choice_FromTreeToPreviewAndBack_KeepsTheTogglesAndTheGuides()
    {
        var screen = Show(PanelChoice.Tree);
        var leaf = LeafOf(screen);
        screen.Left.TreeViewSettings.ShowsModifiers = true;

        for (var round = 0; round < 2; round++)
        {
            TestServiceProviderFactory.ShowChoice(screen.ViewModel, PanelChoice.Preview, PanelSidePosition.Left);
            if (round == 0)
                screen.Left.PreviewArea!.Guides.Shown.Add(PreviewGuide.Radial);
            AssertBoth();

            TestServiceProviderFactory.ShowChoice(screen.ViewModel, PanelChoice.Tree, PanelSidePosition.Left);
            AssertBoth();
        }

        void AssertBoth()
        {
            Assert.True(TogglesIn(leaf.PanelSettings).ShowsModifiers);
            Assert.Equal([PreviewGuide.Radial], GuidesIn(leaf.PanelSettings).Shown);
            Assert.True(screen.Left.TreeViewSettings.ShowsModifiers);
            Assert.Equal([PreviewGuide.Radial], screen.Left.PreviewArea!.Guides.Shown);
        }
    }

    // The leaf is the data context of the window, so PanelSettings is null while the panel is out of it.
    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void PanelSettings_ThePanelLeavesTheWindowTwoTimes_KeepsTheTextAndTheGuides(bool isViewOpen)
    {
        var screen = Show(PanelChoice.Tabs);
        var leaf = new AreaLeaf(PanelChoice.Preview.Key);
        var window = windows.Add(new Window { DataContext = leaf, Width = 600, Height = 600 });
        var panel = PanelOnTheLeaf();
        window.Content = panel;
        window.Show();
        TestServiceProviderFactory.Pump();
        panel.PreviewArea!.Guides.Shown.Add(PreviewGuide.Grid);
        panel.PreviewArea!.Guides.Shown.Add(PreviewGuide.Radial);
        panel.PreviewArea!.Guides.GridCells = 32;
        panel.PreviewArea!.Guides.IsHidden = true;
        var text = leaf.PanelSettings;

        for (var round = 0; round < 2; round++)
        {
            if (isViewOpen)
                panel.PreviewArea!.IsViewOpen = true;
            TestServiceProviderFactory.Pump();

            window.Content = null;
            TestServiceProviderFactory.Pump();
            Assert.Null(panel.PanelSettings);
            Assert.Same(text, leaf.PanelSettings);

            window.Content = panel;
            TestServiceProviderFactory.Pump();
            AssertGuides(panel);
        }

        var other = PanelOnTheLeaf();
        window.Content = other;
        TestServiceProviderFactory.Pump();
        AssertGuides(other);

        PanelSide PanelOnTheLeaf()
        {
            var side = new PanelSide { Context = screen.ViewModel, Choice = PanelChoice.Preview };
            side.Bind(PanelSide.PanelSettingsProperty, new Binding(nameof(AreaLeaf.PanelSettings)) { Mode = BindingMode.TwoWay });
            return side;
        }

        void AssertGuides(PanelSide side)
        {
            Assert.Same(text, leaf.PanelSettings);
            Assert.Equal([PreviewGuide.Grid, PreviewGuide.Radial], side.PreviewArea!.Guides.Shown.Order());
            Assert.Equal(32, side.PreviewArea!.Guides.GridCells);
            Assert.True(side.PreviewArea!.Guides.IsHidden);
        }
    }

    private Window ShowAlone(PanelSide panel)
    {
        var window = windows.Add(new Window { Content = panel, Width = 600, Height = 400 });
        window.Show();
        TestServiceProviderFactory.Pump();
        return window;
    }

    [AvaloniaFact]
    public void PreviewArea_WithNoContext_IsNullAndGivesNoError()
    {
        var panel = new PanelSide { Choice = PanelChoice.Preview, Source = "Output 2" };
        var window = ShowAlone(panel);

        for (var round = 0; round < 2; round++)
        {
            Assert.Null(panel.PreviewArea);
            Assert.Null(PreviewOf(panel).Zoom);
            window.Click(window.CenterOf(PreviewToggleOf(panel)));
            panel.PanelSettings = $"{{\"PreviewGridCells\":{8 + 8 * round}}}";
            Assert.Equal("Output 2", panel.Source);

            window.Content = null;
            TestServiceProviderFactory.Pump();
            window.Content = panel;
            TestServiceProviderFactory.Pump();
        }
    }

    [AvaloniaFact]
    public void PreviewArea_PanelSettingsAndSourceBeforeTheContext_ReadsBothAndWritesNothing()
    {
        var saved = new PreviewGuides { GridCells = 32 };
        saved.Shown.Add(PreviewGuide.Grid);
        var text = saved.WriteInto(null);
        var main = Show(PanelChoice.Tabs).ViewModel;
        AddRootGroup(main, 2);
        var panel = new PanelSide { Choice = PanelChoice.Preview, PanelSettings = text, Source = "Output 2" };
        ShowAlone(panel);

        panel.Context = main;
        TestServiceProviderFactory.Pump();

        Assert.Equal([PreviewGuide.Grid], panel.PreviewArea!.Guides.Shown);
        Assert.Equal(32, panel.PreviewArea.Guides.GridCells);
        Assert.Same(main.PreviewSources.Outputs[1], NumbersOf(panel).SelectedItem);
        Assert.Same(text, panel.PanelSettings);
        Assert.Equal("Output 2", panel.Source);
    }

    // As in the main window, each binding gives null while the panel is out of the window, also the one of the Context.
    [AvaloniaFact]
    public void PreviewArea_ThePanelLeavesTheWindowTwoTimes_StaysWithItsValuesAndTheSavedArea()
    {
        var main = Show(PanelChoice.Tabs).ViewModel;
        var leaf = new AreaLeaf(PanelChoice.Preview.Key) { Source = "Output 2" };
        var panel = new PanelSide { Choice = PanelChoice.Preview };
        panel.Bind(PanelSide.SourceProperty, new Binding(nameof(AreaLeaf.Source)) { Mode = BindingMode.TwoWay });
        panel.Bind(PanelSide.PanelSettingsProperty, new Binding(nameof(AreaLeaf.PanelSettings)) { Mode = BindingMode.TwoWay });
        panel.Bind(PanelSide.ContextProperty, new Binding(nameof(Window.Tag)) { RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor) { AncestorType = typeof(Window) } });
        var window = windows.Add(new Window { DataContext = leaf, Tag = main, Content = panel, Width = 600, Height = 400 });
        window.Show();
        TestServiceProviderFactory.Pump();
        var area = panel.PreviewArea!;
        area.Guides.Shown.Add(PreviewGuide.Thirds);
        area.Channel = PreviewChannel.Blue;
        area.Zoom.Update(new Size(400, 300), new PixelSize(200, 100), 1);
        area.Zoom.SetScale(3);
        var text = leaf.PanelSettings;
        Assert.NotNull(text);

        for (var round = 0; round < 2; round++)
        {
            window.Content = null;
            TestServiceProviderFactory.Pump();
            Assert.Null(panel.Context);
            Assert.Null(panel.Source);
            Assert.Same(area, panel.PreviewArea);
            AssertSaved();

            window.Content = panel;
            TestServiceProviderFactory.Pump();
            Assert.Same(area, panel.PreviewArea);
            Assert.Equal(PreviewChannel.Blue, area.Channel);
            Assert.Equal([PreviewGuide.Thirds], area.Guides.Shown);
            Assert.Equal("Output 2", area.Source);
            AssertSaved();
            area.Zoom.Update(new Size(400, 300), new PixelSize(200, 100), 1);
            Assert.Equal(PreviewZoomMode.Free, area.Zoom.Mode);
            Assert.Equal(3, area.Zoom.Scale);
        }

        AddRootGroup(main, 2);
        Assert.Same(main.PreviewSources.Outputs[1], area.ShownOutput);

        area.ShowPreview();
        Assert.Null(leaf.Source);

        void AssertSaved()
        {
            Assert.Equal("Output 2", leaf.Source);
            Assert.Same(text, leaf.PanelSettings);
        }
    }

    [AvaloniaFact]
    public void PreviewArea_AnotherContext_IsNewAndTheOldOneIsNoLongerHeard()
    {
        var main = Show(PanelChoice.Tabs).ViewModel;
        var other = TestServiceProviderFactory.Create().GetRequiredService<Main>();
        var panel = new PanelSide { Context = main, Choice = PanelChoice.Preview, Source = "Output 2" };
        ShowAlone(panel);
        var old = panel.PreviewArea!;
        old.Guides.Shown.Add(PreviewGuide.Thirds);
        var text = panel.PanelSettings;

        panel.Context = other;
        TestServiceProviderFactory.Pump();

        var area = panel.PreviewArea!;
        Assert.NotSame(old, area);
        Assert.Same(other.PreviewSources, area.Sources);
        Assert.Equal([PreviewGuide.Thirds], area.Guides.Shown);
        Assert.Same(area.Receiver, PreviewOf(panel).DataContext);
        Assert.Same(area.Zoom, PreviewOf(panel).Zoom);

        old.Guides.GridCells = 8;
        old.Source = "Output 3";
        Assert.Same(text, panel.PanelSettings);
        Assert.Equal("Output 2", panel.Source);

        old.Source = "Output 2";
        AddRootGroup(main, 2);
        Assert.True(old.ShowsPreview);
        Assert.True(area.ShowsPreview);

        AddRootGroup(other, 2);
        Assert.Same(other.PreviewSources.Outputs[1], NumbersOf(panel).SelectedItem);

        area.Guides.GridCells = 32;
        Assert.Equal(32, GuidesIn(panel.PanelSettings).GridCells);
        area.ShowPreview();
        Assert.Null(panel.Source);
    }
}
