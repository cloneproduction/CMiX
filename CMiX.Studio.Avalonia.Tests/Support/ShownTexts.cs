// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using CMiX.Core.Colors;
using CMiX.Core.Curves;
using CMiX.Core.Factories;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Presets;
using CMiX.Core.Texturing;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using CMiX.Foundation;
using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.Sync.Status;
using CMiX.Foundation.Networking.Sync.Store;
using CMiX.Studio.Avalonia.Presets;
using CMiX.Studio.Avalonia.Preview;
using CMiX.Studio.Avalonia.Preview.Guides;
using CMiX.Studio.Avalonia.Shell.Areas;
using CMiX.Studio.Avalonia.Shell.Networking;
using CMiX.Studio.Avalonia.Shell.Projects;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;
using CMiX.Studio.Avalonia.Tempo;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Tree.Add;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views.Assets;
using CMiX.Studio.Avalonia.Views.Modulation;
using CMiX.Studio.Avalonia.Views.Shell.Networking;
using CMiX.Studio.Avalonia.Views.Texturing;
using CMiX.Studio.Avalonia.Views.Tree;
using CMiX.UI.Controls.Paths;
using CMiX.UI.Entries;
using CMiX.UI.KeyHints;
using CMiX.UI.Search;
using CMiX.UI.Values;
using Microsoft.Extensions.DependencyInjection;
using EnumToDisplayNameConverter = CMiX.Studio.Avalonia.Views.EnumToDisplayNameConverter;

namespace CMiX.Studio.Avalonia.Tests.Support;

// The English texts that CMiX shows through the table of words: the keys of a file of words.
// They come from the source files, from the types and the real objects of the Core, and from the tables of the Studio.
internal static class ShownTexts
{
    // The Source of the keys and the words of the key hints.
    public const string KeyHint = "key hint";

    private const int DeepestValue = 9;
    private const string Quoted = @"""((?:[^""\\\r\n]|\\.)*)""";

    private static readonly string[] CaptionNames = ["Caption", "AddCaption", "LeftCaption", "RightCaption"];

    private static readonly Regex TextInAxaml = new(@"\{ui:Text\s+(?:'([^']*)'|([^{'\s][^,}]*))", RegexOptions.Compiled);
    private static readonly Regex TextInCSharp = new(@"\bUiText\.(?:Of|Format|Binding)\(\s*" + Quoted, RegexOptions.Compiled);
    private static readonly Regex CaptionInCSharp =
        new(@"(?:nameof\(\w*Caption\),|\bCaptionProperty\.OverrideDefaultValue<\w+>\(|\bCaption\s*=)\s*" + Quoted, RegexOptions.Compiled);
    private static readonly Regex KeyHintLine =
        new(@"^(?!\s*//).*(?:\bnew KeyHint\(|\bKeyHint\.Of\(|\bKeyHint \w+ = new\().*$", RegexOptions.Compiled | RegexOptions.Multiline);
    private static readonly Regex QuotedText = new(Quoted, RegexOptions.Compiled);

    // Call it in an AvaloniaFact: some of the texts come from real controls.
    public static List<ShownText> All()
    {
        var provider = TestServiceProviderFactory.Create();
        var factory = provider.GetRequiredService<ControlFactory>();
        return SourceTree.AxamlFiles().SelectMany(file => InAxaml(File.ReadAllText(file), PlaceOf(file)))
            .Concat(SourceTree.CSharpFiles().SelectMany(file => InCSharp(File.ReadAllText(file), PlaceOf(file))))
            .Concat(OfTextureInputs())
            .Concat(OfTheMouse())
            .Concat(OfTheCore(factory))
            .Concat(OfTheColorChannels((ColorModifier)factory.Create(typeof(ColorModifier))))
            .Concat(OfThePresets())
            .Concat(OfTheTables(provider.GetRequiredService<ShortcutTable>()))
            .Concat(OfTheViewModels(provider.GetRequiredService<MasterBeatTempo>()))
            .Concat(OfTheControls())
            .Concat(provider.GetRequiredService<ProjectTree>().Adds.GetAddGroups(null).SelectMany(OfAnAddGroup))
            .Where(text => text.OnScreen.Any(char.IsLetter) || HoldsTwoValues(text.OnScreen))
            .Distinct()
            .ToList();
    }

    // The group of the Add panel and the groups inside it. The names of the types come from the Core.
    private static IEnumerable<ShownText> OfAnAddGroup(TreeAddGroup group) =>
        group.Items.Select(item => item.Group).OfType<TreeAddGroup>().SelectMany(OfAnAddGroup)
            .Prepend(new ShownText(group.EnglishHeader, "table of the Studio", nameof(TreeAddCatalogue)));

    // A language can put its own word between two values: "{0} {1}" is {0} 个{1} in Chinese.
    private static bool HoldsTwoValues(string text) => text.Contains("{1}");

    private static string PlaceOf(string file) => SourceTree.Relative(file).Replace('\\', '/');

    internal static IEnumerable<ShownText> InAxaml(string axaml, string place)
    {
        foreach (var element in XDocument.Parse(axaml).Descendants())
        {
            foreach (var attribute in element.Attributes())
            {
                foreach (Match match in TextInAxaml.Matches(attribute.Value))
                    yield return new ShownText(WithoutEscape((match.Groups[1].Value + match.Groups[2].Value).Trim()), "text in XAML", place);

                if (IsCaption(element, attribute) && !attribute.Value.StartsWith('{'))
                    yield return new ShownText(attribute.Value, "caption in XAML", place);
            }
        }
    }

    // XAML writes {} before a text that starts with a brace.
    private static string WithoutEscape(string text) => text.StartsWith("{}", StringComparison.Ordinal) ? text[2..] : text;

    // A caption of an element, or the value of a setter of a caption.
    private static bool IsCaption(XElement element, XAttribute attribute)
    {
        if (element.Name.LocalName == "Setter")
            return attribute.Name.LocalName == "Value" && CaptionNames.Contains(element.Attribute("Property")?.Value);

        return CaptionNames.Contains(attribute.Name.LocalName);
    }

    internal static IEnumerable<ShownText> InCSharp(string code, string place)
    {
        foreach (Match match in TextInCSharp.Matches(code))
            yield return new ShownText(Regex.Unescape(match.Groups[1].Value), "text in C#", place);

        foreach (Match match in CaptionInCSharp.Matches(code))
            yield return new ShownText(Regex.Unescape(match.Groups[1].Value), "caption in C#", place);

        foreach (Match line in KeyHintLine.Matches(code))
        {
            foreach (Match match in QuotedText.Matches(line.Value))
                yield return new ShownText(KeyHintStrip.WordsContext + Regex.Unescape(match.Groups[1].Value), KeyHint, place);
        }
    }

    // The caption of the Add button of a texture input, for each role and for no role.
    private static IEnumerable<ShownText> OfTextureInputs()
    {
        var roles = ConstantsOf(typeof(TextureRoles));
        foreach (var role in roles.Append(null))
            yield return new ShownText(new SelectorTexture { Role = role }.AddCaption, "caption in C#", nameof(SelectorTexture));

        foreach (var role in roles)
            yield return new ShownText(role!, "table of the Studio", nameof(TextureRoles));
    }

    private static List<string?> ConstantsOf(Type type) =>
        type.GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.IsLiteral && field.FieldType == typeof(string))
            .Select(field => (string?)field.GetRawConstantValue())
            .ToList();

    // The mouse has words in a key hint: Click, Drag, Arrows. Ctrl+Wheel has two parts, as in KeyText.
    private static IEnumerable<ShownText> OfTheMouse() =>
        new[] { typeof(ValueKeyHints), typeof(TreeKeyHints), typeof(EntryKeyHints) }
            .SelectMany(type => ConstantsOf(type).SelectMany(text => text!.Split('+')).Select(part => new ShownText(part, KeyHint, type.Name)));

    private static IEnumerable<ShownText> OfTheCore(ControlFactory factory)
    {
        var texts = new List<ShownText>();
        var seen = new HashSet<object>(ReferenceEqualityComparer.Instance);
        var enums = new HashSet<Type>();
        var controls = typeof(ControlFactory).Assembly.GetTypes()
            .Where(type => type is { IsAbstract: false, IsInterface: false, ContainsGenericParameters: false } && typeof(IControl).IsAssignableFrom(type));
        foreach (var type in controls)
            Collect(factory.Create(type), type.Name, 0);

        var addable = new[] { typeof(IModulator), typeof(ITextureFilter), typeof(ITextureSource) }.SelectMany(AddableTypes.ForInterface);
        // No menu offers a hidden modifier, but the text of a refused drop names it.
        var hidden = typeof(HiddenInMenuAttribute).Assembly.GetTypes().Where(type => type.IsDefined(typeof(HiddenInMenuAttribute), false));
        foreach (var type in AddableTypes.AllModifiers().Concat(addable).Concat(hidden))
            texts.Add(new ShownText(AddableTypes.TextKeyOf(type), "type of the Core", type.Name));

        return texts;

        void Collect(object? value, string owner, int depth)
        {
            if (value is null or string || depth > DeepestValue || value.GetType().IsPrimitive || !seen.Add(value))
                return;

            if (value is IEnumerable items)
            {
                foreach (var item in items)
                    Collect(item, owner, depth + 1);
            }

            if (!IsOfCMiX(value.GetType()))
                return;

            if (value is IModulator modulator)
                texts.AddRange(modulator.Outputs.Select(output => new ShownText(ModulatorOutputChoice.OutputContext + output.Name, "output of a modulator", owner)));

            foreach (var property in value.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (property.GetIndexParameters().Length == 0)
                    CollectProperty(value, property, owner, depth);
            }
        }

        void CollectProperty(object value, PropertyInfo property, string owner, int depth)
        {
            if (!TryRead(value, property, out var read))
                return;

            if (property.Name == "Name" && read is GenericValue<string> { Value: { } name })
                texts.Add(new ShownText(name, "default name of the Core", owner));

            if (property.Name == "Label" && read is string label)
                texts.Add(new ShownText(label, "label of the Core", owner));

            if (read is Enum && (IsOfCMiX(read.GetType()) || IsGenericValue(value.GetType())) && enums.Add(read.GetType()))
            {
                foreach (Enum choice in Enum.GetValues(read.GetType()))
                    texts.Add(new ShownText(TextOf(choice), "enum value of the Core", read.GetType().Name));
            }

            Collect(read, owner, depth + 1);
        }
    }

    // The lists of the Studio get the text of an enum value from this converter.
    private static string TextOf(Enum value) =>
        (string)new EnumToDisplayNameConverter().Convert(value, typeof(string), null, CultureInfo.InvariantCulture)!;

    // The user can pick any enum that a value holds, also one of another library, as the function of an easing.
    private static bool IsGenericValue(Type type) => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(GenericValue<>);

    private static bool IsOfCMiX(Type type) => type.Namespace?.StartsWith("CMiX", StringComparison.Ordinal) == true;

    // A value that is not ready gives an exception. It has no text yet.
    private static bool TryRead(object owner, PropertyInfo property, out object? value)
    {
        value = null;
        if (!property.CanRead)
            return false;

        try
        {
            value = property.GetValue(owner);
            return true;
        }
        catch (TargetInvocationException)
        {
            return false;
        }
    }

    private static IEnumerable<ShownText> OfThePresets()
    {
        var presets = new FactoryPresets();
        var shaders = typeof(TextureShaderModel).Assembly.GetTypes()
            .Where(type => !type.IsAbstract && typeof(TextureShaderModel).IsAssignableFrom(type));
        foreach (var shader in shaders)
        {
            foreach (var preset in presets.For(shader))
                yield return new ShownText(ShaderPreset.FactoryContext + preset.Name, "factory preset", shader.Name);
        }

        foreach (var preset in CurvePresets.Tone.Concat(CurvePresets.Time))
            yield return new ShownText(ValueMenu.PresetContext + preset.Name, "value preset", nameof(CurvePresets));

        foreach (var preset in StepPatternPresets.All)
            yield return new ShownText(ValueMenu.PresetContext + preset.Name, "value preset", nameof(StepPatternPresets));
    }

    // The captions of the three channels follow the mode.
    private static IEnumerable<ShownText> OfTheColorChannels(ColorModifier color)
    {
        foreach (var mode in Enum.GetValues<ColorMode>())
        {
            color.ColorMode.Value = mode;
            yield return new ShownText(color.FirstCaption, "label of the Core", nameof(ColorModifier));
            yield return new ShownText(color.SecondCaption, "label of the Core", nameof(ColorModifier));
            yield return new ShownText(color.ThirdCaption, "label of the Core", nameof(ColorModifier));
        }
    }

    // The English texts that a view model keeps and its view translates.
    private static IEnumerable<ShownText> OfTheViewModels(MasterBeatTempo tempo)
    {
        const string ViewModel = "text of a view model";

        foreach (var source in tempo.Sources)
            yield return new ShownText(source.Name, ViewModel, nameof(MasterBeatTempo));

        yield return new ShownText(new AutoSaveState().FolderChoices[0].Name, ViewModel, nameof(AutoSaveState));
        var startPage = new StartPageState(new SettingsFile<StartPageSettings>(StartPageSettings.FileName));
        yield return new ShownText(startPage.FolderChoices[0].Name, ViewModel, nameof(StartPageState));
        foreach (var text in new[] { ProjectChoiceText.NothingRecent, ProjectChoiceText.NoFolder, ProjectChoiceText.EmptyFolder, ProjectChoiceText.NoMatch })
            yield return new ShownText(text, ViewModel, nameof(ProjectChoiceText));

        yield return new ShownText(SyncSetup.PortErrorText, ViewModel, nameof(SyncSetup));
        yield return new ShownText(SyncSetup.DatabaseErrorText, ViewModel, nameof(SyncSetup));
        yield return new ShownText(SyncPhaseText.OlderStoreOfWriter, ViewModel, nameof(SyncPhaseText));
        yield return new ShownText(SyncPhaseText.ShowWithoutStore, ViewModel, nameof(SyncPhaseText));
        yield return new ShownText(StoreBehindException.Text, ViewModel, nameof(SyncPeer));
    }

    // The English texts that a property of a control has at the start, and that the control translates.
    private static IEnumerable<ShownText> OfTheControls()
    {
        const string Control = "start text of a control";

        yield return new ShownText(new ComboBoxPath().FileTypeName, Control, nameof(ComboBoxPath));
        yield return new ShownText(new ComboBoxAssetPath().FileTypeName, Control, nameof(ComboBoxAssetPath));
        yield return new ShownText(new TextBoxSearch().PlaceholderText, Control, nameof(TextBoxSearch));
    }

    private static IEnumerable<ShownText> OfTheTables(ShortcutTable shortcuts)
    {
        const string Table = "table of the Studio";

        foreach (var place in shortcuts.Keyboard.Places)
        {
            yield return new ShownText(place.Name, Table, nameof(ShortcutKeyboard));
            foreach (var column in place.Columns)
                yield return new ShownText(column.Title, Table, nameof(ShortcutKeyboard));
        }

        foreach (var scope in shortcuts.Scopes)
        {
            yield return new ShownText(scope.Heading, Table, nameof(ShortcutCommands));
            foreach (var entry in scope.Entries)
            {
                yield return new ShownText(entry.Label, Table, nameof(ShortcutCommands));
                yield return new ShownText(ShortcutCommands.KeyLabelOf(entry.Name), Table, nameof(ShortcutCommands));
            }
        }

        foreach (var category in Enum.GetValues<TreeCategory>())
        {
            yield return new ShownText(TreeCategories.Label(category, 1), Table, nameof(TreeCategories));
            yield return new ShownText(TreeCategories.Label(category, 2), Table, nameof(TreeCategories));
        }

        foreach (var kind in TreeKinds.All)
        {
            yield return new ShownText(kind.Label, Table, nameof(TreeKinds));
            yield return new ShownText(kind.LabelInText, Table, nameof(TreeKinds));
        }

        foreach (var choice in PanelChoice.All)
            yield return new ShownText(choice.Name, Table, nameof(PanelChoice));

        foreach (var category in new[] { typeof(FilterCategory), typeof(SourceCategory), typeof(ModulatorCategory) })
        {
            foreach (var name in Enum.GetNames(category))
                yield return new ShownText(name, Table, category.Name);
        }

        // The button shows the text of the value, and its tooltip the name.
        foreach (var channel in Enum.GetValues<PreviewChannel>())
        {
            yield return new ShownText(TextOf(channel), Table, nameof(PreviewChannel));
            yield return new ShownText(channel.ToString(), Table, nameof(PreviewChannel));
        }

        foreach (var guide in Enum.GetValues<PreviewGuide>())
            yield return new ShownText(TextOf(guide), Table, nameof(PreviewGuide));

        foreach (var source in Enum.GetValues<ProjectSource>())
            yield return new ShownText(TextOf(source), Table, nameof(ProjectSource));

        foreach (var gap in Enum.GetValues<PreviewGridGap>())
            yield return new ShownText(TextOf(gap), Table, nameof(PreviewGridGap));

        var connect = new SyncPhaseToConnectTextConverter();
        foreach (var phase in Enum.GetValues<SyncPhase>())
        {
            yield return new ShownText(SyncPhaseText.Of(phase), Table, nameof(SyncPhaseText));
            yield return new ShownText((string)connect.Convert(phase, typeof(string), null, CultureInfo.InvariantCulture), Table,
                nameof(SyncPhaseToConnectTextConverter));
        }
    }
}
