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
using CMiX.Studio.Avalonia.Preview.Guides;
using CMiX.Studio.Avalonia.Shell.Areas;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Shell.Networking;
using CMiX.Studio.Avalonia.Shell.Projects;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;
using CMiX.Studio.Avalonia.Shell.Windows;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tempo;
using CMiX.Studio.Avalonia.Tree.Badges;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.Studio.Avalonia.Views;
using CMiX.Studio.Avalonia.Views.Assets.Mesh;
using CMiX.Studio.Avalonia.Views.Modulation;
using CMiX.Studio.Avalonia.Views.Presets;
using CMiX.Studio.Avalonia.Views.Preview;
using CMiX.Studio.Avalonia.Views.Shell.Dialogs;
using CMiX.Studio.Avalonia.Views.Shell.Networking;
using CMiX.Studio.Avalonia.Views.Shell.Projects;
using CMiX.Studio.Avalonia.Views.Shell.Settings;
using CMiX.Studio.Avalonia.Views.Shell.Windows;
using CMiX.Studio.Avalonia.Views.Tempo;
using CMiX.Studio.Avalonia.Views.Texturing;
using CMiX.Studio.Avalonia.Views.Tree;
using CMiX.Studio.Avalonia.Views.Tree.Badges;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Controls.ColorPicker;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Controls.Toggles;
using CMiX.UI.KeyHints;
using CMiX.UI.Language;
using CMiX.UI.Popups.Frames;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Blur = CMiX.Core.Texturing.Filters.Blur;
using Composition = CMiX.Core.Compositing.Composition;
using LinkClockState = CMiX.Studio.Avalonia.Views.LinkClockState;
using MidiClockState = CMiX.Studio.Avalonia.Views.MidiClockState;

namespace CMiX.Studio.Avalonia.Tests.Language;

// A language that writes Play as ⟦Play⟧. A shown text with no ⟦ ⟧ is a text that nobody translates, or a text that ShownTexts misses.
// The test reads the texts and the tooltips of the views. It opens four popups: the color, the texture, the presets and the modulators.
public class PseudoLanguageTests : IDisposable
{
    private const string ViewsFolder = "CMiX.Studio.Avalonia/Views/";
    private const string NoView = "no view";

    // The views that the test does not open, and the reason.
    private static readonly (string View, string Reason)[] NotOpened =
    [
        ("Shell/Dialogs/DialogMessage", "opens on a question to the user"),
        ("Texturing/Texture", "it only picks the view of a texture source, and the test opens each of them"),
    ];

    private readonly TestWindows windows = new();
    private readonly HashSet<(string View, string Text)> found = [];
    private readonly HashSet<string> opened = [];
    private readonly HashSet<string> translated = [];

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
        if (text is null || !text.Any(char.IsLetter))
            return;
        if (text.Contains('⟦'))
        {
            translated.Add(text);
            return;
        }
        if (StaysInEnglish(control, text))
            return;

        found.Add((ViewOf(control), text));
    }

    private static bool StaysInEnglish(Control control, string text)
    {
        if (NamesInEnglish.IsNumberWithUnit(text) || NamesInEnglish.Contains(text) || LanguageChoice.All.Any(choice => choice.Name == text))
            return true;

        // The title of the About screen: the name of the product and its version.
        if (control.Name == "titleText" && text.StartsWith("CMiX", StringComparison.Ordinal))
            return true;

        var showsKeys = control.FindAncestorOfType<TextBoxKeyGesture>() is not null
            || control.FindAncestorOfType<KeyHintStrip>() is not null
            || control.FindAncestorOfType<PanelShortcutKeyboard>() is not null;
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
        Show(new PanelPreviewGuides(), new PreviewGuides { Shown = { PreviewGuide.Grid, PreviewGuide.Radial } });

        AssertTranslated("⟦Grid Cells⟧", "⟦Grid Gap⟧", "⟦Radial Parts⟧");
    }

    private void ShowTheSyncWithAnError(IServiceProvider provider)
    {
        var setup = provider.GetRequiredService<SyncSetup>();
        setup.Peer.ErrorMessage = "No connection";
        Show(new SettingsSyncStatus(), setup);

        AssertTranslated("⟦Sync error: No connection⟧");
    }

    // The name of the engine has no letter.
    private void ShowAnEngineInEachState()
    {
        foreach (var state in Enum.GetValues<EngineState>())
        {
            var row = EngineRows.Running("1");
            row.State = state;
            Show(new EntryEngine(), row);
        }

        AssertTranslated("⟦Unknown⟧", "⟦0 s late⟧", "⟦Other version⟧", "⟦Lost 0 s⟧", "⟦Remove from the list⟧");
    }

    private void ShowTheNetwork(IServiceProvider provider)
    {
        var status = provider.GetRequiredService<NetworkStatus>();
        status.Tick();
        Show(new PanelNetwork(), status);
        Show(new ToolbarNetwork(), status);

        AssertTranslated("⟦Engines⟧", "⟦Sent⟧", "⟦Received⟧", "⟦0 / s⟧", "⟦Primary⟧", "⟦Others⟧", "⟦Frame⟧", "⟦Not started⟧");
    }

    // The path of the project has no letter.
    private void ShowTheStartPage(IServiceProvider provider)
    {
        var page = provider.GetRequiredService<StartPage>();
        var settingsFile = provider.GetRequiredService<SettingsFile<StartPageSettings>>();
        settingsFile.Change(settings => settings.RecentProjects = []);
        page.Projects.Refresh();
        Show(new PanelStartPage(), page);
        settingsFile.Change(settings => settings.RecentProjects = [new RecentProjectSettings { Path = "1" }]);
        page.Projects.Refresh();
        Show(new PanelStartPage(), page);
        Show(new NotificationNewerCopy(), page);
        Show(new NotificationRunningShow(), page);

        AssertTranslated("⟦Welcome⟧", "⟦Make your first project⟧", "⟦Recent⟧", "⟦Recover Last Session⟧", "⟦Newer copy⟧", "⟦A show is running⟧");
    }

    private void ShowThePopups(IServiceProvider provider)
    {
        var factory = provider.GetRequiredService<ControlFactory>();
        ShowOpen(new CMiX.Studio.Avalonia.Views.SolidColor(), factory.Create(typeof(CMiX.Core.Texturing.Sources.SolidColor)),
            view => view.GetVisualDescendants().OfType<SelectorColor>().First().GetVisualDescendants().OfType<ToggleButtonPopup>().First().Open());
        ShowOpen(new SelectorTexture(), factory.Create(typeof(CMiX.Core.Texturing.Texture)),
            view => view.GetVisualDescendants().OfType<ToggleButtonPopup>().First().Open());

        var blur = (Blur)factory.Create(typeof(Blur));
        blur.ModulatorManager.Edits.AddItem(typeof(CMiX.Core.Modulation.Modulators.RandomModulator));
        ShowOpen(new CMiX.Studio.Avalonia.Views.Blur(), blur, view =>
        {
            var button = view.GetVisualDescendants().OfType<ButtonModulatorAssign>().First(assign => assign.IsEffectivelyVisible).FindControl<Button>("assignButton")!;
            button.Flyout!.ShowAt(button);
        });

        AssertTranslated("⟦Unassign⟧");
        Assert.Contains("Shell/Menus/PanelAddTypes", opened);
    }

    // The texts of a popup are in the window while it is open.
    private void ShowOpen(Control view, object item, Action<Control> open)
    {
        view.DataContext = item;
        var window = windows.Add(new Window { Content = view, Width = 1200, Height = 900 });
        window.Show();
        TestServiceProviderFactory.Pump();
        var before = window.GetVisualDescendants().OfType<PopupSurface>().Count();

        open(view);
        TestServiceProviderFactory.Pump();

        Assert.True(window.GetVisualDescendants().OfType<PopupSurface>().Count() > before, $"The popup of {view.GetType().Name} is not open.");
        Read(window);
    }

    // The presets of the inspected Blur, with the warning of a name that is not allowed.
    private void ShowThePresetsWithAWarning(MainWindow window, Main viewModel)
    {
        viewModel.ProjectTree.Inspector.Inspect(viewModel.ProjectTree.VisibleNodes().First(node => node.Item is Blur));
        TestServiceProviderFactory.Pump();
        var selector = window.GetVisualDescendants().OfType<SelectorPreset>().First(preset => preset.IsEffectivelyVisible);
        selector.Toggle.Open();
        TestServiceProviderFactory.Pump();
        Assert.False(selector.ShaderPreset!.TrySavePreset("1/2"));
        Read(window);
        selector.Toggle.IsChecked = false;

        AssertTranslated("⟦A preset name can not hold \"/\".⟧");
    }

    // An empty place shows no text, so the test names the texts that must be there.
    private void AssertTranslated(params string[] texts) => Assert.All(texts, text => Assert.Contains(text, translated));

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
        viewModel.Project.CompositionManager.Edits.AddItem(typeof(Composition));
        var composition = (Composition)viewModel.Project.CompositionManager.ManagerData.Items[0];
        composition.LayerManager.Edits.AddItem(typeof(Layer));
        return (Layer)composition.LayerManager.ManagerData.Items[0];
    }

    private void ShowTheMainWindow(MainWindow window, Main viewModel)
    {
        var layer = AddALayer(viewModel);
        layer.ModelEntityManager.Edits.AddItem(typeof(CMiX.Core.Entities.Entity));
        layer.ModelEntityManager.Edits.AddItem(typeof(CMiX.Core.Entities.FullscreenQuad));
        layer.ModelEntityManager.Edits.AddItem(typeof(CMiX.Core.Entities.TextEntity));
        layer.CameraManager.Edits.AddItem(typeof(CMiX.Core.Rendering.Cameras.Camera));
        layer.LightManager.Edits.AddItem(typeof(CMiX.Core.Rendering.Lights.LightEntity));
        layer.TextureModifierManager.Edits.AddItem(typeof(Blur));
        layer.Mask.IsMask.Value = true;
        Read(window);
        TestServiceProviderFactory.ExpandAll(viewModel.ProjectTree);

        TestServiceProviderFactory.ShowChoice(window, PanelChoice.Inspector, PanelSidePosition.Right);
        foreach (var node in viewModel.ProjectTree.VisibleNodes().ToList())
        {
            viewModel.ProjectTree.Inspector.Inspect(node);
            Read(window);
        }

        ShowThePresetsWithAWarning(window, viewModel);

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

    // The tooltip of the beat pads changes with the language of Preferences, as the title. The view reads it again with its data.
    private static void ReadTheTempoAgain(MainWindow window)
    {
        var panel = window.GetVisualDescendants().OfType<PanelTempo>().Single();
        var tempo = panel.DataContext;
        panel.SetCurrentValue(PanelTempo.DataContextProperty, null);
        panel.SetCurrentValue(PanelTempo.DataContextProperty, tempo);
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

    [AvaloniaFact]
    public void Show_EveryView_HasNoTextThatNobodyTranslates()
    {
        var (provider, window, viewModel) = windows.ShowMainWindow();
        SpeakPseudo();
        // The title changes with the language of Preferences, and SpeakPseudo does not change that. A new path makes the title again.
        viewModel.ProjectFile.ProjectPath = "Show.cmix";
        viewModel.ProjectFile.ProjectPath = null;
        // The same for the tooltips of the drawn keys.
        provider.GetRequiredService<ShortcutTable>().Keyboard.Refresh();
        ReadTheTempoAgain(window);

        ShowTheViewsOfTheCore(provider);
        ShowTheViewsOfAPart(provider);
        ShowTheSyncWithAnError(provider);
        ShowAnEngineInEachState();
        ShowTheNetwork(provider);
        ShowTheStartPage(provider);
        ShowThePopups(provider);
        ShowTheMainWindow(window, viewModel);
        ShowTheOwnedWindows(window, provider);

        AssertEmpty(found.Select(shown => $"{shown.Text}    ({shown.View})"),
            "Write these texts with {ui:Text ...} or UiText.Of, or add their source to ShownTexts:");
        AssertEmpty(ViewsWithXaml().Except(opened).Except(NotOpened.Select(entry => entry.View)),
            "Open these views in this test, or add them to NotOpened with the reason:");
        AssertEmpty(NotOpened.Select(entry => entry.View).Where(opened.Contains),
            "Remove these lines from NotOpened, the test opens their views:");
    }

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
