// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.VisualTree;
using CMiX.Core.Entities;
using CMiX.Core.Factories;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Texturing;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using CMiX.Foundation;
using CMiX.Core.Prefabs.Managers;
using CMiX.Foundation.Networking.Sync.Peers;
using CMiX.Foundation.Networking.Sync.Store;
using CMiX.Studio.Avalonia.Shell.Networking;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Shell.Windows;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views;
using CMiX.Studio.Avalonia.Views.Shell.Areas;
using CMiX.Studio.Avalonia.Views.Shell.Networking;
using CMiX.UI.Panels;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Entity = CMiX.Core.Entities.Entity;
using Blur = CMiX.Core.Texturing.Filters.Blur;
using CheckerBoard = CMiX.Core.Texturing.Sources.CheckerBoard;

namespace CMiX.Studio.Avalonia.Tests;

// The gaps that the eye sees: 4 between two rows, 8 around a group, 2 between two sections and 8 to the border below the last part.
// The items are measured in the real inspector, with every section closed as it starts, then open. It has the real colors, so an edge that the user does not see is no edge here.
// To open every view takes long, so TextShadowRuleTests checks the shadows of the same views here.
public class GapRuleTests : IDisposable
{
    // Higher than every list of cards here, so the body of every card is near the view.
    private const double HeightForEveryBody = 20000;

    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    // The gaps that are not a mistake, each with its reason.
    private static readonly Dictionary<string, string> AllowedInViews = new()
    {
        ["SettingsSyncConnection: TextBox, then Button: 48"] = "The place of the error text, so the buttons do not move when it appears.",
        ["PanelStartPage: ContentIconLead, then \"Welcome\": 3168"] = "The free picture between the text at its top and the text at its bottom, as in the mockup of the start page.",
        ["PanelStartPicture: ContentIconLead, then \"Welcome\": 5808"] = "The same picture, measured alone.",
    };

    private static readonly Dictionary<string, string> AllowedInPreferences = new()
    {
        ["Sync: TextBox, then Button: 48"] = "The place of the error text, as in SettingsSyncConnection.",
    };

    private static List<Type> KindsOf<T>() => typeof(ControlFactory).Assembly.GetTypes()
        .Where(type => type is { IsClass: true, IsAbstract: false, ContainsGenericParameters: false } && typeof(T).IsAssignableFrom(type))
        .ToList();

    private static readonly List<Type> ItemTypes = KindsOf<IControl>();

    private static readonly List<Type> Views = typeof(ViewsAssemblyMarker).Assembly.GetTypes()
        .Where(type => type is { IsAbstract: false, IsPublic: true, ContainsGenericParameters: false } && typeof(ContentControl).IsAssignableFrom(type))
        .Where(type => !typeof(Window).IsAssignableFrom(type) && type.GetConstructor(Type.EmptyTypes) is not null)
        .ToList();

    private static Type? ItemTypeOf(Type view) =>
        ItemTypes.FirstOrDefault(item => view.Name == item.Name || view.Name == "Panel" + item.Name);

    private static void AssertOnly(Dictionary<string, string> allowed, List<string> found)
    {
        var mistakes = found.Except(allowed.Keys).ToList();
        var gone = allowed.Keys.Except(found).ToList();

        Assert.True(mistakes.Count == 0, "These gaps are not 4 between two rows, 8 around a group, 2 between two sections or 8 to the border. Use StackPanelSections:"
            + Environment.NewLine + string.Join(Environment.NewLine, mistakes));
        Assert.True(gone.Count == 0, "These entries of the allowed gaps are gone. Remove them:" + Environment.NewLine + string.Join(Environment.NewLine, gone));
    }

    private static List<string> MistakesClosedAndOpen(string name, Control view, int cards)
    {
        var closed = DrawnGaps.MistakesIn(view);
        DrawnGaps.OpenEverySection(view);
        TextShadowRuleTests.AssertShadows(name, view);
        CardPlaces.AssertEveryOneIsInTheWindow(view, cards);
        return closed.Union(DrawnGaps.MistakesIn(view)).Select(mistake => $"{name}: {mistake}").ToList();
    }

    // A view of the Shell holds the bodies itself, so nothing around it gives a padding. Each other view is the content of a body.
    private static PanelSectionBody BodyFor(Control view)
    {
        var body = new PanelSectionBody { StartsSurface = true, Content = view };
        if (view.GetType().Namespace!.StartsWith("CMiX.Studio.Avalonia.Views.Shell", StringComparison.Ordinal))
            body.Padding = default;
        return body;
    }

    private List<string> MistakesInAView(Type type, object? data)
    {
        var view = (Control)Activator.CreateInstance(type)!;
        if (data is not null)
            view.DataContext = data;
        var behind = new Border { Background = (IBrush)Application.Current!.FindResource("SurfacePanelBrush")!, Child = BodyFor(view) };
        var window = windows.Add(new Window { Content = behind, Width = 440, Height = 6000 });
        window.Show();
        TestServiceProviderFactory.Pump();
        var mistakes = MistakesClosedAndOpen(type.Name, window, CardPlaces.CountFor(data));
        TestWindows.Close(window);
        return mistakes;
    }

    private static IEnumerable<TreeNode> WithChildren(TreeNode node) => node.Children.SelectMany(WithChildren).Prepend(node);

    private static List<object> ItemsIn(PanelInspectorScreen screen) =>
        WithChildren(screen.CompositionNode).Select(node => node.Item).OfType<object>().Distinct().ToList();

    private static List<string> MistakesInTheInspector(PanelInspectorScreen screen, IReadOnlyList<object> items)
    {
        screen.Window.Height = HeightForEveryBody;
        TestServiceProviderFactory.Pump();
        var found = new List<string>();
        foreach (var item in items)
        {
            screen.Select(WithChildren(screen.CompositionNode).First(node => ReferenceEquals(node.Item, item)));
            found.AddRange(MistakesClosedAndOpen(item.GetType().Name, screen.Editor, CardPlaces.CountFor(item)));
        }
        Assert.NotEmpty(items);
        return found.Distinct().ToList();
    }

    private static void AddAll<T>(PrefabManager manager)
    {
        foreach (var kind in KindsOf<T>())
            manager.Edits.AddItem(kind);
    }

    private static void FillTheTextureSlots(ITexturable entity)
    {
        var managers = new List<PrefabManager> { entity.Texture.DiffuseTexture.TextureManager, entity.Texture.MaskTexture.TextureManager };
        if (entity is Entity { Mesh: { } mesh })
            managers.AddRange([mesh.ExplodeTriangleTextureManager, mesh.DisplacementTextureManager]);
        foreach (var manager in managers)
        {
            manager.Edits.AddItem(typeof(CheckerBoard));
            manager.SelectedItem = manager.ManagerData.Items[0];
        }
    }

    // A filter and a texture are measured in the inspector.
    [AvaloniaFact]
    public void Show_EveryView_HasTheGapsOfTheRule()
    {
        var provider = TestServiceProviderFactory.Create();
        var factory = provider.GetRequiredService<ControlFactory>();

        object? DataOf(Type view)
        {
            if (ItemTypeOf(view) is { } item)
                return factory.Create(item);
            if (view == typeof(PanelNetwork) || view == typeof(ToolbarNetwork) || view == typeof(ButtonSyncStatus))
                return NetworkWithAFullList(provider);
            if (view.Namespace == typeof(SettingsSyncStatus).Namespace)
                return provider.GetRequiredService<SyncSetup>();
            if (view == typeof(TabSettings))
                return provider.GetRequiredService<Main>();

            return null;
        }

        static bool IsInTheInspector(Type view) =>
            view == typeof(CMiX.Studio.Avalonia.Views.Texture)
            || ItemTypeOf(view) is { } item && (typeof(ITextureFilter).IsAssignableFrom(item) || typeof(ITextureSource).IsAssignableFrom(item));

        AssertOnly(AllowedInViews, Views.Where(view => !IsInTheInspector(view)).SelectMany(view => MistakesInAView(view, DataOf(view))).ToList());
    }

    private static NetworkStatus NetworkWithAFullList(IServiceProvider provider)
    {
        var status = provider.GetRequiredService<NetworkStatus>();
        status.AddReading(new PeersListedEventArgs(PanelNetworkScreen.Engines(20), StreamPosition.Zero));
        return status;
    }

    // Each card is measured alone, because a page has parts side by side.
    private static List<string> MistakesInThePage(PreferencesPage page, Window window)
    {
        var cards = window.GetVisualDescendants().OfType<ExpanderIndented>()
            .Where(section => section.IsEffectivelyVisible && section.FindAncestorOfType<ExpanderIndented>() is null);
        return cards.SelectMany(DrawnGaps.MistakesIn).Union(DrawnGaps.CutSectionsIn(window)).Select(mistake => $"{page}: {mistake}").ToList();
    }

    [AvaloniaFact]
    public void OpenPage_EveryPageOfThePreferences_HasTheGapsOfTheRule()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();
        var found = new List<string>();
        foreach (var page in Enum.GetValues<PreferencesPage>())
        {
            viewModel.MainMenu.Preferences.OpenPageCommand.Execute(page);
            TestServiceProviderFactory.Pump();
            var preferences = TestWindows.PreferencesOf(window)!;
            DrawnGaps.OpenEverySection(preferences);
            TextShadowRuleTests.AssertShadows($"{page}", preferences);
            found.AddRange(MistakesInThePage(page, preferences));
        }

        AssertOnly(AllowedInPreferences, found.Distinct().ToList());
    }

    [AvaloniaFact]
    public void Select_EveryFilter_HasTheGapsOfTheRule()
    {
        var screen = PanelInspectorScreen.Show(windows);
        AddAll<ITextureFilter>(screen.Layer.TextureModifierManager);

        AssertOnly([], MistakesInTheInspector(screen, screen.Layer.TextureModifierManager.ManagerData.Items));
    }

    [AvaloniaFact]
    public void Select_EveryTexture_HasTheGapsOfTheRule()
    {
        var screen = PanelInspectorScreen.Show(windows);
        var manager = screen.Layer.ModelEntityManager.ManagerData.Items.OfType<Entity>().First().Texture.DiffuseTexture.TextureManager;
        AddAll<ITextureSource>(manager);

        AssertOnly([], MistakesInTheInspector(screen, manager.ManagerData.Items));
    }

    [AvaloniaFact]
    public void Select_EveryModulatorOfAFilter_HasTheGapsOfTheRule()
    {
        var screen = PanelInspectorScreen.Show(windows);
        screen.Layer.TextureModifierManager.Edits.AddItem(typeof(Blur));
        var blur = (Blur)screen.Layer.TextureModifierManager.ManagerData.Items[0];
        AddAll<IModulator>(blur.ModulatorManager);

        AssertOnly([], MistakesInTheInspector(screen, [blur]));
    }

    // The entity has every modifier. The two others show the empty and the filled slots.
    [AvaloniaFact]
    public void Select_EveryItemOfALayer_HasTheGapsOfTheRule()
    {
        var screen = PanelInspectorScreen.Show(windows);
        var empty = MistakesInTheInspector(screen, ItemsIn(screen));
        var entities = screen.Layer.ModelEntityManager.ManagerData.Items;
        foreach (var entity in entities.OfType<ITexturable>())
            FillTheTextureSlots(entity);
        foreach (var modifier in KindsOf<IModifier>().Where(kind => !typeof(ITextureFilter).IsAssignableFrom(kind)))
            entities.OfType<Entity>().First().ModifierManager.Edits.AddItem(modifier);

        AssertOnly([], empty.Union(MistakesInTheInspector(screen, ItemsIn(screen).Where(item => item is not ITextureSource).ToList())).ToList());
    }
}
