// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Xml;
using System.Xml.Linq;
using CMiX.Studio.Avalonia.Tests.Support;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests;

// A text that a binding brings goes through the table of words: Text="{ui:Text {Binding Name}}", or {StudioPrefabs:ItemName} for the name of an item.
// Each other binding of a text is in Allowed, with the reason why the screen shows no English word that nobody translates.
public class TextBindingTests
{
    private const string Views = "CMiX.Studio.Avalonia/Views/";
    private const string Templates = "CMiX.UI/Themes/";

    private static readonly string[] TextAttributes =
    [
        "Header", "Text", "Content", "Tip", "ToolTip.Tip", "ToolTipText", "Title", "DisabledReason", "Watermark", "PlaceholderText",
        "PopupTitle.Text", "ControlTitle.Text", "ShownText", "ShownTitle",
    ];

    // The text that the user edits, and the text that the screen shows in its place.
    private static readonly Dictionary<string, string> ShownBeside = new() { ["Text"] = "ShownText", ["Title"] = "ShownTitle" };

    // Why the binding stays, then the file and the binding.
    private static readonly (string Reason, (string File, string Binding)[] Bindings)[] Allowed =
    [
        ("a text or a name that the user typed",
        [
            (Views + "Assets/Mesh/Text3DSettings.axaml", "{Binding Text.Value}"),
            (Views + "Entities/TextEntity.axaml", "{Binding Text.Value}"),
            (Views + "Texturing/Sources/TypeWriter.axaml", "{Binding Text.Value}"),
            (Views + "Modulation/Modifiers/Text/SplitModifier.axaml", "{Binding Separator.Value}"),
            (Views + "Modulation/Modulators/Redis/SelectorRedisAddress.axaml", "{Binding Value}"),
            (Views + "Modulation/PanelRedisAddresses.axaml", "{Binding Value, Mode=TwoWay}"),
            (Views + "Shell/Networking/EntryEngine.axaml", "{Binding ShownName}"),
            (Views + "Shell/Networking/PanelNetwork.axaml", "{Binding RedisText}"),
            (Views + "Shell/Networking/PanelNetwork.axaml", "{Binding UserText}"),
            (Views + "Shell/Networking/SettingsSyncConnection.axaml", "{Binding Port}"),
            (Views + "Shell/Networking/SettingsSyncConnection.axaml", "{Binding Database}"),
            (Views + "Shell/Networking/SettingsSyncConnection.axaml", "{Binding CredentialName}"),
            (Views + "Shell/Networking/SettingsSyncConnection.axaml", "{Binding User}"),
            (Views + "Shell/Networking/SettingsSyncConnection.axaml", "{Binding Password}"),
            (Views + "Shell/Networking/SettingsSyncConnection.axaml", "{Binding KeyPrefix}"),
            (Views + "Shell/Networking/SettingsSyncConnection.axaml", "{Binding PeerName}"),
            (Views + "Shell/Projects/PanelStartPage.axaml", "{Binding Projects.Choice.SearchText}"),
            (Views + "Tree/TextBoxSearchTree.axaml", "{Binding Search.SearchText, Mode=TwoWay}"),
            ("CMiX.UI/Controls/Pickers/ListGroupedSearch.axaml", "{Binding SearchText, ElementName=listGroupedSearch, Mode=TwoWay}"),
            ("CMiX.UI/Controls/Pickers/ListPickerSearch.axaml", "{Binding SearchText, ElementName=listPickerSearch, Mode=TwoWay}"),
            ("CMiX.UI/Search/TextBoxSearch.axaml", "{Binding Text, ElementName=textBoxSearch, Mode=TwoWay}"),
        ]),
        ("the name or the path of a file, or the name of a computer",
        [
            (Views + "Assets/AssetManager.axaml", "{Binding Name}"),
            (Views + "Assets/AssetManager.axaml", "{Binding FilePath}"),
            (Views + "Shell/Projects/CardProject.axaml", "{Binding Name}"),
            (Views + "Shell/Projects/CardProject.axaml", "{Binding Path}"),
            (Views + "Shell/Projects/PanelStartPage.axaml", "{Binding $parent[ListBox].((Projects:StartPage)DataContext).Projects.Choice.FolderPath}"),
            (Views + "Shell/Projects/PanelStartPicture.axaml", "{Binding Name}"),
            (Views + "Shell/Projects/PanelStartPicture.axaml", "{Binding Folder}"),
            (Views + "Shell/Windows/MainWindow.axaml", "{Binding ProjectPath}"),
            ("CMiX.UI/Controls/Paths/ComboBoxPath.axaml", "{Binding Name}"),
            ("CMiX.UI/Controls/Paths/ComboBoxPath.axaml", "{Binding FilePath}"),
        ]),
        ("a number",
        [
            ("CMiX.UI/Themes/ControlThemes/ProgressBar.axaml", "MultiBinding {StaticResource ProgressText}"),
            ("CMiX.Studio.Avalonia/Shell/Themes/Styles/OutputNumberStyles.axaml", "{Binding $parent[ListBoxItem].(ui:EntryNumber.Value)}"),
            (Views + "Modulation/Modulators/Timed/PanelBeat.axaml", "{Binding BPM, StringFormat=F2}"),
            (Views + "Preview/ToolbarPreview.axaml", "{Binding Zoom.Scale, StringFormat='{}{0:0%;;#}'}"),
            (Views + "Shell/Logs/ListLog.axaml", "{Binding Count, StringFormat='× {0}'}"),
            (Views + "Shell/Logs/PanelLog.axaml", "{Binding Latest.Count, StringFormat='× {0}'}"),
            (Views + "Shell/Networking/EntryEngine.axaml", "{Binding SlowestFrameText}"),
            (Views + "Shell/Networking/EntryEngine.axaml", "{Binding FramesPerSecond, StringFormat='{}{0:0} fps'}"),
            (Views + "Shell/Networking/PanelNetwork.axaml", "{Binding Engines.RunningCount}"),
            (Views + "Shell/Networking/PanelNetwork.axaml", "{Binding DatabaseText}"),
            (Views + "Tempo/PanelTempo.axaml", "{Binding RateText}"),
            (Views + "Tempo/PanelTempo.axaml", "{Binding BPM, StringFormat={}{0:N3}}"),
            (Views + "Tree/Badges/BadgesKindCount.axaml", "{Binding Count}"),
            (Views + "Tree/Badges/BadgesKindCount.axaml", "{Binding MoreKindsCount, StringFormat='+{0}'}"),
            (Templates + "ControlThemes/Slider.axaml", "{Binding DisplayValue, RelativeSource={RelativeSource TemplatedParent}, Converter={StaticResource DoubleToString}}"),
            (Templates + "Templates/DataTemplateValueText.axaml", "{Binding}"),
        ]),
        ("the property or the converter calls UiText or ItemNames",
        [
            (Views + "Modulation/Assignment/ButtonModulatorAssign.axaml", "{Binding Label}"),
            (Views + "Modulation/Assignment/ButtonModulatorAssign.axaml", "MultiBinding {StaticResource ModulatorToToolTip}"),
            (Views + "Prefabs/SelectorPrefab.axaml", "MultiBinding {StaticResource NameToTipContent}"),
            (Views + "Presets/SelectorPreset.axaml", "{Binding DisplayName}"),
            (Views + "Presets/SelectorPreset.axaml", "{Binding NewPresetName}"),
            (Views + "Presets/SelectorPreset.axaml", "{Binding NameWarning}"),
            (Views + "Preview/PanelPreview.axaml", "MultiBinding {StaticResource PreviewProblemToText}"),
            (Views + "Shell/Networking/ButtonSyncStatus.axaml", "{Binding SyncText}"),
            (Views + "Shell/Networking/PanelNetwork.axaml", "{Binding EnginesText}"),
            (Views + "Shell/Networking/PanelNetwork.axaml", "{Binding NoPrimaryText}"),
            (Views + "Shell/Networking/PanelNetwork.axaml", "{Binding ResponseText}"),
            (Views + "Shell/Networking/PanelNetwork.axaml", "{Binding Traffic.ReceivedText}"),
            (Views + "Shell/Networking/PanelNetwork.axaml", "{Binding Traffic.SentText}"),
            (Views + "Shell/Networking/SettingsSyncStatus.axaml", "MultiBinding {StaticResource PeerErrorToText}"),
            (Views + "Shell/Networking/ToolbarNetwork.axaml", "{Binding ShortText}"),
            (Views + "Shell/Networking/ToolbarNetwork.axaml", "{Binding Text}"),
            (Views + "Shell/Projects/CardProject.axaml", "MultiBinding {StaticResource ProjectCardToText}"),
            (Views + "Shell/Projects/PanelStartPicture.axaml", "MultiBinding {StaticResource ProjectCardToText}"),
            (Views + "Shell/Settings/PanelShortcutKeyboard.axaml", "{Binding Tip}"),
            (Views + "Shell/Settings/SettingsShortcut.axaml", "{Binding ConflictText}"),
            (Views + "Shell/Settings/SettingsShortcut.axaml", "{Binding SaveError}"),
            (Views + "Shell/Windows/MainWindow.axaml", "{Binding TitleBarText}"),
            (Views + "Tempo/PanelTempo.axaml", "{Binding ResyncTip}"),
            (Views + "Tempo/PanelTempo.axaml", "{Binding StatusText}"),
            (Views + "Tree/Badges/BadgesKindCount.axaml", "MultiBinding {StaticResource KindCountsToText}"),
        ]),
        ("the keys of a gesture, and a Chinese keyboard has the same words",
        [
            (Templates + "ControlThemes/Menu/ContextMenu.axaml", "{TemplateBinding InputGesture, Converter={StaticResource KeyGestureToText}}"),
            (Views + "Shell/Settings/PanelShortcutKeyboard.axaml", "{Binding Key.Text}"),
        ]),
        ("a line of the Log: the caller of the Log translates it",
        [
            (Views + "Shell/Logs/ListLog.axaml", "{Binding Text}"),
            (Views + "Shell/Logs/PanelLog.axaml", "{Binding Latest.Line}"),
        ]),
        ("a control inside gets the text of the control around it, and the view that sets it is checked",
        [
            (Views + "Modulation/Editors/DragValueIntegerModulatable.axaml", "{Binding (ui:ControlTitle.Text), ElementName=dragValueIntegerModulatable}"),
            (Views + "Modulation/Editors/DragValueModulatable.axaml", "{Binding (ui:ControlTitle.Text), ElementName=dragValueModulatable}"),
            (Views + "Modulation/Editors/SliderModulatable.axaml", "{Binding (ui:ControlTitle.Text), ElementName=sliderModulatable}"),
            (Views + "Prefabs/TabRepository.axaml", "{Binding ToolTipText, ElementName=tabRepository}"),
            (Views + "Shell/Logs/PanelLog.axaml", "{Binding #latestEntry.(ToolTip.Tip)}"),
            ("CMiX.UI/Controls/Collection/EntryIcon.axaml", "{Binding ShownTitle,ElementName=entryIcon}"),
            ("CMiX.UI/Controls/Collection/EntryIcon.axaml", "{Binding Title, ElementName=entryIcon, Mode=TwoWay}"),
            (Templates + "ControlThemes/Card.axaml", "{Binding Title, RelativeSource={RelativeSource TemplatedParent}, Mode=TwoWay}"),
            (Templates + "ControlThemes/EntryContent.axaml", "{Binding Text, RelativeSource={RelativeSource TemplatedParent}, Mode=TwoWay}"),
            (Templates + "ControlThemes/Expander.axaml", "{Binding Content, RelativeSource={RelativeSource TemplatedParent}, Mode=OneWay}"),
            (Templates + "ControlThemes/Button.axaml", "{Binding}"),
            (Templates + "ControlThemes/Menu/ContextMenu.axaml", "{Binding}"),
            (Templates + "ControlThemes/ToolTip.axaml", "{Binding}"),
            (Templates + "ControlThemes/ToolTip.axaml", "{Binding Title}"),
            (Templates + "ControlThemes/ToolTip.axaml", "{Binding Shortcut}"),
            (Templates + "ControlThemes/ToolTip.axaml", "{Binding Description}"),
            (Templates + "ControlThemes/ToolTip.axaml", "{Binding Reason}"),
            (Templates + "Templates/DataTemplateText.axaml", "{Binding}"),
        ]),
        ("the default template of ListBoxInlineIcons, and each list of the Studio has its own template",
        [
            (Templates + "Templates/DataTemplateValueIcon.axaml", "{Binding}"),
        ]),
        ("a control or an object with a view, not a text",
        [
            (Views + "Compositing/TogglesComposable.axaml", "{Binding $parent[ViewsCompositing:TogglesComposable].Composable}"),
            (Views + "Curves/EditorCurveValue.axaml", "{Binding Lead, ElementName=editorCurveValue}"),
            (Views + "Modulation/ListCardModifier.axaml", "{Binding}"),
            (Views + "Prefabs/ListPrefabSlot.axaml", "{Binding AddContent, ElementName=listPrefabSlot}"),
            (Views + "Prefabs/SelectorPrefab.axaml", "{Binding AddContent, ElementName=selectorPrefab}"),
            (Views + "Shell/Areas/PanelInspector.axaml", "{Binding InspectedNode.InspectorContent}"),
            (Views + "Shell/Areas/PanelInspector.axaml", "{Binding}"),
            (Views + "Shell/Areas/PanelSide.axaml", "{Binding Choice, ElementName=panelSide}"),
            (Views + "Shell/Networking/ButtonSyncStatus.axaml", "{Binding}"),
            (Views + "Shell/Windows/MainWindow.axaml", "{Binding #mainWindow.(ui:KeyHintPointer.Content)}"),
            (Views + "Tempo/PanelClockSourceSettings.axaml", "{Binding SelectedSource.State}"),
            (Views + "Texturing/PanelShader.axaml", "{Binding $parent[ViewsTexturing:PanelShader].TransformExtras}"),
            (Views + "Texturing/Texture.axaml", "{Binding}"),
            ("CMiX.UI/Controls/Collection/ListBoxEditable.axaml", "{Binding}"),
            ("CMiX.UI/Controls/Collection/ListBoxRepository.axaml", "{Binding AddContent, ElementName=listBoxRepository}"),
            ("CMiX.UI/Controls/Collection/ListBoxRepository.axaml", "{Binding DetailContent, ElementName=listBoxRepository}"),
            ("CMiX.UI/Controls/Texts/TextBoxEditable.axaml", "{Binding Suffix, ElementName=textBoxEditable}"),
            (Templates + "ControlThemes/Expander.axaml", "{Binding $parent[ui:ExpanderIndented].Suffix}"),
            (Templates + "ControlThemes/Expander.axaml", "{Binding $parent[ui:ExpanderIndented].Toggles}"),
        ]),
    ];

    private static List<(string File, int Line, string Attribute, string Binding)> Found() =>
        SourceTree.AxamlFiles().SelectMany(path => BindingsIn(File.ReadAllText(path))
            .Select(found => (SourceTree.Relative(path).Replace('\\', '/'), found.Line, found.Attribute, found.Binding))).ToList();

    private static IEnumerable<(int Line, string Attribute, string Binding)> BindingsIn(string axaml)
    {
        foreach (var element in XDocument.Parse(axaml, LoadOptions.SetLineInfo).Descendants())
        {
            foreach (var attribute in element.Attributes().Where(attribute => !attribute.IsNamespaceDeclaration))
            {
                var name = NameOf(element, attribute);
                if (TextAttributes.Contains(name) && IsBinding(attribute.Value) && !PassesItsContentOn(name, attribute.Value) && !HasAShownName(element, name))
                    yield return (((IXmlLineInfo)attribute).LineNumber, name, attribute.Value);
            }

            if (TextAttributes.Contains(PropertyOf(element)) && element.Elements().FirstOrDefault(IsBindingElement) is { } binding)
                yield return (((IXmlLineInfo)element).LineNumber, PropertyOf(element), TextOf(binding));
        }
    }

    private static bool IsBinding(string value) =>
        value.StartsWith("{Binding", StringComparison.Ordinal) || value.StartsWith("{TemplateBinding", StringComparison.Ordinal);

    // A presenter of a template shows the content of its control. The view that sets this content is checked at its own place.
    // The same holds for a property with the name of a text, as Title="{TemplateBinding (ui:PopupTitle.Text)}".
    private static bool PassesItsContentOn(string name, string value)
    {
        if (!value.StartsWith("{TemplateBinding", StringComparison.Ordinal))
            return false;
        if (name == "Content")
            return true;

        var property = value["{TemplateBinding".Length..].Split(',')[0].Trim(' ', '(', ')', '}');
        return TextAttributes.Contains(LastPart(property));
    }

    // Text is the name that the user edits. ShownText beside it is the text of the screen.
    private static bool HasAShownName(XElement element, string name) =>
        ShownBeside.TryGetValue(name, out var shown)
        && (element.Attribute(shown)?.Value.StartsWith("{StudioPrefabs:ItemName", StringComparison.Ordinal) ?? false);

    // The attribute, or the property of a setter, with no prefix and no brackets.
    private static string NameOf(XElement element, XAttribute attribute)
    {
        if (element.Name.LocalName != "Setter")
            return attribute.Name.LocalName;

        return attribute.Name.LocalName == "Value" ? SetterProperty(element) : "";
    }

    // The property of an element form: <TextBlock.Text>, <ToolTip.Tip>, or a Setter with a binding inside it.
    private static string PropertyOf(XElement element)
    {
        var name = element.Name.LocalName;
        if (name == "Setter")
            return SetterProperty(element);
        if (name == "Setter.Value")
            return SetterProperty(element.Parent!);
        if (!name.Contains('.') || TextAttributes.Contains(name))
            return name.Contains('.') ? name : "";

        return name[(name.IndexOf('.') + 1)..];
    }

    private static string SetterProperty(XElement setter) => LastPart(setter.Attribute("Property")?.Value.Trim('(', ')') ?? "");

    private static string LastPart(string property) => property[(property.LastIndexOfAny([':', '|']) + 1)..];

    private static bool IsBindingElement(XElement element) => element.Name.LocalName is "Binding" or "MultiBinding" or "TemplateBinding";

    private static string TextOf(XElement binding)
    {
        if (binding.Name.LocalName == "MultiBinding")
            return $"MultiBinding {binding.Attribute("Converter")?.Value}";

        return $"{binding.Name.LocalName} {binding.Attribute("Path")?.Value}";
    }

    [Fact]
    public void Scan_ABindingOutsideAllowed_IsNotFound()
    {
        var allowed = Allowed.SelectMany(group => group.Bindings).ToHashSet();
        var found = Found();
        var wrong = found
            .Where(use => !allowed.Contains((use.File, use.Binding)))
            .Select(use => $"{use.File}:{use.Line} {use.Attribute}=\"{use.Binding}\"")
            .ToList();

        Assert.True(found.Count > 50, "Too few bindings were found. The scan is broken.");
        Assert.True(wrong.Count == 0,
            "Write {ui:Text {Binding ...}} or {StudioPrefabs:ItemName}, or add the binding to Allowed after you read where its text is made:"
            + Environment.NewLine + string.Join(Environment.NewLine, wrong));
    }

    [Fact]
    public void Allowed_EveryEntry_StillFindsABinding()
    {
        var found = Found().Select(use => (use.File, use.Binding)).ToHashSet();
        var stale = Allowed.SelectMany(group => group.Bindings).Where(entry => !found.Contains(entry)).Select(entry => $"{entry.Binding} in {entry.File}").ToList();

        Assert.True(stale.Count == 0, "Take these lines out of Allowed, they find no binding:" + Environment.NewLine + string.Join(Environment.NewLine, stale));
    }

    // The default template of the theme shows the value as its tooltip, in English.
    [Fact]
    public void Scan_AListWithTheThemeListBoxInlineIcons_HasItsOwnTemplate()
    {
        var lists = SourceTree.AxamlFiles()
            .SelectMany(file => XDocument.Parse(File.ReadAllText(file)).Descendants().Select(element => (File: SourceTree.Relative(file), Element: element)))
            .Where(use => use.Element.Attribute("Theme")?.Value.Contains("ListBoxInlineIcons") == true)
            .ToList();

        Assert.NotEmpty(lists);
        Assert.All(lists, use => Assert.True(use.Element.Attribute("ItemTemplate") is not null, $"Give the list of {use.File} DataTemplateEnumIcon."));
    }

    private static List<string> AttributesIn(string element) =>
        BindingsIn($"""<Panel xmlns="https://github.com/avaloniaui" xmlns:ui="https://github.com/cloneproduction/CMiX.UI" xmlns:StudioPrefabs="p">{element}</Panel>""")
            .Select(found => found.Attribute)
            .ToList();

    [Theory]
    [InlineData("""<TextBlock Text="{Binding Role}" />""", "Text")]
    [InlineData("""<Button ToolTip.Tip="{Binding Role}" />""", "ToolTip.Tip")]
    [InlineData("""<Button ui:PopupTitle.Text="{Binding Role}" />""", "PopupTitle.Text")]
    [InlineData("""<Setter Property="Header" Value="{Binding Role}" />""", "Header")]
    [InlineData("""<Setter Property="(ui|ControlTitle.Text)" Value="{Binding Role}" />""", "ControlTitle.Text")]
    [InlineData("""<TextBlock Text="{TemplateBinding DisplayText}" />""", "Text")]
    [InlineData("""<ui:EntryContent ShownText="{Binding Name}" />""", "ShownText")]
    [InlineData("""<TextBlock><TextBlock.Text><MultiBinding /></TextBlock.Text></TextBlock>""", "Text")]
    [InlineData("""<Button><ToolTip.Tip><Binding Path="Role" /></ToolTip.Tip></Button>""", "ToolTip.Tip")]
    [InlineData("""<Setter Property="Header"><MultiBinding /></Setter>""", "Header")]
    [InlineData("""<Setter Property="Header"><Setter.Value><Binding Path="Role" /></Setter.Value></Setter>""", "Header")]
    public void BindingsIn_ATextOfABinding_IsFound(string element, string attribute)
    {
        Assert.Equal([attribute], AttributesIn(element));
    }

    [Theory]
    [InlineData("""<TextBlock Text="{ui:Text {Binding Role}}" />""")]
    [InlineData("""<Card Title="{Binding Name.Value}" ShownTitle="{StudioPrefabs:ItemName}" />""")]
    [InlineData("""<ContentPresenter Content="{TemplateBinding Content}" />""")]
    [InlineData("""<PopupSurface Title="{TemplateBinding (ui:PopupTitle.Text)}" />""")]
    [InlineData("""<TextBlock IsVisible="{Binding HasRole}" Text="Role" />""")]
    [InlineData("""<Button><Button.IsVisible><MultiBinding /></Button.IsVisible></Button>""")]
    public void BindingsIn_AnotherBinding_IsNotFound(string element)
    {
        Assert.Empty(AttributesIn(element));
    }
}
