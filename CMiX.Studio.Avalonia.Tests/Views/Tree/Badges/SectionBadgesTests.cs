// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Compositing;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Core.Modulation.Modulators;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Badges;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.Studio.Avalonia.Views.Modulation;
using CMiX.Studio.Avalonia.Views.Tree.Badges;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Panels;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using KaleidoscopeFilter = CMiX.Core.Texturing.Filters.Kaleidoscope;
using KaleidoscopeView = CMiX.Studio.Avalonia.Views.Kaleidoscope;

namespace CMiX.Studio.Avalonia.Tests.Views.Tree.Badges;

// A closed section or card shows the badges of the tree: the icon of the kind with the number of items or of modulated values.
public class SectionBadgesTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private StackPanel Show(ExpanderIndented section)
    {
        var stack = new StackPanel { Children = { section } };
        windows.Add(new Window { Content = stack, Width = 400, Height = 400 }).Show();
        Dispatcher.UIThread.RunJobs();
        return stack;
    }

    private static ExpanderIndented ClosedFilters(IEnumerable items)
    {
        var section = new ExpanderIndented { Header = "Filter", IsExpanded = false, Content = new Border() };
        SectionBadges.SetCategory(section, TreeCategory.Filter);
        SectionBadges.SetItems(section, items);
        return section;
    }

    private static BadgesKindCount BadgesOf(ExpanderIndented section) =>
        Assert.IsType<BadgesKindCount>(section.Suffix);

    [AvaloniaFact]
    public void Items_ThreeFilters_ShowsAFilterBadgeWithThree()
    {
        var section = ClosedFilters(new ObservableCollection<string> { "a", "b", "c" });
        Show(section);
        var badges = BadgesOf(section);

        Assert.True(badges.IsEffectivelyVisible);
        Assert.Equal([new KindCount(TreeCategory.Filter, 3)], SectionBadges.GetState(section)!.ShownKindCounts);
        Assert.Equal(TreeIcons.OfCategory(TreeCategory.Filter), badges.GetVisualDescendants().OfType<AppIcon>().Single(icon => icon.IsEffectivelyVisible).IconKey);
        Assert.Equal("3", badges.GetVisualDescendants().OfType<TextOutlined>().Single().Text);
    }

    [AvaloniaFact]
    public void Items_AddAFilter_CountsFour()
    {
        var items = new ObservableCollection<string> { "a", "b", "c" };
        var section = ClosedFilters(items);
        Show(section);

        items.Add("d");
        Dispatcher.UIThread.RunJobs();

        Assert.Equal([new KindCount(TreeCategory.Filter, 4)], SectionBadges.GetState(section)!.ShownKindCounts);
        Assert.Equal("4", BadgesOf(section).GetVisualDescendants().OfType<TextOutlined>().Single().Text);
    }

    [AvaloniaFact]
    public void Open_TheSection_HidesTheBadge()
    {
        var section = ClosedFilters(new ObservableCollection<string> { "a", "b", "c" });
        Show(section);

        section.IsExpanded = true;
        Dispatcher.UIThread.RunJobs();

        Assert.True(SectionBadges.GetState(section)!.IsOpen);
        Assert.False(BadgesOf(section).IsEffectivelyVisible);
    }

    [AvaloniaFact]
    public void Unload_TheSection_KeepsNoSubscription()
    {
        var items = new CountedItems();
        var section = ClosedFilters(items);
        var stack = Show(section);
        Assert.Equal(1, items.Subscriptions);

        stack.Children.Remove(section);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(0, items.Subscriptions);

        stack.Children.Add(section);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(1, items.Subscriptions);
    }

    private readonly IServiceProvider provider = TestServiceProviderFactory.Create();

    private KaleidoscopeFilter NewKaleidoscope() =>
        (KaleidoscopeFilter)provider.GetRequiredService<ControlFactory>().Create(typeof(KaleidoscopeFilter));

    private static ExpanderIndented ClosedCounting(KaleidoscopeFilter filter)
    {
        var section = new ExpanderIndented { Header = "Kaleidoscope", IsExpanded = false, DataContext = filter, Content = new KaleidoscopeView() };
        SectionBadges.SetCountsModulated(section, true);
        return section;
    }

    private static RandomModulator Bind(KaleidoscopeFilter filter, IModulatorBindable target)
    {
        if (filter.ModulatorManager.ManagerData.Items.Count == 0)
            filter.ModulatorManager.AddItem(typeof(RandomModulator));

        var modulator = (RandomModulator)filter.ModulatorManager.ManagerData.Items[0];
        target.SetModulatorCommand.Execute(new ModulatorOutputSelection(modulator, modulator.Outputs[0]));
        TestServiceProviderFactory.Pump();
        return modulator;
    }

    private static IReadOnlyList<KindCount> CountsOf(ExpanderIndented section) => SectionBadges.GetState(section)!.ShownKindCounts;

    [AvaloniaFact]
    public void Closed_SectionNeverOpened_HoldsItsEditors()
    {
        var filter = NewKaleidoscope();
        var section = ClosedCounting(filter);
        Show(section);

        Assert.False(section.IsExpanded);
        Assert.Contains(section.GetLogicalDescendants().OfType<DragValueModulatable>(), editor => editor.DataContext == filter.Iterations);
    }

    [AvaloniaFact]
    public void Count_TwoModulatedValues_ShowsTwo()
    {
        var filter = NewKaleidoscope();
        var section = ClosedCounting(filter);
        Show(section);

        Bind(filter, filter.Iterations);
        Bind(filter, filter.Rotation);

        Assert.Equal([new KindCount(TreeCategory.Modulator, 2)], CountsOf(section));
        Assert.Equal("2", BadgesOf(section).GetVisualDescendants().OfType<TextOutlined>().Single().Text);
    }

    [AvaloniaFact]
    public void Count_NoModulatedValue_ShowsNoBadge()
    {
        var section = ClosedCounting(NewKaleidoscope());
        Show(section);

        Assert.Empty(CountsOf(section));
        Assert.DoesNotContain(BadgesOf(section).GetVisualDescendants().OfType<AppIcon>(), icon => icon.IsEffectivelyVisible);
    }

    [AvaloniaFact]
    public void Count_AVector2WithOneModulatedPart_ShowsOne()
    {
        var filter = NewKaleidoscope();
        var section = ClosedCounting(filter);
        Show(section);

        Bind(filter, filter.CellOffset.X);

        Assert.Equal([new KindCount(TreeCategory.Modulator, 1)], CountsOf(section));
    }

    private static ExpanderIndented ClosedVector(ModulatableVector4 vector)
    {
        var section = new ExpanderIndented { Header = "Vector", IsExpanded = false, Content = new VectorModulatable { DataContext = vector } };
        SectionBadges.SetCountsModulated(section, true);
        return section;
    }

    [AvaloniaFact]
    public void Count_AVectorInASectionNeverOpened_CountsTheModulatedPart()
    {
        var filter = NewKaleidoscope();
        Bind(filter, filter.MapFactors.Y);
        var section = ClosedVector(filter.MapFactors);

        Show(section);

        Assert.Empty(section.GetLogicalDescendants().OfType<DragValueModulatable>());
        Assert.Equal([new KindCount(TreeCategory.Modulator, 1)], CountsOf(section));
    }

    [AvaloniaFact]
    public void Count_AVectorInAnOpenedSection_CountsThePartOnce()
    {
        var filter = NewKaleidoscope();
        Bind(filter, filter.MapFactors.Y);
        var section = ClosedVector(filter.MapFactors);
        Show(section);

        section.IsExpanded = true;
        TestServiceProviderFactory.Pump();
        Assert.Equal(4, section.GetLogicalDescendants().OfType<DragValueModulatable>().Count());

        section.IsExpanded = false;
        TestServiceProviderFactory.Pump();
        Assert.Equal([new KindCount(TreeCategory.Modulator, 1)], CountsOf(section));
    }

    [AvaloniaFact]
    public void Count_AModulatorAddedToAnotherPartAfterTheScan_CountsTwo()
    {
        var filter = NewKaleidoscope();
        Bind(filter, filter.MapFactors.Y);
        var section = ClosedVector(filter.MapFactors);
        Show(section);

        Bind(filter, filter.MapFactors.Z);

        Assert.Equal([new KindCount(TreeCategory.Modulator, 2)], CountsOf(section));
    }

    [AvaloniaFact]
    public void Count_TheVectorEditorShowsAnotherVector_CountsThePartsOfThatVector()
    {
        var filter = NewKaleidoscope();
        Bind(filter, filter.MapFactors.Y);
        Bind(filter, filter.CellScale.X);
        Bind(filter, filter.CellScale.Y);
        var section = ClosedVector(filter.MapFactors);
        Show(section);
        Assert.Equal([new KindCount(TreeCategory.Modulator, 1)], CountsOf(section));

        ((VectorModulatable)section.Content!).DataContext = filter.CellScale;
        TestServiceProviderFactory.Pump();

        Assert.Equal([new KindCount(TreeCategory.Modulator, 2)], CountsOf(section));
    }

    [AvaloniaFact]
    public void Count_OtherFilterSelected_CountsTheNewValues()
    {
        var first = NewKaleidoscope();
        var second = NewKaleidoscope();
        Bind(first, first.Iterations);
        Bind(second, second.Iterations);
        Bind(second, second.Zoom);
        var section = ClosedCounting(first);
        Show(section);
        Assert.Equal([new KindCount(TreeCategory.Modulator, 1)], CountsOf(section));

        section.DataContext = second;
        TestServiceProviderFactory.Pump();

        Assert.Equal([new KindCount(TreeCategory.Modulator, 2)], CountsOf(section));
    }

    [AvaloniaFact]
    public void Count_SectionRemoved_KeepsNoSubscription()
    {
        var value = new CountedBindable();
        var section = new ExpanderIndented { Header = "Values", IsExpanded = false, Content = new EditorCounted { DataContext = value } };
        SectionBadges.SetCountsModulated(section, true);
        var stack = Show(section);
        Assert.Equal(1, value.Subscriptions);

        stack.Children.Remove(section);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(0, value.Subscriptions);

        stack.Children.Add(section);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(1, value.Subscriptions);
    }

    [AvaloniaFact]
    public void Count_ModulatorRemoved_RemovesTheBadge()
    {
        var filter = NewKaleidoscope();
        var section = ClosedCounting(filter);
        Show(section);
        var modulator = Bind(filter, filter.Iterations);

        filter.ModulatorManager.RemoveItem(modulator);
        TestServiceProviderFactory.Pump();

        Assert.Empty(CountsOf(section));
    }

    [AvaloniaFact]
    public void Count_FilterAndModulatorBadges_ShowTogether()
    {
        var filter = NewKaleidoscope();
        var section = ClosedCounting(filter);
        SectionBadges.SetCategory(section, TreeCategory.Filter);
        SectionBadges.SetItems(section, new ObservableCollection<string> { "a", "b", "c" });
        Show(section);

        Bind(filter, filter.Iterations);

        var counts = CountsOf(section);
        Assert.Equal(2, counts.Count);
        Assert.Contains(new KindCount(TreeCategory.Filter, 3), counts);
        Assert.Contains(new KindCount(TreeCategory.Modulator, 1), counts);
    }

    private Card ShowClosedCard(KaleidoscopeFilter filter)
    {
        var card = new Card { Title = "Kaleidoscope", IsExpanded = false, DataContext = filter, Content = new KaleidoscopeView() };
        SectionBadges.SetCountsModulated(card, true);
        windows.Add(new Window { Content = new StackPanel { Children = { card } }, Width = 400, Height = 400 }).Show();
        Dispatcher.UIThread.RunJobs();
        return card;
    }

    private static BadgesKindCount CardBadgesOf(Card card) =>
        Assert.IsType<BadgesKindCount>(card.Suffix);

    [AvaloniaFact]
    public void Count_CardWithAModulatedValueInASection_ShowsOne()
    {
        var filter = NewKaleidoscope();
        var card = ShowClosedCard(filter);

        Bind(filter, filter.Iterations);

        Assert.Equal([new KindCount(TreeCategory.Modulator, 1)], SectionBadges.GetState(card)!.ShownKindCounts);
        Assert.True(CardBadgesOf(card).IsEffectivelyVisible);
        Assert.Equal("1", CardBadgesOf(card).GetVisualDescendants().OfType<TextOutlined>().Single().Text);
    }

    [AvaloniaFact]
    public void Count_CardOpen_HidesTheBadge()
    {
        var filter = NewKaleidoscope();
        var card = ShowClosedCard(filter);
        Bind(filter, filter.Iterations);

        card.IsExpanded = true;
        Dispatcher.UIThread.RunJobs();

        Assert.True(SectionBadges.GetState(card)!.IsOpen);
        Assert.False(CardBadgesOf(card).IsEffectivelyVisible);
    }

    [AvaloniaFact]
    public void Count_CardModulatorRemoved_RemovesTheBadge()
    {
        var filter = NewKaleidoscope();
        var card = ShowClosedCard(filter);
        var modulator = Bind(filter, filter.Iterations);

        filter.ModulatorManager.RemoveItem(modulator);
        TestServiceProviderFactory.Pump();

        Assert.Empty(SectionBadges.GetState(card)!.ShownKindCounts);
        Assert.False(CardBadgesOf(card).IsEffectivelyVisible);
    }

    // The filter list of a composition with one Kaleidoscope card, as the inspector shows it.
    private Card ShowFilterCard()
    {
        var composition = (Composition)provider.GetRequiredService<ControlFactory>().Create(typeof(Composition));
        composition.TextureModifierManager.AddItem(typeof(KaleidoscopeFilter));
        var filter = (KaleidoscopeFilter)composition.TextureModifierManager.ManagerData.Items.Single();
        var view = new ListCardModifier { DataContext = composition.TextureModifierManager, Caption = "Add Filter" };
        windows.Add(new Window { Content = view, Width = 400, Height = 1200 }).Show();
        Dispatcher.UIThread.RunJobs();
        return view.GetVisualDescendants().OfType<Card>().Single(candidate => candidate.DataContext == filter);
    }

    private static ExpanderIndented SectionOf(Control body, string header) =>
        body.GetVisualDescendants().OfType<ExpanderIndented>().Single(section => Equals(section.Header, header));

    [AvaloniaFact]
    public void Style_ModulatedIterationsInTheFilterCard_ShowsTheModulatorOnFoldsAndOnTheCardUntilTheModulatorGoes()
    {
        var card = ShowFilterCard();
        var filter = (KaleidoscopeFilter)card.DataContext!;
        var folds = SectionOf(card, "Folds");
        var modulator = Bind(filter, filter.Iterations);

        folds.IsExpanded = false;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal([new KindCount(TreeCategory.Modulator, 1)], CountsOf(folds));
        Assert.True(BadgesOf(folds).IsEffectivelyVisible);

        card.IsExpanded = false;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal([new KindCount(TreeCategory.Modulator, 1)], SectionBadges.GetState(card)!.ShownKindCounts);
        Assert.True(SectionBadges.GetState(card)!.ShowsBadges);

        filter.ModulatorManager.RemoveItem(modulator);
        TestServiceProviderFactory.Pump();
        Assert.False(SectionBadges.GetState(card)!.ShowsBadges);

        card.IsExpanded = true;
        Dispatcher.UIThread.RunJobs();
        Assert.Empty(CountsOf(SectionOf(card, "Folds")));
    }

    public static TheoryData<string> Hosts => ["section", "card"];

    // The name and the toggles of a closed host with no modulatable value, with its badges and without them.
    [AvaloniaTheory]
    [MemberData(nameof(Hosts))]
    public void Style_HostWithNoModulatableValue_ShowsNoBadgeAndKeepsTheNameAndTheTogglesInPlace(string kind)
    {
        var toggles = new Button { Content = "T" };
        Control host = new Card { Title = "Values", IsExpanded = false, Content = new Border(), Toggles = toggles };
        if (kind == "section")
            host = new ExpanderIndented { Header = "Values", IsExpanded = false, Content = new Border(), Toggles = toggles };
        var window = windows.Add(new Window { Content = new StackPanel { Children = { host } }, Width = 400, Height = 400 });
        window.Show();
        window.Settle();
        var name = host.GetVisualDescendants().OfType<TextBlockHighlighted>().Single();
        Point PlaceOf(Control part) => part.TranslatePoint(new Point(0, 0), window)!.Value;
        var nameWithBadges = PlaceOf(name);
        var togglesWithBadges = PlaceOf(toggles);

        Assert.True(SectionBadges.GetCountsModulated(host));
        Assert.False(host.GetVisualDescendants().OfType<BadgesKindCount>().Single().IsVisible);

        if (host is Card card)
            card.Suffix = null;
        else
            ((ExpanderIndented)host).Suffix = null;
        window.Settle();

        Assert.Equal(nameWithBadges, PlaceOf(name));
        Assert.Equal(togglesWithBadges, PlaceOf(toggles));
    }

    [AvaloniaFact]
    public void Count_NothingChanges_ScansNoMore()
    {
        var value = new CountedBindable();
        var section = new ExpanderIndented { Header = "Values", IsExpanded = false, Content = new EditorCounted { DataContext = value } };
        var window = windows.Add(new Window { Content = new StackPanel { Children = { section } }, Width = 400, Height = 400 });
        window.Show();
        window.Settle();
        var scans = value.Adds;

        for (var frame = 0; frame < 5; frame++)
        {
            section.InvalidateMeasure();
            window.Settle();
        }

        Assert.Equal(scans, value.Adds);
    }

    // An editor with no bindings of its own, so only the section follows its value.
    private sealed class EditorCounted : UserControlModulatable
    {
    }

    // A value that counts the handlers of PropertyChanged.
    private sealed class CountedBindable : IModulatorBindable, INotifyPropertyChanged
    {
        public int Subscriptions { get; private set; }

        // Each scan of a section adds one handler.
        public int Adds { get; private set; }

        public event PropertyChangedEventHandler? PropertyChanged
        {
            add
            {
                Subscriptions++;
                Adds++;
            }
            remove => Subscriptions--;
        }

        public Guid? ModulatorID => null;
        public string BoundOutputName => string.Empty;
        public IModulator BoundModulator => null!;
        public bool IsModulated => false;
        public ICommand SetModulatorCommand => null!;
        public Func<Guid, IModulator> ModulatorLookup { get; set; } = _ => null!;

        public bool CanBind(IModulatorOutput output) => false;
    }

    // A list that counts the handlers of CollectionChanged.
    private sealed class CountedItems : Collection<string>, INotifyCollectionChanged
    {
        public int Subscriptions { get; private set; }

        public event NotifyCollectionChangedEventHandler? CollectionChanged
        {
            add => Subscriptions++;
            remove => Subscriptions--;
        }
    }
}
