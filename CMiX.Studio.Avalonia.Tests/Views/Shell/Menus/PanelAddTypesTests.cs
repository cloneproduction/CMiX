// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Compositing;
using CMiX.Core.Entities;
using CMiX.Core.Factories;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Add;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.Studio.Avalonia.Views.Shell.Menus;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Controls.Pickers;
using CMiX.UI.Controls.Toggles;
using CMiX.UI.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Menus;

// The add panel shows the types in a grouped search list. The add menus do not offer a type with HiddenInMenu,
// nor the types that do not work yet. A project can still hold them.
public class PanelAddTypesTests : IDisposable
{
    private readonly TestWindows windows = new();

    private readonly TempFolder temp = TempFolder.Create("paneladdtypes");

    public void Dispose()
    {
        windows.Dispose();
        temp.Dispose();
    }

    public class HiddenMenuOwner
    {
    }

    [ModifierPanel(typeof(HiddenMenuOwner))]
    public class VisibleMenuModifier
    {
    }

    [HiddenInMenu]
    [ModifierPanel(typeof(HiddenMenuOwner))]
    public class HiddenMenuModifier
    {
    }

    public interface IMenuItem
    {
    }

    public class VisibleMenuItem : IMenuItem
    {
    }

    [HiddenInMenu]
    public class HiddenMenuItem : IMenuItem
    {
    }

    public interface IThreeAddables
    {
    }

    public class ThreeAddableA : IThreeAddables
    {
    }

    public class ThreeAddableB : IThreeAddables
    {
    }

    public class ThreeAddableC : IThreeAddables
    {
    }

    private PanelAddTypes ShowInWindow(Type interfaceType)
    {
        var panel = new PanelAddTypes { Interface = interfaceType };
        windows.Add(new Window { Content = panel, Width = 400, Height = 400 }).Show();
        Dispatcher.UIThread.RunJobs();
        return panel;
    }

    // A history of the last adds on a temp file, as MainWindow has one.
    private RecentAddsState NewHistory() => new(new SettingsFile<StudioSettings>(temp.File(StudioSettings.FileName, "{}")));

    private PanelAddTypes ShowInWindow(Type interfaceType, RecentAddsState recentAdds)
    {
        var panel = new PanelAddTypes { Interface = interfaceType };
        var window = windows.Add(new Window { Content = panel, Width = 400, Height = 400 });
        window.SetValue(PanelAdd.RecentAddsProperty, recentAdds);
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return panel;
    }

    // The modulators in the dropdown of a toggle, in a window with this history. The toggle adds to the modulators of a Blur.
    private ToggleButtonPopup OpenModulatorsInPopup(PanelAddTypes panel, RecentAddsState recentAdds)
    {
        var blur = (Blur)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(Blur));
        var toggle = new ToggleButtonPopup
        {
            Content = "Add", PopupContent = panel, DataContext = blur.ModulatorManager,
            HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
        };
        var window = windows.Add(new Window { Content = toggle, Width = 900, Height = 600 });
        window.SetValue(PanelAdd.RecentAddsProperty, recentAdds);
        window.Show();
        Dispatcher.UIThread.RunJobs();
        toggle.IsChecked = true;
        Dispatcher.UIThread.RunJobs();
        return toggle;
    }

    private static void ClickEntry(ToggleButtonPopup toggle, Control entry)
    {
        PointerInput.Click((Window)TopLevel.GetTopLevel(toggle)!, entry, MouseButton.Left);
        TestServiceProviderFactory.Pump();
    }

    private static PickerGroup? RecentOf(PanelAddTypes panel) =>
        panel.List.Groups!.SingleOrDefault(group => group.Header == PanelAdd.RecentHeader);

    [AvaloniaFact]
    public void Show_AnyTypes_HasNoPaddingOfItsOwn()
    {
        var panel = ShowInWindow(typeof(IThreeAddables));

        Assert.Equal(new Thickness(0), panel.Padding);
    }

    [AvaloniaFact]
    public void Show_ThreeTypes_ShowsTheSearchAndOneEntryPerTypeWithNoHeader()
    {
        var panel = ShowInWindow(typeof(IThreeAddables));

        Assert.True(panel.List.ShowsSearch);
        Assert.Equal(["Three Addable A", "Three Addable B", "Three Addable C"], panel.List.VisibleTexts);
        Assert.DoesNotContain(panel.List.EntryVisuals, entry => entry.Classes.Contains("header"));
    }

    [AvaloniaFact]
    public void Show_AnEntry_EndsAtTheRightEdgeOfTheSearchField()
    {
        var panel = ShowInWindow(typeof(IThreeAddables));
        var search = panel.List.SearchField;
        var searchRight = search.TranslatePoint(new Point(search.Bounds.Width, 0), panel)!.Value.X;

        Assert.All(panel.List.EntryVisuals, entry => Assert.Equal(searchRight, entry.TranslatePoint(new Point(entry.Bounds.Width, 0), panel)!.Value.X, 0.5));
    }

    [AvaloniaFact]
    public void Show_AnyTypes_HasTheWidthOfTheAddPanel()
    {
        var panel = ShowInWindow(typeof(IThreeAddables));

        Assert.Equal((double)Application.Current!.FindResource("AddPanelWidth")!, panel.List.Bounds.Width);
    }

    private static IReadOnlyList<PickerItem> ItemsOf(PanelAddTypes panel) => Assert.Single(panel.List.Groups!).Items;

    private static bool HasIcon(Control entry) => entry.GetVisualDescendants().OfType<AppIcon>().Any();

    [AvaloniaTheory]
    [InlineData(typeof(IModulator), typeof(ModulatorCategory))]
    [InlineData(typeof(ITextureSource), typeof(SourceCategory))]
    public void Show_TheTypesWithCategories_ShowsOneFlatListWithTheCategoryAsTheLabel(Type interfaceType, Type categories)
    {
        var panel = ShowInWindow(interfaceType);

        var items = ItemsOf(panel);
        Assert.DoesNotContain(panel.List.EntryVisuals, entry => entry.Classes.Contains("header"));
        Assert.Equal(AddableTypes.ForInterface(interfaceType).Count, items.Count);
        Assert.Equal(items.Select(item => item.Text).Order(StringComparer.InvariantCultureIgnoreCase), items.Select(item => item.Text));
        Assert.Equal(Enum.GetNames(categories).Order(), items.Select(item => item.TypeLabel).Distinct().Order());
        Assert.All(panel.List.EntryVisuals, entry => Assert.True(HasIcon(entry)));
    }

    [AvaloniaFact]
    public void Show_TheModifiers_ShowsOneFlatListWithTheLabelModifierAndNoIcon()
    {
        var panel = new PanelAddTypes { PanelOwner = typeof(Entity) };
        windows.Add(new Window { Content = panel, Width = 400, Height = 400 }).Show();
        Dispatcher.UIThread.RunJobs();

        var items = ItemsOf(panel);
        Assert.Equal(items.Select(item => item.Text).Order(StringComparer.InvariantCultureIgnoreCase), items.Select(item => item.Text));
        Assert.All(items, item => Assert.Equal("Modifier", item.TypeLabel));
        Assert.DoesNotContain(panel.List.EntryVisuals, HasIcon);
    }

    // One search gives the same order in the Add menu of the tree and in this list.
    [AvaloniaTheory]
    [InlineData("noise")]
    [InlineData("tex")]
    [InlineData("no pat")]
    public void Type_ASearch_GivesTheOrderOfTheAddMenuOfTheTree(string search)
    {
        var tree = TreeFixtures.CreateScene().Tree;
        var ofTheTree = PanelAdd.ItemsOf(tree.Adds.GetAddGroups(tree.Selection.TargetNode)).Where(item => ((TreeAdd)item.Value!).Category == TreeCategory.Texture).ToList();
        var other = windows.Add(new Window { Content = new ListGroupedSearch { Groups = [new PickerGroup(string.Empty, ofTheTree)] }, Width = 400, Height = 400 });
        other.Show();
        var panel = ShowInWindow(typeof(ITextureSource));
        var expected = (ListGroupedSearch)other.Content!;

        expected.SearchText = search;
        panel.List.SearchText = search;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(expected.VisibleTexts, panel.List.VisibleTexts);
    }

    [AvaloniaFact]
    public void Type_External_FindsTheExternalModulators()
    {
        var panel = ShowInWindow(typeof(IModulator));

        panel.List.SearchText = "external";
        Dispatcher.UIThread.RunJobs();

        Assert.Contains("Redis Float", panel.List.VisibleTexts);
        Assert.DoesNotContain("LFO", panel.List.VisibleTexts);
    }

    // A pick calls AddItem of the PrefabManager, and the dropdown closes, as a click on a ButtonItem did.
    [AvaloniaFact]
    public void Click_AnEntry_AddsTheTypeAndClosesTheDropdown()
    {
        var blur = (Blur)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(Blur));
        var panel = new PanelAddTypes { Interface = typeof(IModulator) };
        var toggle = new ToggleButtonPopup
        {
            Content = "Add", PopupContent = panel, DataContext = blur.ModulatorManager,
            HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
        };
        var window = windows.Add(new Window { Content = toggle, Width = 900, Height = 600 });
        window.Show();
        Dispatcher.UIThread.RunJobs();
        var popup = toggle.GetLogicalChildren().OfType<Popup>().Single();
        toggle.IsChecked = true;
        Dispatcher.UIThread.RunJobs();
        Assert.True(popup.IsOpen);

        var entry = panel.List.EntryVisuals[panel.List.VisibleTexts.ToList().IndexOf("LFO")];
        PointerInput.Click(window, entry, MouseButton.Left);
        TestServiceProviderFactory.Pump();

        Assert.Contains(blur.ModulatorManager.ManagerData.Items, item => item is LFOModulator);
        Assert.False(popup.IsOpen);
    }

    // Ctrl does nothing special in this list.
    [AvaloniaFact]
    public void Enter_WithControl_AddsAtTheEndAndClosesTheDropdown()
    {
        var panel = new PanelAddTypes { Interface = typeof(IModulator) };
        var toggle = OpenModulatorsInPopup(panel, NewHistory());
        var manager = (PrefabManager)toggle.DataContext!;
        manager.Edits.AddItem(typeof(RandomModulator));
        panel.List.SearchText = "lfo";
        Dispatcher.UIThread.RunJobs();

        ((Window)TopLevel.GetTopLevel(toggle)!).Press(PhysicalKey.Enter, RawInputModifiers.Control);
        TestServiceProviderFactory.Pump();

        Assert.Equal([typeof(RandomModulator), typeof(LFOModulator)], manager.ManagerData.Items.Select(item => item.GetType()));
        Assert.False(toggle.IsChecked);
    }

    private static List<object?> Offered(PanelAddTypes panel) =>
        panel.List.Groups!.SelectMany(group => group.Items).Select(item => (object?)((TreeAdd)item.Value!).Type).ToList();

    [AvaloniaFact]
    public void Offer_ATypeOfThePanelOwner_OffersIt()
    {
        var panel = new PanelAddTypes { PanelOwner = typeof(HiddenMenuOwner) };

        Assert.Contains(typeof(VisibleMenuModifier), Offered(panel));
    }

    [AvaloniaFact]
    public void Offer_AHiddenTypeOfThePanelOwner_LeavesItOut()
    {
        var panel = new PanelAddTypes { PanelOwner = typeof(HiddenMenuOwner) };

        Assert.DoesNotContain(typeof(HiddenMenuModifier), Offered(panel));
    }

    [AvaloniaFact]
    public void Offer_AHiddenTypeOfTheInterface_LeavesItOut()
    {
        var panel = new PanelAddTypes { Interface = typeof(IMenuItem) };

        Assert.Contains(typeof(VisibleMenuItem), Offered(panel));
        Assert.DoesNotContain(typeof(HiddenMenuItem), Offered(panel));
    }

    [AvaloniaFact]
    public void Offer_TheLayerMenu_LeavesOutTheRenderModifiers()
    {
        var offered = Offered(new PanelAddTypes { PanelOwner = typeof(Layer) });

        Assert.DoesNotContain(typeof(RenderRandomEntityModifier), offered);
        Assert.DoesNotContain(typeof(RenderSequenceEntityModifier), offered);
        Assert.Contains(typeof(AlphaModifier), offered);
    }

    [AvaloniaFact]
    public void Offer_TheEntityMenu_LeavesOutBillboard()
    {
        var offered = Offered(new PanelAddTypes { PanelOwner = typeof(Entity) });

        Assert.DoesNotContain(typeof(BillboardModifier), offered);
        Assert.Contains(typeof(TranslateModifier), offered);
    }

    [AvaloniaFact]
    public void Offer_TheTextEntityMenu_LeavesOutCharWriter()
    {
        var offered = Offered(new PanelAddTypes { PanelOwner = typeof(TextEntity) });

        Assert.DoesNotContain(typeof(CharWriterModifier), offered);
        Assert.Contains(typeof(SplitModifier), offered);
    }

    [AvaloniaFact]
    public void Offer_TheModulatorMenu_HoldsTheRedisModulators()
    {
        var offered = Offered(new PanelAddTypes { Interface = typeof(IModulator) });

        Assert.Contains(typeof(RedisFloatModulator), offered);
        Assert.Contains(typeof(RedisBoolModulator), offered);
        Assert.Contains(typeof(RedisIntModulator), offered);
        Assert.Contains(typeof(RandomModulator), offered);
    }

    [AvaloniaTheory]
    [InlineData(typeof(RenderRandomEntityModifier))]
    [InlineData(typeof(RenderSequenceEntityModifier))]
    [InlineData(typeof(BillboardModifier))]
    public void Create_AHiddenType_GivesAnItemOfThatType(Type type)
    {
        var provider = TestServiceProviderFactory.Create();

        var control = provider.GetRequiredService<ControlFactory>().Create(type);

        Assert.IsType(type, control);
    }

    [AvaloniaFact]
    public void Open_WithAHistory_ShowsNoRecentGroup()
    {
        var recentAdds = NewHistory();
        recentAdds.Remember(TreeAddIds.ForType(typeof(LFOModulator)));

        var panel = ShowInWindow(typeof(IModulator), recentAdds);

        Assert.Null(RecentOf(panel));
        Assert.DoesNotContain(PanelAdd.RecentHeader, panel.List.VisibleTexts);
        Assert.Single(panel.List.VisibleTexts, text => text == "LFO");
    }

    [AvaloniaFact]
    public void Pick_AnEntry_IsStillRemembered()
    {
        var file = new SettingsFile<StudioSettings>(temp.File(StudioSettings.FileName, "{}"));
        var panel = new PanelAddTypes { Interface = typeof(IModulator) };
        var toggle = OpenModulatorsInPopup(panel, new RecentAddsState(file));

        ClickEntry(toggle, panel.List.EntryVisuals[panel.List.VisibleTexts.ToList().IndexOf("LFO")]);

        Assert.Equal([TreeAddIds.ForType(typeof(LFOModulator))], file.Current.Interface!.RecentAdds);
    }

    // The popup builds its entries again at each opening.
    [AvaloniaFact]
    public void Open_AfterAChangeOfLanguage_HasTheNewWordsAndFindsTheEnglishName()
    {
        var panel = new PanelAddTypes { Interface = typeof(IModulator) };
        var toggle = OpenModulatorsInPopup(panel, NewHistory());
        Assert.Contains("Step", panel.List.VisibleTexts);

        LanguageScope.RunInChinese(() =>
        {
            toggle.IsChecked = false;
            Dispatcher.UIThread.RunJobs();
            toggle.IsChecked = true;
            Dispatcher.UIThread.RunJobs();
            Assert.Contains(ItemsOf(panel), item => item.TypeLabel == "内部");

            foreach (var text in new[] { "step", "步进", "internal step", "内部 步进" })
            {
                panel.List.SearchText = text;
                Dispatcher.UIThread.RunJobs();

                Assert.Equal(["步进"], panel.List.VisibleTexts);
            }
        });
    }
}
