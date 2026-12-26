// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Compositing;
using CMiX.Core.Factories;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.Studio.Avalonia.Views.Compositing;
using CMiX.Studio.Avalonia.Views.Modulation;
using CMiX.Studio.Avalonia.Views.Shell.Menus;
using CMiX.UI.Controls.Toggles;
using CMiX.UI.Panels;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Compositing;

// The Modifiers section of a layer and of a composition act the same. Only a layer has a Filters section.
public class SectionsComposableTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private static ComposableBase Create(Type owner) =>
        (ComposableBase)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(owner);

    // The view of the owner, as the inspector shows it.
    private Control Show(ComposableBase owner)
    {
        Control view = owner is Layer
            ? new TabLayerPostFX { DataContext = owner }
            : new CMiX.Studio.Avalonia.Views.Composition { DataContext = owner };
        windows.Add(new Window { Content = view, Width = 500, Height = 1600 }).Show();
        Dispatcher.UIThread.RunJobs();
        return view;
    }

    private static SectionEntityModifiers Section(Control view, string header) =>
        view.GetVisualDescendants().OfType<SectionEntityModifiers>().Single(section => section.Header == header);

    private static ExpanderIndented ExpanderOf(SectionEntityModifiers section) =>
        section.GetVisualDescendants().OfType<ExpanderIndented>().First();

    [AvaloniaFact]
    public void Close_TheFiltersSection_WritesItToTheOwner()
    {
        var owner = Create(typeof(Layer));
        var expander = ExpanderOf(Section(Show(owner), "Filters"));
        Assert.True(expander.IsExpanded);

        expander.IsExpanded = false;
        Dispatcher.UIThread.RunJobs();

        Assert.False(owner.TextureModifierIsExpanded);
        Assert.True(owner.ModifierIsExpanded);
    }

    [AvaloniaTheory]
    [InlineData(typeof(Layer))]
    [InlineData(typeof(Composition))]
    public void Close_TheModifiersSection_WritesItToTheOwner(Type ownerType)
    {
        var owner = Create(ownerType);
        var expander = ExpanderOf(Section(Show(owner), "Modifiers"));
        Assert.True(expander.IsExpanded);

        expander.IsExpanded = false;
        Dispatcher.UIThread.RunJobs();

        Assert.False(owner.ModifierIsExpanded);
        Assert.True(owner.TextureModifierIsExpanded);
    }

    [AvaloniaFact]
    public void Show_ANewViewOfALayerWithAClosedFiltersSection_OpensItClosed()
    {
        var layer = Create(typeof(Layer));
        ExpanderOf(Section(Show(layer), "Filters")).IsExpanded = false;
        Dispatcher.UIThread.RunJobs();

        var view = Show(layer);

        Assert.False(ExpanderOf(Section(view, "Filters")).IsExpanded);
        Assert.True(ExpanderOf(Section(view, "Modifiers")).IsExpanded);
    }

    [AvaloniaTheory]
    [InlineData(typeof(Layer))]
    [InlineData(typeof(Composition))]
    public void Show_TheModifiersSection_GivesTheAddMenuTheTypeOfItsOwner(Type ownerType)
    {
        var section = Section(Show(Create(ownerType)), "Modifiers");

        var list = section.GetVisualDescendants().OfType<ListCardModifier>().Single();
        var addMenu = ((Panel)list.AddContent!).Children.OfType<PanelAddTypes>().Single();

        Assert.Equal(ownerType, addMenu.PanelOwner);
    }

    [AvaloniaFact]
    public void Show_TheFiltersSection_HasTheCategoryFilter()
    {
        var section = Section(Show(Create(typeof(Layer))), "Filters");

        Assert.Equal(TreeCategory.Filter, section.GetVisualDescendants().OfType<ListCardModifier>().Single().Category);
    }

    [AvaloniaFact]
    public void Show_TheViewOfAComposition_HasTheModifiersSectionAndNoFiltersSection()
    {
        var headers = Headers(Show(Create(typeof(Composition))));

        Assert.Equal(["Modifiers"], headers);
    }

    [AvaloniaFact]
    public void Show_TheViewOfALayer_HasTheFiltersAndTheModifiersSections()
    {
        var headers = Headers(Show(Create(typeof(Layer))));

        Assert.Equal(["Filters", "Modifiers"], headers);
    }

    private static List<string> Headers(Control view) =>
        view.GetVisualDescendants().OfType<SectionEntityModifiers>().Select(section => section.Header).ToList();
}
