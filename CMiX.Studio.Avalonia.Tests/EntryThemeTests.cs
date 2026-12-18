// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;
using CMiX.Studio.Avalonia.Tests.Support;

namespace CMiX.Studio.Avalonia.Tests
{
    // An entry of a popup says that it is an entry: its theme derives from Entry, and a theme of its BasedOn chain sets PopupPressDrag.IsEntry.
    // PopupPressDrag picks only such an entry on the release, and PopupAnchoring puts a BesideEntry card at the first one.
    public class EntryThemeTests
    {
        // The start of the key of every theme of an entry kind that a popup holds.
        private static readonly string[] EntryKinds = { "MenuItem", "ButtonItem", "ContentControlEntry", "ComboBoxItem", "ListBoxItem" };

        private static readonly string[] EntryRoots = { "Entry", "EntryWithContent" };

        // A theme key and why it is not an entry of a popup. The test fails for an entry that is an entry of a popup now.
        private static readonly (string Key, string Reason)[] Allowed =
        {
            ("ListBoxItemBasic", "The entry of ListBoxEditable. The list is in a panel, not in a popup."),
            ("ListBoxItemComposable", "The entry of ListComposable. The list is in the inspector, not in a popup."),
            ("ListBoxItemComposableBorder", "A Border of the entry of ListComposable, not an entry."),
            ("ListBoxItemInline", "A joined button of ListBoxInline, not a row of a popup."),
            ("ListBoxItemInlineIcon", "A joined icon button of ListBoxInlineIcons, not a row of a popup."),
            ("MenuItemTop", "A top item of the menu bar. The bar is not in a popup."),
        };

        private static readonly Regex Comment = new("<!--.*?-->", RegexOptions.Singleline | RegexOptions.Compiled);
        private static readonly Regex Theme = new(@"<ControlTheme\b([^>]*?)(/?)>", RegexOptions.Singleline | RegexOptions.Compiled);
        private static readonly Regex Key = new(@"\bx:Key\s*=\s*""([^""]*)""", RegexOptions.Compiled);
        private static readonly Regex BasedOn = new(@"\bBasedOn\s*=\s*""([^""]*)""", RegexOptions.Compiled);
        private static readonly Regex TypeKey = new(@"^\{x:Type\s+(?:\w+:)?(\w+)\s*\}$", RegexOptions.Compiled);
        private static readonly Regex ResourceKey = new(@"^\{\s*(?:StaticResource|DynamicResource)\s+(.+)\}$", RegexOptions.Compiled);
        private static readonly Regex SetsIsEntry = new(@"Property\s*=\s*""ui:PopupPressDrag\.IsEntry""\s+Value\s*=\s*""True""", RegexOptions.Compiled);

        private sealed record ThemeEntry(string Key, string? BasedOn, bool SetsIsEntry);

        // A key of a type, {x:Type ComboBoxItem}, is the name of the type.
        private static string Keyname(string key)
        {
            var type = TypeKey.Match(key.Trim());
            if (type.Success)
                return type.Groups[1].Value;
            return key.Trim();
        }

        private static string? BasedOnname(string? value)
        {
            if (value is null)
                return null;

            var resource = ResourceKey.Match(value.Trim());
            if (resource.Success)
                return Keyname(resource.Groups[1].Value);
            return Keyname(value);
        }

        private static List<ThemeEntry> Themes()
        {
            var themes = new List<ThemeEntry>();
            foreach (var file in SourceTree.AxamlFiles())
            {
                var text = Comment.Replace(File.ReadAllText(file), match => new string(' ', match.Length));
                foreach (Match match in Theme.Matches(text))
                {
                    var key = Key.Match(match.Groups[1].Value);
                    if (!key.Success)
                        continue;

                    var body = string.Empty;
                    if (match.Groups[2].Value.Length == 0)
                    {
                        var end = text.IndexOf("</ControlTheme>", match.Index, StringComparison.Ordinal);
                        body = text.Substring(match.Index, end - match.Index);
                    }

                    var basedOn = BasedOn.Match(match.Groups[1].Value);
                    themes.Add(new ThemeEntry(Keyname(key.Groups[1].Value), basedOn.Success ? BasedOnname(basedOn.Groups[1].Value) : null, SetsIsEntry.IsMatch(body)));
                }
            }

            return themes;
        }

        private static bool IsEntryKind(string key) => EntryKinds.Any(kind => key.StartsWith(kind, StringComparison.Ordinal));

        // The theme derives from Entry or EntryWithContent, and a theme of its chain sets IsEntry.
        private static bool IsEntry(ThemeEntry theme, IReadOnlyDictionary<string, ThemeEntry> byKey)
        {
            var setsIsEntry = false;
            var reachesRoot = false;
            var current = theme;
            var seen = new HashSet<string>();
            while (current is not null && seen.Add(current.Key))
            {
                setsIsEntry |= current.SetsIsEntry;
                if (EntryRoots.Contains(current.Key))
                    reachesRoot = true;

                current = current.BasedOn is not null && byKey.TryGetValue(current.BasedOn, out var next) ? next : null;
            }

            return reachesRoot && setsIsEntry;
        }

        private static List<string> Breaks()
        {
            var themes = Themes();
            var byKey = themes.GroupBy(theme => theme.Key).ToDictionary(group => group.Key, group => group.First());
            return themes.Where(theme => IsEntryKind(theme.Key) && !IsEntry(theme, byKey)).Select(theme => theme.Key).Distinct().ToList();
        }

        [Fact]
        public void ControlTheme_EveryEntryOfAPopup_DerivesFromEntryAndSetsIsEntry()
        {
            var allowed = Allowed.Select(entry => entry.Key).ToHashSet();
            var breaks = Breaks().Where(key => !allowed.Contains(key)).ToList();

            Assert.True(breaks.Count == 0, "These entry themes do not derive from Entry or set no PopupPressDrag.IsEntry: " + string.Join(", ", breaks));
        }

        [Fact]
        public void Allowed_EveryEntry_IsStillnoEntry()
        {
            var breaks = Breaks();
            var stale = Allowed.Select(entry => entry.Key).Where(key => !breaks.Contains(key)).ToList();

            Assert.True(stale.Count == 0, "Remove these entries from Allowed: " + string.Join(", ", stale));
        }
    }
}
