// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;
using CMiX.Core.Compositing;
using CMiX.Core.Entities;
using CMiX.Core.Factories;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Rendering;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using CMiX.Foundation;
using CMiX.Foundation.BaseControls;
using CMiX.Studio.Avalonia.Language;
using CMiX.Studio.Avalonia.Shell.Areas;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views.Compositing;
using CMiX.Studio.Avalonia.Views.Modulation;
using CMiX.Studio.Avalonia.Views.Prefabs;
using CMiX.Studio.Avalonia.Views.Rendering;
using CMiX.Studio.Avalonia.Views.Shell.Areas;
using CMiX.Studio.Avalonia.Views.Tree;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Controls.Pickers;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Popups.Frames;
using CMiX.UI.Values;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests;

// Each view that shows an item shows its default name in the language of the Studio, at once. A name of the user stays, and the project keeps English.
public class ItemNameViewTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private T Show<T>(T view) where T : Control
    {
        windows.Add(new Window { Content = view, Width = 400, Height = 600 }).Show();
        TestServiceProviderFactory.Pump();
        return view;
    }

    private static T Part<T>(Control view) where T : Control => view.GetVisualDescendants().OfType<T>().First();

    private static string? DisplayOf(Control view) =>
        view.GetVisualDescendants().OfType<TextBlock>().First(text => text.Name == "textDisplay" && text.IsEffectivelyVisible).Text;

    private static GenericValue<string> NameOf(IControl item) => ((IPrefab)item).Name;

    private static PrefabManager ListWith(Type type)
    {
        var list = TestServiceProviderFactory.Create().GetRequiredService<PrefabManager>();
        list.AddItem(type);
        return list;
    }

    // Light is also a word of CMiX, and here it is a name of the user.
    private static void AssertFollowsTheLanguage(GenericValue<string> name, Func<string?> shown)
    {
        var english = name.Value;
        var chinese = LanguageChoice.Chinese.Table().Of(english);
        Assert.NotEqual(english, chinese);
        Assert.Equal(english, shown());

        LanguageScope.RunInChinese(() =>
        {
            TestServiceProviderFactory.Pump();
            Assert.Equal(chinese, shown());
            Assert.Equal(english, name.Value);

            name.Value = "Light";
            TestServiceProviderFactory.Pump();
            Assert.Equal("Light", shown());

            name.Value = english;
            TestServiceProviderFactory.Pump();
            Assert.Equal(chinese, shown());
        });

        TestServiceProviderFactory.Pump();
        Assert.Equal(english, shown());
    }

    [AvaloniaFact]
    public void Show_TheEntryOfAComposable_FollowsTheLanguage()
    {
        var layer = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(Layer));
        var entry = Show(new EntryComposable { DataContext = layer });

        AssertFollowsTheLanguage(NameOf(layer), () => DisplayOf(entry));
    }

    [AvaloniaTheory]
    [MemberData(nameof(ItemBindingTests.EntryTypes), MemberType = typeof(ItemBindingTests))]
    public void Show_TheEntryOfASlot_FollowsTheLanguage(Type type)
    {
        var list = ListWith(type);
        var entry = Part<EntryIcon>(Show(new ListPrefabSlot { DataContext = list }));

        AssertFollowsTheLanguage(NameOf(list.SelectedItem), () => DisplayOf(entry));
    }

    [AvaloniaFact]
    public void Open_TheRepositoryOfASlot_FollowsTheLanguage()
    {
        var item = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(Entity));
        var view = Show(new ListPrefabSlot { DataContext = ListWith(typeof(Entity)), ItemsSource = new[] { item } });

        view.FindControl<ToggleButton>("swapToggle")!.IsChecked = true;
        TestServiceProviderFactory.Pump();
        var list = Part<ListPicker>(view.GetLogicalDescendants().OfType<Popup>().Single().Child!);

        AssertFollowsTheLanguage(NameOf(item), () => Part<TextBlock>(Part<Button>(list)).Text);
    }

    private SelectorPrefab ShowSelector(PrefabManager list) =>
        Show(new SelectorPrefab { DataContext = list, ItemsSource = list.ManagerData.Items });

    private static TextBoxEditable NameBoxOf(SelectorPrefab selector) =>
        selector.GetVisualDescendants().OfType<TextBoxEditable>().Single(box => box.Name == "nameBox");

    [AvaloniaFact]
    public void Show_TheNameBoxOfASelector_FollowsTheLanguage()
    {
        var list = ListWith(typeof(BubbleNoise));
        var box = NameBoxOf(ShowSelector(list));

        AssertFollowsTheLanguage(NameOf(list.SelectedItem), () => DisplayOf(box));
    }

    [AvaloniaFact]
    public void Show_TheTooltipOfASelector_FollowsTheLanguage()
    {
        var list = ListWith(typeof(BubbleNoise));
        var box = NameBoxOf(ShowSelector(list));

        AssertFollowsTheLanguage(NameOf(list.SelectedItem), () => Assert.IsType<TipContent>(ToolTip.GetTip(box)).Description);
    }

    [AvaloniaFact]
    public void Open_TheListOfASelector_FollowsTheLanguage()
    {
        var list = ListWith(typeof(BubbleNoise));
        var comboBox = Part<ComboBox>(ShowSelector(list));
        comboBox.IsDropDownOpen = true;
        TestServiceProviderFactory.Pump();

        AssertFollowsTheLanguage(NameOf(list.SelectedItem), () => Part<TextBlockTrimmed>(comboBox.ContainerFromIndex(0)!).Text);
    }

    [AvaloniaFact]
    public void Show_ACard_FollowsTheLanguage()
    {
        var list = ListWith(typeof(Blur));
        var card = Part<Card>(Show(new ListCardModifier { DataContext = list, AddContent = new Panel() }));

        AssertFollowsTheLanguage(NameOf(list.SelectedItem), () => DisplayOf(card));
    }

    private static EntryTree EntryOf(PanelInspectorScreen screen, TreeNode node) =>
        screen.Window.GetVisualDescendants().OfType<EntryTree>().First(entry => entry.DataContext == node);

    [AvaloniaFact]
    public void Show_AnEntryOfTheTree_FollowsTheLanguage()
    {
        var screen = PanelInspectorScreen.Show(windows);
        var entry = EntryOf(screen, screen.LayerNode);

        AssertFollowsTheLanguage(screen.Layer.Name, () => DisplayOf(entry));
        Assert.Equal(screen.Layer.Name.Value, screen.LayerNode.Header);
    }

    // The title of the key hints in the footer.
    [AvaloniaFact]
    public void Show_TheTitleOfAnEntryOfTheTree_FollowsTheLanguage()
    {
        var screen = PanelInspectorScreen.Show(windows);
        var entry = EntryOf(screen, screen.LayerNode);

        AssertFollowsTheLanguage(screen.Layer.Name, () => ControlTitle.Of(entry));
    }

    [AvaloniaFact]
    public void Show_TheHeaderOfTheInspector_FollowsTheLanguage()
    {
        var screen = PanelInspectorScreen.Show(windows);
        screen.Select(screen.LayerNode);

        AssertFollowsTheLanguage(screen.Layer.Name, () => screen.Title.Text);
    }

    [AvaloniaFact]
    public void Show_ASceneNamedBlur_KeepsTheNameInTheTreeAndInTheInspector()
    {
        var screen = PanelInspectorScreen.Show(windows);
        ((IPrefab)screen.CompositionNode.Item!).Name.Value = "Blur";
        screen.Select(screen.CompositionNode);

        LanguageScope.RunInChinese(() =>
        {
            TestServiceProviderFactory.Pump();
            Assert.Equal("Blur", DisplayOf(EntryOf(screen, screen.CompositionNode)));
            Assert.Equal("Blur", screen.Title.Text);
        });
    }

    [AvaloniaFact]
    public void Show_TheInspectorWithNoItem_ShowsTheHintInTheLanguage()
    {
        var screen = PanelInspectorScreen.Show(windows);
        Assert.Equal("Select an item in the tree", screen.Placeholder.Text);

        LanguageScope.RunInChinese(() =>
        {
            TestServiceProviderFactory.Pump();
            Assert.Equal("请在树中选择一个条目", screen.Placeholder.Text);
        });
    }

    [AvaloniaFact]
    public void Show_TheBarOfThePreview_FollowsTheLanguage()
    {
        var screen = PanelInspectorScreen.Show(windows);
        TestServiceProviderFactory.ShowChoice(screen.Window, PanelChoice.Preview, PanelSidePosition.Right);
        screen.Tree.SelectedNode = screen.LayerNode;
        TestServiceProviderFactory.Pump();
        var panel = TestServiceProviderFactory.PanelSideAt(screen.Window, PanelSidePosition.Right);
        var header = panel.GetVisualDescendants().OfType<Control>().Single(part => part.Name == "headerContent");
        var item = Assert.IsAssignableFrom<IPrefab>(screen.ViewModel.PreviewSelection.Item);

        AssertFollowsTheLanguage(item.Name, () => DisplayOf(header));
    }

    [AvaloniaFact]
    public void Show_TheOutputNumbersOfThePreview_FollowTheLanguage()
    {
        var screen = PanelInspectorScreen.Show(windows);
        TestServiceProviderFactory.ShowChoice(screen.Window, PanelChoice.Preview, PanelSidePosition.Right);
        TestServiceProviderFactory.Pump();
        var panel = TestServiceProviderFactory.PanelSideAt(screen.Window, PanelSidePosition.Right);
        var numbers = panel.GetVisualDescendants().OfType<ListBox>().Single(list => list.Name == "outputNumbers");

        AssertFollowsTheLanguage(screen.ViewModel.Project.OutputMappingManager.Items[2].Name, () => ToolTip.GetTip(numbers.ContainerFromIndex(2)!) as string);
    }

    [AvaloniaFact]
    public void Show_TheOutputNumbersOfTheInspector_FollowTheLanguage()
    {
        var screen = PanelInspectorScreen.Show(windows);
        screen.Select(screen.CompositionNode);
        var item = Part<SettingsOutput>(screen.Inspector).GetVisualDescendants().OfType<ListBoxItem>().ElementAt(2);

        AssertFollowsTheLanguage(screen.ViewModel.Project.OutputMappingManager.Items[2].Name, () => ToolTip.GetTip(item) as string);
    }

    [AvaloniaFact]
    public void Show_TheListOfTheOutputs_FollowsTheLanguage()
    {
        var outputs = TestServiceProviderFactory.Create().GetRequiredService<Project>().OutputMappingManager;
        var item = Show(new PanelOutputMappings { DataContext = outputs }).GetVisualDescendants().OfType<ListBoxItem>().ElementAt(2);

        AssertFollowsTheLanguage(outputs.Items[2].Name, () => DisplayOf(item));
    }
}
