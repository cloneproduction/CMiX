// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;
using Xunit.Abstractions;

namespace CMiX.Studio.Avalonia.Tests
{
    // A file holds one top-level type, with the name of the file. The name of the file is the part before the first dot,
    // so Foo.axaml.cs and Foo.Properties.cs are files of Foo. A nested type is allowed.
    // The test reads the C# text: it removes the comments and the strings, and follows the braces.
    public class OneTypePerFileTests
    {
        private enum Scope { Namespace, Type, Other }

        private sealed record Hit(string File, string Type);

        private sealed class FileScan
        {
            public FileScan(string file)
            {
                File = file;
            }

            public string File { get; }
            public List<string> TopLevel { get; } = new();
            public int NestedNotPrivate { get; set; }
            public bool Broken { get; set; }
        }

        private static readonly Regex Declaration = new(
            @"\b(?:record\s+(?:struct|class)|record|class|struct|interface|enum)\s+(?!where\b)(@?[A-Za-z_]\w*)", RegexOptions.Compiled);

        private static readonly Regex DelegateDeclaration = new(
            @"\bdelegate\s+(?!\()[\w.<>\[\],?\s]+?\s(@?[A-Za-z_]\w*)\s*(?:<[^<>()]*>)?\s*\(", RegexOptions.Compiled);

        private static readonly Regex BracedNamespace = new(@"\bnamespace\s+[\w.]+\s*\{", RegexOptions.Compiled);

        private static readonly Regex AccessModifier = new(@"\b(public|internal|protected|private)\b", RegexOptions.Compiled);

        private static readonly string[] GeneratedEndings = { ".g.cs", ".g.i.cs", "AssemblyInfo.cs" };

        // A file (its path), a type that is not the type of the file, and the step that moves the type to its own file.
        // Take an entry out when the type has its own file. The test fails for an entry that no longer matches anything.
        private static readonly (string File, string Type, string Reason)[] Allowed =
        {
            ("CMiX.UI/Controls/Collection/PickerGroup.cs", "PickerItem", "Step 3.2"),
            ("CMiX.UI/Controls/Collection/PickerGroup.cs", "PickerPickedEventArgs", "Step 3.2"),
            ("CMiX.UI/Controls/Collection/PickerKeys.cs", "IPickerRows", "Step 3.2"),
            ("CMiX.UI/Controls/Path/ComboBoxPath.axaml.cs", "PathEventArgs", "Step 3.2"),
            ("CMiX.UI/Popups/PopupPlacement.cs", "PlacementRequest", "Step 3.2"),
            ("CMiX.UI/Popups/PopupPlacement.cs", "PlacementResult", "Step 3.2"),
            ("CMiX.UI/Popups/PopupPlacement.cs", "PopupSide", "Step 3.2"),
            ("CMiX.Studio.Avalonia/Themes/CategoryPalette.cs", "CategoryTone", "Step 3.3"),
            ("CMiX.Studio.Avalonia/Themes/CategoryPalette.cs", "ToneRole", "Step 3.3"),
            ("CMiX.Studio.Avalonia/ViewModels/PanelChoice.cs", "AssetsPanelChoice", "Step 3.4"),
            ("CMiX.Studio.Avalonia/ViewModels/PanelChoice.cs", "InspectorPanelChoice", "Step 3.4"),
            ("CMiX.Studio.Avalonia/ViewModels/PanelChoice.cs", "SettingsPanelChoice", "Step 3.4"),
            ("CMiX.Studio.Avalonia/ViewModels/PanelChoice.cs", "TabsPanelChoice", "Step 3.4"),
            ("CMiX.Studio.Avalonia/ViewModels/PanelChoice.cs", "TreePanelChoice", "Step 3.4"),
            ("CMiX.Studio.Avalonia/ViewModels/ShortcutSettings.cs", "ShortcutRow", "Step 3.4"),
            ("CMiX.Studio.Avalonia/ViewModels/ShortcutSettings.cs", "ShortcutScope", "Step 3.4"),
            ("CMiX.Studio.Avalonia/ViewModels/Tree/TreeCategory.cs", "TreeCategories", "Step 3.4"),
            ("CMiX.Studio.Avalonia/ViewModels/Tree/TreeDrop.cs", "DropBlockMove", "Step 3.4"),
            ("CMiX.Studio.Avalonia/ViewModels/Tree/TreeDrop.cs", "DropMove", "Step 3.4"),
            ("CMiX.Studio.Avalonia/ViewModels/Tree/TreeDrop.cs", "DropRefusal", "Step 3.4"),
            ("CMiX.Studio.Avalonia/ViewModels/Tree/TreeDropService.cs", "DropOutcome", "Step 3.3"),
            ("CMiX.Studio.Avalonia/ViewModels/Tree/TreeDropService.cs", "DropPlace", "Step 3.3"),
            ("CMiX.Studio.Avalonia/ViewModels/Tree/TreeDropService.cs", "DropPosition", "Step 3.3"),
            ("CMiX.Studio.Avalonia/ViewModels/Tree/TreeDropSlots.cs", "DropSlot", "Step 3.4"),
            ("CMiX.Studio.Avalonia/ViewModels/Tree/TreeGroup.cs", "CamerasGroup", "Step 3.4"),
            ("CMiX.Studio.Avalonia/ViewModels/Tree/TreeGroup.cs", "CompositionsGroup", "Step 3.4"),
            ("CMiX.Studio.Avalonia/ViewModels/Tree/TreeGroup.cs", "EntitiesGroup", "Step 3.4"),
            ("CMiX.Studio.Avalonia/ViewModels/Tree/TreeGroup.cs", "FiltersGroup", "Step 3.4"),
            ("CMiX.Studio.Avalonia/ViewModels/Tree/TreeGroup.cs", "LayerGroup", "Step 3.4"),
            ("CMiX.Studio.Avalonia/ViewModels/Tree/TreeGroup.cs", "LayersGroup", "Step 3.4"),
            ("CMiX.Studio.Avalonia/ViewModels/Tree/TreeGroup.cs", "LightsGroup", "Step 3.4"),
            ("CMiX.Studio.Avalonia/ViewModels/Tree/TreeGroup.cs", "ModifiersGroup", "Step 3.4"),
            ("CMiX.Studio.Avalonia/ViewModels/Tree/TreeGroup.cs", "StructureGroup", "Step 3.4"),
            ("CMiX.Studio.Avalonia/ViewModels/Tree/TreeGroup.cs", "TexturesGroup", "Step 3.4"),
            ("CMiX.Studio.Avalonia/Views/Dialogs/MessageDialogOptions.cs", "MessageDialogButton", "Step 3.3"),
            ("CMiX.Studio.Avalonia/Views/Dialogs/MessageDialogOptions.cs", "MessageDialogResult", "Step 3.3"),
            ("CMiX.Studio.Avalonia/Views/Managers/RowMenuAdd.cs", "AddMenuRow", "Step 3.3"),
            ("CMiX.Studio.Avalonia/Views/Tree/TreeKeyHints.cs", "TreeHintMode", "Step 3.3"),
            ("CMiX.Studio.Avalonia/Views/Tree/TreeRowBrush.cs", "TreeRowBrushRole", "Step 3.3"),
            ("CMiX.Core/Assets/AssetTypes.cs", "AssetKind", "Step 3.5"),
            ("CMiX.Core/ManagerIDs.cs", "OutputMappingSlotFieldIds", "Step 3.5"),
            ("CMiX.Core/Modulation/Modulators/AddressedOutput.cs", "IAddressedOutput", "Step 3.5"),
            ("CMiX.Core/Modulation/Modulators/ModulatorOutput.cs", "IModulatorOutput", "Step 3.5"),
            ("CMiX.Core/Networking/ISyncStore.cs", "PeerInfo", "Step 3.5"),
            ("CMiX.Core/Networking/ISyncStore.cs", "Snapshot", "Step 3.5"),
            ("CMiX.Core/Networking/ISyncStore.cs", "StreamEntry", "Step 3.5"),
            ("CMiX.Core/Networking/MessageEventArgs.cs", "MessageAppliedEventArgs", "Step 3.5"),
            ("CMiX.Core/Networking/MessageEventArgs.cs", "MessageSentEventArgs", "Step 3.5"),
            ("CMiX.Core/Networking/Messages/Messages.cs", "MessageAddItem", "Step 3.5"),
            ("CMiX.Core/Networking/Messages/Messages.cs", "MessageClearSelection", "Step 3.5"),
            ("CMiX.Core/Networking/Messages/Messages.cs", "MessageMoveItem", "Step 3.5"),
            ("CMiX.Core/Networking/Messages/Messages.cs", "MessageOnClick", "Step 3.5"),
            ("CMiX.Core/Networking/Messages/Messages.cs", "MessageProjectSnapshot", "Step 3.5"),
            ("CMiX.Core/Networking/Messages/Messages.cs", "MessageRemoveItem", "Step 3.5"),
            ("CMiX.Core/Networking/Messages/Messages.cs", "MessageSelectItem", "Step 3.5"),
            ("CMiX.Core/Networking/Messages/Messages.cs", "MessageValueChanged", "Step 3.5"),
            ("CMiX.Core/Networking/Presence.cs", "PresenceTick", "Step 3.5"),
            ("CMiX.Core/Processors/AssetListProcessor.cs", "AssetEntry", "Step 3.5"),
        };

        private readonly ITestOutputHelper output;

        public OneTypePerFileTests(ITestOutputHelper output)
        {
            this.output = output;
        }

        private static string Relative(string file) => SourceTree.Relative(file).Replace('\\', '/');

        private static string TypeOfFile(string file)
        {
            var name = Path.GetFileName(file);
            return name.Substring(0, name.IndexOf('.'));
        }

        private static List<FileScan> ScanAll() =>
            SourceTree.CSharpFiles()
                .Where(f => !GeneratedEndings.Any(ending => f.EndsWith(ending, StringComparison.Ordinal)))
                .Select(f => Scan(Relative(f), File.ReadAllText(f)))
                .ToList();

        private static List<Hit> Hits(IEnumerable<FileScan> scans) =>
            scans.SelectMany(scan => scan.TopLevel
                    .Where(type => type != TypeOfFile(scan.File))
                    .Distinct()
                    .Select(type => new Hit(scan.File, type)))
                .ToList();

        private static bool IsAllowed(Hit hit) => Allowed.Any(a => a.File == hit.File && a.Type == hit.Type);

        private static FileScan Scan(string file, string source)
        {
            var scan = new FileScan(file);
            var text = Code(source);

            var declarations = new Dictionary<int, string>();
            var opensBody = new HashSet<int>();
            foreach (Match match in Declaration.Matches(text))
            {
                declarations[match.Index] = match.Groups[1].Value.TrimStart('@');
                opensBody.Add(match.Index);
            }
            foreach (Match match in DelegateDeclaration.Matches(text))
                declarations[match.Index] = match.Groups[1].Value.TrimStart('@');
            var namespaces = new HashSet<int>(BracedNamespace.Matches(text).Select(m => m.Index));

            var scopes = new Stack<Scope>();
            var nextBrace = Scope.Other;

            for (var i = 0; i < text.Length; i++)
            {
                if (namespaces.Contains(i))
                    nextBrace = Scope.Namespace;

                if (declarations.TryGetValue(i, out var name))
                {
                    if (scopes.All(s => s == Scope.Namespace))
                        scan.TopLevel.Add(name);
                    else if (scopes.All(s => s != Scope.Other) && !IsPrivate(text, i))
                        scan.NestedNotPrivate++;

                    if (opensBody.Contains(i))
                        nextBrace = Scope.Type;
                }

                switch (text[i])
                {
                    case '{':
                        scopes.Push(nextBrace);
                        nextBrace = Scope.Other;
                        break;
                    case ';':
                        nextBrace = Scope.Other;
                        break;
                    case '}':
                        if (scopes.Count == 0)
                        {
                            scan.Broken = true;
                            return scan;
                        }
                        scopes.Pop();
                        break;
                }
            }

            scan.Broken = scopes.Count != 0;
            return scan;
        }

        // A nested type without an access modifier is private.
        private static bool IsPrivate(string text, int declaration)
        {
            var start = text.LastIndexOfAny(new[] { ';', '{', '}' }, declaration - 1) + 1;
            var modifiers = AccessModifier.Matches(text.Substring(start, declaration - start)).Select(m => m.Value).ToList();

            if (modifiers.Count == 0)
                return true;

            return modifiers.SequenceEqual(new[] { "private" });
        }

        // The source with spaces in place of the comments, the strings, the characters and the preprocessor lines.
        // The line breaks stay, so the positions do not move.
        private static string Code(string source)
        {
            var text = source.ToCharArray();
            var i = 0;

            while (i < source.Length)
            {
                var end = i;

                if (StartsWith(source, i, "//") || IsPreprocessorLine(source, i))
                    end = LineEnd(source, i);
                else if (StartsWith(source, i, "/*"))
                    end = IndexAfter(source, "*/", i + 2);
                else if (source[i] == '\'')
                    end = CharEnd(source, i);
                else if (IsStringStart(source, i))
                    end = StringEnd(source, i);

                if (end == i)
                {
                    i++;
                    continue;
                }

                for (var j = i; j < end; j++)
                {
                    if (text[j] != '\n' && text[j] != '\r')
                        text[j] = ' ';
                }

                i = end;
            }

            return new string(text);
        }

        private static bool StartsWith(string source, int index, string value) =>
            string.CompareOrdinal(source, index, value, 0, value.Length) == 0;

        private static int LineEnd(string source, int index)
        {
            var end = source.IndexOf('\n', index);
            if (end < 0)
                return source.Length;

            return end;
        }

        private static int IndexAfter(string source, string value, int index)
        {
            var found = source.IndexOf(value, index, StringComparison.Ordinal);
            if (found < 0)
                return source.Length;

            return found + value.Length;
        }

        private static bool IsPreprocessorLine(string source, int index)
        {
            if (source[index] != '#')
                return false;

            var lineStart = source.LastIndexOf('\n', Math.Max(index - 1, 0)) + 1;
            return source.Substring(lineStart, index - lineStart).Trim().Length == 0;
        }

        private static int CharEnd(string source, int index)
        {
            var j = index + 1;
            if (j < source.Length && source[j] == '\\')
                j++;
            j++;

            while (j < source.Length && source[j] != '\'' && source[j] != '\n')
                j++;

            return Math.Min(j + 1, source.Length);
        }

        // A string starts with a quote, after an optional prefix of $ and @.
        private static bool IsStringStart(string source, int index)
        {
            var j = index;
            while (j < source.Length && (source[j] == '$' || source[j] == '@'))
                j++;

            return j < source.Length && source[j] == '"';
        }

        private static int StringEnd(string source, int index)
        {
            var quote = index;
            while (source[quote] != '"')
                quote++;

            var prefix = source.Substring(index, quote - index);
            var interpolated = prefix.Contains('$');
            var verbatim = prefix.Contains('@');

            var quotes = 0;
            while (quote + quotes < source.Length && source[quote + quotes] == '"')
                quotes++;

            if (quotes >= 3)
                return IndexAfter(source, new string('"', quotes), quote + quotes);

            var j = quote + 1;
            while (j < source.Length)
            {
                var c = source[j];

                if (verbatim && c == '"' && j + 1 < source.Length && source[j + 1] == '"')
                    j += 2;
                else if (c == '"')
                    return j + 1;
                else if (!verbatim && c == '\\')
                    j += 2;
                else if (!verbatim && c == '\n')
                    return j;
                else if (interpolated && c == '{' && j + 1 < source.Length && source[j + 1] == '{')
                    j += 2;
                else if (interpolated && c == '{')
                    j = HoleEnd(source, j);
                else
                    j++;
            }

            return source.Length;
        }

        // The code of an interpolation hole, which can hold strings and braces of its own.
        private static int HoleEnd(string source, int index)
        {
            var depth = 1;
            var j = index + 1;

            while (j < source.Length)
            {
                if (source[j] == '\'')
                    j = CharEnd(source, j);
                else if (IsStringStart(source, j))
                    j = StringEnd(source, j);
                else
                {
                    if (source[j] == '{')
                        depth++;
                    else if (source[j] == '}')
                        depth--;
                    j++;

                    if (depth == 0)
                        return j;
                }
            }

            return source.Length;
        }

        [Fact]
        public void Scan_TypesNotInTheList_AreNotFound()
        {
            var scans = ScanAll();
            var broken = scans.Where(s => s.Broken).Select(s => s.File).ToList();
            var wrong = Hits(scans).Where(h => !IsAllowed(h)).Select(h => $"{h.Type} in {h.File}").ToList();

            output.WriteLine($"{scans.Sum(s => s.NestedNotPrivate)} nested types are not private.");

            Assert.True(scans.Count > 100, "The scan found too few files. The scan is broken.");
            Assert.True(broken.Count == 0, "The braces of these files do not match. The scan is broken:" + Environment.NewLine + string.Join(Environment.NewLine, broken));
            Assert.True(wrong.Count == 0,
                "Move each type to a file with its name, or add it to the list with its reason:" + Environment.NewLine + string.Join(Environment.NewLine, wrong));
        }

        [Fact]
        public void Allowed_EveryEntry_IsStillInTheFiles()
        {
            var hits = Hits(ScanAll());
            var stale = Allowed
                .Where(a => !hits.Any(h => h.File == a.File && h.Type == a.Type))
                .Select(a => $"{a.Type} in {a.File}")
                .ToList();

            Assert.True(stale.Count == 0, "Take these out of the list, they are gone from the files:" + Environment.NewLine + string.Join(Environment.NewLine, stale));
        }

        [Fact]
        public void Scan_TheFilesOfTheRule_FindTheirSecondTypes()
        {
            var scans = ScanAll();

            Assert.Contains("PopupSide", scans.Single(s => s.File == "CMiX.UI/Popups/PopupPlacement.cs").TopLevel);
            Assert.Equal(10, Hits(scans).Count(h => h.File == "CMiX.Studio.Avalonia/ViewModels/Tree/TreeGroup.cs"));
        }
    }
}
