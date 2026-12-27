// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using CMiX.Core.Compositing;
using CMiX.Core.Factories;
using CMiX.Core.Tempo;
using CMiX.Foundation;
using CMiX.Studio.Avalonia.Language;
using CMiX.Studio.Avalonia.Preview;
using CMiX.Studio.Avalonia.Shell.Areas;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Shell.Windows;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tempo;
using CMiX.Studio.Avalonia.Tree.Badges;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.Studio.Avalonia.Views;
using CMiX.Studio.Avalonia.Views.Assets.Mesh;
using CMiX.Studio.Avalonia.Views.Preview;
using CMiX.Studio.Avalonia.Views.Shell.Dialogs;
using CMiX.Studio.Avalonia.Views.Shell.Windows;
using CMiX.Studio.Avalonia.Views.Tempo;
using CMiX.Studio.Avalonia.Views.Tree;
using CMiX.Studio.Avalonia.Views.Tree.Badges;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Controls.Texts;
using CMiX.UI.KeyHints;
using CMiX.UI.Language;
using CMiX.UI.Popups.Frames;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Composition = CMiX.Core.Compositing.Composition;
using LinkClockState = CMiX.Studio.Avalonia.Views.LinkClockState;
using MidiClockState = CMiX.Studio.Avalonia.Views.MidiClockState;

namespace CMiX.Studio.Avalonia.Tests.Language;

// A language that writes Play as ⟦Play⟧. A shown text with no ⟦ ⟧ is a text that nobody translates, or a text that ShownTexts misses.
// The test reads the texts and the tooltips of the views, not the menus and the popups: they open on a press.
public class PseudoLanguageTests : IDisposable
{
    private const string ViewsFolder = "CMiX.Studio.Avalonia/Views/";
    private const string NoView = "no view";

    // The views below Views that still show an English text, and the steps of the plan that translate them.
    private static readonly (string Place, string Steps)[] NotYet =
    [
        ("Assets/", "2.6"),
        ("Compositing/", "2.6, 4.4"),
        ("Curves/", "2.6"),
        ("Entities/", "2.6"),
        ("Modulation/", "2.6, 4.4"),
        ("Prefabs/", "2.6, 4.4"),
        ("Presets/", "3.6"),
        ("Preview/", "3.5"),
        ("Rendering/", "2.6, 4.4"),
        ("Shell/Areas/", "2.5, 3.3, 3.6, 4.4"),
        ("Shell/Dialogs/DialogFrame", "2.5"),
        ("Shell/Logs/", "2.5, 3.4"),
        ("Shell/Menus/", "2.5"),
        ("Shell/Networking/BadgeSyncStatus", "2.5"),
        ("Shell/Networking/PanelSync", "2.5"),
        ("Shell/Networking/SettingsSync", "2.5"),
        ("Shell/Windows/MainWindow", "3.5"),
        ("Shell/Windows/WindowLog", "2.5"),
        ("Tempo/", "2.5, 3.5"),
        ("Text/", "2.6"),
        ("Texturing/", "2.4"),
        ("Tree/", "2.6, 4.4"),
    ];

    // The texts of the finished views that stay in English until a later step.
    private static readonly (string View, string Text, string Step)[] NotYetInFinishedViews =
    [
        // A tooltip that VideoPlayer.axaml gives to its Direction.
        ("ComboBoxEnumValue", "HAP only", "2.4"),
        ("Shell/Settings/SettingsAutoSave", "Windows Temp", "3.5"),
        ("Shell/Settings/SettingsShortcut", "None", "3.6"),
    ];

    // The views that the test does not open, and the reason.
    private static readonly (string View, string Reason)[] NotOpened =
    [
        ("Compositing/EntryComposable", "in the toolbar of the tree, which is always hidden"),
        ("Compositing/ListComposable", "in the toolbar of the tree, which is always hidden"),
        ("Compositing/ToolbarComposable", "in the toolbar of the tree, which is always hidden"),
        ("Tree/ToolbarProjectTree", "always hidden"),
        ("Shell/Dialogs/DialogMessage", "opens on a question to the user"),
        ("Shell/Menus/PanelAddTypes", "the content of a popup"),
        ("Texturing/Texture", "it only picks the view of a texture source, and the test opens each of them"),
    ];

    private readonly TestWindows windows = new();
    private readonly HashSet<(string View, string Text)> found = [];
    private readonly HashSet<string> opened = [];

    public void Dispose()
    {
        windows.Dispose();
        UiText.SetTable(Application.Current!, TextTable.English);
    }

    // The main window sets the words of its own language, so call this after it is there.
    private static void SpeakPseudo() =>
        UiText.SetTable(Application.Current!, new TextTable(ShownTexts.All()
            .Select(text => text.English)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(text => KeyValuePair.Create(text, $"⟦{TextTable.English.Of(text)}⟧"))));

    // The path of each view below Views, by the name of its class.
    private static readonly Lazy<Dictionary<string, string>> ViewPaths = new(() =>
        SourceTree.CSharpFiles()
            .Select(file => SourceTree.Relative(file).Replace('\\', '/'))
            .Where(file => file.StartsWith(ViewsFolder, StringComparison.Ordinal))
            .Select(file => file[ViewsFolder.Length..].Replace(".axaml.cs", "").Replace(".cs", ""))
            .ToDictionary(path => path[(path.LastIndexOf('/') + 1)..]));

    private static string? PathOf(Type type)
    {
        if (type.Assembly != typeof(ViewsAssemblyMarker).Assembly)
            return null;

        return ViewPaths.Value.GetValueOrDefault(type.Name);
    }

    // The nearest view around a part.
    private static string ViewOf(Visual part) =>
        part.GetSelfAndVisualAncestors().Select(ancestor => PathOf(ancestor.GetType())).FirstOrDefault(path => path is not null) ?? NoView;

    // Opens every section and every card, so the views inside them show.
    private static void OpenAll(Visual root)
    {
        for (var pass = 0; pass < 5; pass++)
        {
            var sections = root.GetVisualDescendants().OfType<Expander>().Where(section => !section.IsExpanded).ToList();
            var cards = root.GetVisualDescendants().OfType<Card>().Where(card => !card.IsExpanded).ToList();
            if (sections.Count + cards.Count == 0)
                return;

            foreach (var section in sections)
                section.IsExpanded = true;
            foreach (var card in cards)
                card.IsExpanded = true;
            TestServiceProviderFactory.Pump();
        }
    }

    private void Read(Visual root)
    {
        TestServiceProviderFactory.Pump();
        OpenAll(root);
        foreach (var control in root.GetSelfAndVisualDescendants().OfType<Control>().Where(control => control.IsEffectivelyVisible))
        {
            // A view can have a base class with a XAML file of its own, as PanelFilter.
            for (var type = control.GetType(); type is not null; type = type.BaseType)
            {
                if (PathOf(type) is { } path)
                    opened.Add(path);
            }

            if (control is TextBlock block)
                Read(control, block.Inlines?.Text ?? block.Text);

            foreach (var line in LinesOf(ToolTip.GetTip(control)))
                Read(control, line);
        }
    }

    private static string?[] LinesOf(object? tip) => tip switch
    {
        null or Control => [],
        TipContent content => [content.Title, content.Description, content.Reason],
        _ => [tip.ToString()],
    };

    private void Read(Control control, string? text)
    {
        if (text is null || !text.Any(char.IsLetter) || text.Contains('⟦') || StaysInEnglish(control, text))
            return;

        found.Add((ViewOf(control), text));
    }

    private static bool StaysInEnglish(Control control, string text)
    {
        if (NamesInEnglish.Contains(text) || LanguageChoice.All.Any(choice => choice.Name == text))
            return true;

        var showsKeys = control.FindAncestorOfType<TextBoxKeyGesture>() is not null || control.FindAncestorOfType<KeyHintStrip>() is not null;
        return showsKeys && NamesInEnglish.IsGesture(text);
    }

    private void Show(Control view, object? item)
    {
        view.DataContext = item;
        var window = new Window { Content = view, Width = 600, Height = 900 };
        window.Show();
        Read(window);
        TestWindows.Close(window);
    }

    // The views that have the name of a type of the Core, each with a new item of the type.
    private void ShowTheViewsOfTheCore(IServiceProvider provider)
    {
        var factory = provider.GetRequiredService<ControlFactory>();
        var types = typeof(ControlFactory).Assembly.GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false, ContainsGenericParameters: false } && typeof(IControl).IsAssignableFrom(type))
            // The Texture view shows one texture source, and the Texture model holds two selectors.
            .Where(type => type != typeof(CMiX.Core.Texturing.Texture));
        foreach (var type in types)
        {
            var viewType = typeof(ViewsAssemblyMarker).Assembly.GetType($"CMiX.Studio.Avalonia.Views.{type.Name}");
            if (viewType?.GetConstructor(Type.EmptyTypes) is null || !typeof(Control).IsAssignableFrom(viewType))
                continue;

            object item = type == typeof(MasterBeat) ? provider.GetRequiredService<MasterBeat>() : factory.Create(type);
            Show((Control)Activator.CreateInstance(viewType)!, item);
        }
    }

    // The views of a part of an item. They do not have the name of a type of the Core.
    private void ShowTheViewsOfAPart(IServiceProvider provider)
    {
        var factory = provider.GetRequiredService<ControlFactory>();
        Control[] shapes =
        [
            new SettingsMeshBox(), new SettingsMeshCone(), new SettingsMeshCylinder(), new SettingsMeshFile(),
            new SettingsMeshPlane(), new SettingsMeshSphere(), new SettingsMeshTorus(),
        ];
        foreach (var shape in shapes)
            Show(shape, factory.Create(typeof(CMiX.Core.Mesh)));

        Show(new PanelClockSourceSettings(), provider.GetRequiredService<MasterBeatTempo>());
        Show(new BadgesKindCount(), FourKindsAndAMissingFile());
        Show(new LinkClockState(), null);
        Show(new MidiClockState(), null);
        // A sender with this name is never there, also when an engine runs on this computer.
        Show(new PanelPreview(), provider.GetRequiredService<PreviewReceivers>().ReceiverOf("cmix-test-no-sender"));
    }

    private static BadgesState FourKindsAndAMissingFile()
    {
        var badges = new BadgesState();
        // The fourth kind shows as "+1".
        badges.SetKindCounts(
        [
            new KindCount(TreeCategory.Entity, 2),
            new KindCount(TreeCategory.Filter, 1),
            new KindCount(TreeCategory.Modifier, 3),
            new KindCount(TreeCategory.Camera, 1),
        ]);
        badges.SetMissingCount(1);
        return badges;
    }

    private static Layer AddALayer(Main viewModel)
    {
        viewModel.Project.CompositionManager.AddItem(typeof(Composition));
        var composition = (Composition)viewModel.Project.CompositionManager.ManagerData.Items[0];
        composition.LayerManager.AddItem(typeof(Layer));
        return (Layer)composition.LayerManager.ManagerData.Items[0];
    }

    private void ShowTheMainWindow(MainWindow window, Main viewModel)
    {
        var layer = AddALayer(viewModel);
        layer.ModelEntityManager.AddItem(typeof(CMiX.Core.Entities.Entity));
        layer.ModelEntityManager.AddItem(typeof(CMiX.Core.Entities.FullscreenQuad));
        layer.ModelEntityManager.AddItem(typeof(CMiX.Core.Entities.TextEntity));
        layer.CameraManager.AddItem(typeof(CMiX.Core.Rendering.Cameras.Camera));
        layer.LightManager.AddItem(typeof(CMiX.Core.Rendering.Lights.LightEntity));
        layer.TextureModifierManager.AddItem(typeof(CMiX.Core.Texturing.Filters.Blur));
        layer.Mask.IsMask.Value = true;
        Read(window);
        TestServiceProviderFactory.ExpandAll(viewModel.ProjectTree);

        TestServiceProviderFactory.ShowChoice(window, PanelChoice.Inspector, PanelSidePosition.Right);
        foreach (var node in viewModel.ProjectTree.VisibleNodes().ToList())
        {
            viewModel.ProjectTree.Inspect(node);
            Read(window);
        }

        foreach (var choice in PanelChoice.All.Where(choice => choice != PanelChoice.Inspector && choice != PanelChoice.Tree))
        {
            TestServiceProviderFactory.ShowChoice(window, choice, PanelSidePosition.Right);
            Read(window);
        }

        var tabs = TestServiceProviderFactory.MainTabControl(window);
        for (var tab = 0; tab < tabs.ItemCount; tab++)
        {
            tabs.SelectedIndex = tab;
            Read(window);
        }
    }

    private void ShowTheOwnedWindows(MainWindow window, IServiceProvider provider)
    {
        var preferences = provider.GetRequiredService<Preferences>();
        var windowPreferences = windows.Add(new WindowPreferences { DataContext = preferences });
        windowPreferences.Show(window);
        foreach (var page in Enum.GetValues<PreferencesPage>())
        {
            preferences.Page = page;
            Read(windowPreferences);
        }

        var windowLog = windows.Add(new WindowLog { DataContext = provider.GetRequiredService<Log>() });
        windowLog.Show(window);
        Read(windowLog);
        Show(new DialogAbout(), null);
        Show(new DialogError(), null);
    }

    private static bool Covers(string place, string view)
    {
        if (place.EndsWith('/'))
            return view.StartsWith(place, StringComparison.Ordinal);

        return view == place;
    }

    [AvaloniaFact]
    public void Show_EveryView_HasNoTextThatNobodyTranslates()
    {
        var (provider, window, viewModel) = windows.ShowMainWindow();
        SpeakPseudo();

        ShowTheViewsOfTheCore(provider);
        ShowTheViewsOfAPart(provider);
        ShowTheMainWindow(window, viewModel);
        ShowTheOwnedWindows(window, provider);

        AssertEmpty(found.Where(shown => !IsNotYet(shown)).Select(shown => $"{shown.Text}    ({shown.View})"),
            "Write these texts with {ui:Text ...} or UiText.Of, or add their source to ShownTexts:");
        AssertEmpty(NotYet.Where(entry => !found.Any(shown => Covers(entry.Place, shown.View))).Select(entry => entry.Place),
            "Remove these lines from NotYet, their views are done:");
        AssertEmpty(NotYetInFinishedViews.Where(entry => !found.Contains((entry.View, entry.Text))).Select(entry => $"{entry.Text} in {entry.View}"),
            "Remove these lines from NotYetInFinishedViews, their texts are done:");
        AssertEmpty(ViewsWithXaml().Except(opened).Except(NotOpened.Select(entry => entry.View)),
            "Open these views in this test, or add them to NotOpened with the reason:");
        AssertEmpty(NotOpened.Select(entry => entry.View).Where(opened.Contains),
            "Remove these lines from NotOpened, the test opens their views:");
    }

    private static bool IsNotYet((string View, string Text) shown) =>
        NotYet.Any(entry => Covers(entry.Place, shown.View))
        || NotYetInFinishedViews.Any(entry => entry.View == shown.View && entry.Text == shown.Text);

    private static IEnumerable<string> ViewsWithXaml() =>
        typeof(ViewsAssemblyMarker).Assembly.GetTypes()
            .Where(typeof(Control).IsAssignableFrom)
            .Select(PathOf)
            .OfType<string>()
            .Where(path => File.Exists(Path.Combine(SourceTree.Root(), ViewsFolder, path + ".axaml")));

    private static void AssertEmpty(IEnumerable<string> lines, string whatToDo)
    {
        var sorted = lines.Order(StringComparer.Ordinal).ToList();
        Assert.True(sorted.Count == 0, whatToDo + Environment.NewLine + string.Join(Environment.NewLine, sorted));
    }

    // The name of the user is also a word of CMiX.
    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Blur")]
    public void Show_AnItemWithANameOfTheUser_KeepsTheName(string name)
    {
        var (_, window, viewModel) = windows.ShowMainWindow();
        SpeakPseudo();
        Assert.Equal($"⟦{name}⟧", UiText.Of(name));

        AddALayer(viewModel).Name.Value = name;
        TestServiceProviderFactory.Pump();
        TestServiceProviderFactory.ExpandAll(viewModel.ProjectTree);
        TestServiceProviderFactory.Pump();

        var texts = window.GetVisualDescendants().OfType<EntryTree>().SelectMany(VisibleTexts.Of).ToList();
        Assert.Contains(name, texts);
        Assert.DoesNotContain($"⟦{name}⟧", texts);
    }
}
