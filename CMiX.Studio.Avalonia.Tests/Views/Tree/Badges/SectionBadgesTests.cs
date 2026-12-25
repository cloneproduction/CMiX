// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Logging;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Compositing;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Texturing.Sources;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Badges;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.Studio.Avalonia.Views.Compositing;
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

// A closed section or card shows the badges of the tree: the icon of the kind with the number of items.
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

    private static RandomModulator Bind(KaleidoscopeFilter filter, IModulatorBindable target)
    {
        if (filter.ModulatorManager.ManagerData.Items.Count == 0)
            filter.ModulatorManager.AddItem(typeof(RandomModulator));

        var modulator = (RandomModulator)filter.ModulatorManager.ManagerData.Items[0];
        target.SetModulatorCommand.Execute(new ModulatorOutputSelection(modulator, modulator.Outputs[0]));
        TestServiceProviderFactory.Pump();
        return modulator;
    }

    private static IReadOnlyList<KindCount> CountsOf(Control host) => SectionBadges.GetState(host)!.ShownKindCounts;

    private Card ShowClosedCard(KaleidoscopeFilter filter)
    {
        var card = new Card { Title = "Kaleidoscope", IsExpanded = false, DataContext = filter, Content = new KaleidoscopeView() };
        windows.Add(new Window { Content = new StackPanel { Children = { card } }, Width = 400, Height = 400 }).Show();
        Dispatcher.UIThread.RunJobs();
        return card;
    }

    private static BadgesKindCount CardBadgesOf(Card card) =>
        Assert.IsType<BadgesKindCount>(card.Suffix);

    [AvaloniaFact]
    public void Count_CardWithOneModulatorOnTwoValues_ShowsTheBadgeWithOne()
    {
        var filter = NewKaleidoscope();
        var card = ShowClosedCard(filter);

        Bind(filter, filter.Iterations);
        Bind(filter, filter.Rotation);

        Assert.Equal([new KindCount(TreeCategory.Modulator, 1)], CountsOf(card));
        Assert.True(CardBadgesOf(card).IsEffectivelyVisible);
        Assert.Equal("1", CardBadgesOf(card).GetVisualDescendants().OfType<TextOutlined>().Single().Text);
    }

    [AvaloniaFact]
    public void Count_CardWithNoModulator_ShowsNoBadge()
    {
        var card = ShowClosedCard(NewKaleidoscope());

        Assert.Empty(CountsOf(card));
        Assert.False(CardBadgesOf(card).IsEffectivelyVisible);
    }

    [AvaloniaFact]
    public void Count_CardShowsAnotherFilter_CountsTheModulatorsOfThatFilter()
    {
        var first = NewKaleidoscope();
        var second = NewKaleidoscope();
        first.ModulatorManager.AddItem(typeof(RandomModulator));
        second.ModulatorManager.AddItem(typeof(RandomModulator));
        second.ModulatorManager.AddItem(typeof(RandomModulator));
        var card = ShowClosedCard(first);
        Assert.Equal([new KindCount(TreeCategory.Modulator, 1)], CountsOf(card));

        card.DataContext = second;
        TestServiceProviderFactory.Pump();
        Assert.Equal([new KindCount(TreeCategory.Modulator, 2)], CountsOf(card));

        first.ModulatorManager.AddItem(typeof(RandomModulator));
        TestServiceProviderFactory.Pump();
        Assert.Equal([new KindCount(TreeCategory.Modulator, 2)], CountsOf(card));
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
    public void Style_ModulatedIterationsInTheFilterCard_ShowsTheModulatorOnTheCardAndNotOnFolds()
    {
        var card = ShowFilterCard();
        var filter = (KaleidoscopeFilter)card.DataContext!;
        var folds = SectionOf(card, "Folds");
        var modulator = Bind(filter, filter.Iterations);

        folds.IsExpanded = false;
        Dispatcher.UIThread.RunJobs();
        Assert.True(filter.Iterations.IsModulated);
        Assert.Null(SectionBadges.GetState(folds));
        Assert.Empty(folds.GetVisualDescendants().OfType<BadgesKindCount>());

        card.IsExpanded = false;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal([new KindCount(TreeCategory.Modulator, 1)], CountsOf(card));
        Assert.True(SectionBadges.GetState(card)!.ShowsBadges);

        filter.ModulatorManager.RemoveItem(modulator);
        TestServiceProviderFactory.Pump();
        Assert.False(SectionBadges.GetState(card)!.ShowsBadges);
    }

    [AvaloniaFact]
    public void Items_TheFiltersOfATextureWithAFilterThatHoldsModulators_CountTheFilterOnly()
    {
        var source = (BubbleNoise)provider.GetRequiredService<ControlFactory>().Create(typeof(BubbleNoise));
        source.TextureModifierManager.AddItem(typeof(KaleidoscopeFilter));
        var filter = (KaleidoscopeFilter)source.TextureModifierManager.ManagerData.Items.Single();
        Bind(filter, filter.Iterations);
        source.ModulatorManager.AddItem(typeof(RandomModulator));
        source.TextureModifierManager.IsExpanded = true;
        var view = new CMiX.Studio.Avalonia.Views.Texture { DataContext = source };
        windows.Add(new Window { Content = view, Width = 400, Height = 1200 }).Show();
        Dispatcher.UIThread.RunJobs();

        var section = SectionOf(view, "Filter");
        section.IsExpanded = false;
        TestServiceProviderFactory.Pump();

        Assert.Equal([new KindCount(TreeCategory.Filter, 1)], CountsOf(section));
        Assert.True(BadgesOf(section).IsEffectivelyVisible);
    }

    [AvaloniaFact]
    public void Items_TheFiltersOfATextureNeverOpened_CountTheFilter()
    {
        var source = (BubbleNoise)provider.GetRequiredService<ControlFactory>().Create(typeof(BubbleNoise));
        source.TextureModifierManager.AddItem(typeof(KaleidoscopeFilter));
        source.TextureModifierManager.IsExpanded = false;
        var view = new CMiX.Studio.Avalonia.Views.Texture { DataContext = source };
        windows.Add(new Window { Content = view, Width = 400, Height = 1200 }).Show();
        TestServiceProviderFactory.Pump();

        var section = SectionOf(view, "Filter");

        Assert.False(section.IsExpanded);
        Assert.Equal([new KindCount(TreeCategory.Filter, 1)], CountsOf(section));
        Assert.True(BadgesOf(section).IsEffectivelyVisible);

        source.TextureModifierManager.AddItem(typeof(KaleidoscopeFilter));
        TestServiceProviderFactory.Pump();

        Assert.Equal([new KindCount(TreeCategory.Filter, 2)], CountsOf(section));
    }

    [AvaloniaFact]
    public void Style_CardsOfItemsWithNoModulatorList_ShowNoBadgeAndGiveNoBindingError()
    {
        var composition = (Composition)provider.GetRequiredService<ControlFactory>().Create(typeof(Composition));
        composition.LayerManager.AddItem(typeof(Layer));
        var filter = NewKaleidoscope();
        filter.ModulatorManager.AddItem(typeof(RandomModulator));
        var layers = new ListCardComposable { ItemType = typeof(Layer), DataContext = composition.LayerManager };
        var modulators = new ListModulators { DataContext = filter };
        var originalSink = Logger.Sink;
        var sink = new RecordingLogSink(originalSink);
        Logger.Sink = sink;
        try
        {
            windows.Add(new Window { Content = new StackPanel { Children = { layers, modulators } }, Width = 400, Height = 1200 }).Show();
            TestServiceProviderFactory.Pump();
        }
        finally
        {
            Logger.Sink = originalSink;
        }

        var cards = new Control[] { layers, modulators }.SelectMany(list => list.GetVisualDescendants().OfType<Card>()).ToList();
        Assert.Equal(2, cards.Count);
        Assert.All(cards, card => Assert.Empty(SectionBadges.GetState(card)!.KindCounts));
        Assert.DoesNotContain(sink.Entries, entry => entry.Area == LogArea.Binding && entry.FlattenedText.Contains("ModulatorManager"));
    }

    public static TheoryData<string> Hosts => ["section", "card"];

    // The name and the toggles of a closed host with no item, with its badges and without them.
    [AvaloniaTheory]
    [MemberData(nameof(Hosts))]
    public void Items_HostWithNoItem_ShowsNoBadgeAndKeepsTheNameAndTheTogglesInPlace(string kind)
    {
        var toggles = new Button { Content = "T" };
        Control host = new Card { Title = "Values", IsExpanded = false, Content = new Border(), Toggles = toggles };
        if (kind == "section")
            host = new ExpanderIndented { Header = "Values", IsExpanded = false, Content = new Border(), Toggles = toggles };
        SectionBadges.SetItems(host, new ObservableCollection<string>());
        var window = windows.Add(new Window { Content = new StackPanel { Children = { host } }, Width = 400, Height = 400 });
        window.Show();
        window.Settle();
        var name = host.GetVisualDescendants().OfType<TextBlockHighlighted>().Single();
        Point PlaceOf(Control part) => part.TranslatePoint(new Point(0, 0), window)!.Value;
        var nameWithBadges = PlaceOf(name);
        var togglesWithBadges = PlaceOf(toggles);

        Assert.False(host.GetVisualDescendants().OfType<BadgesKindCount>().Single().IsVisible);

        if (host is Card card)
            card.Suffix = null;
        else
            ((ExpanderIndented)host).Suffix = null;
        window.Settle();

        Assert.Equal(nameWithBadges, PlaceOf(name));
        Assert.Equal(togglesWithBadges, PlaceOf(toggles));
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
