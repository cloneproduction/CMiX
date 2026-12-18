using System.Text.RegularExpressions;
using Xunit;
using CMiX.UI.Popups.Input;
using CMiX.UI.Popups.Placement;
using CMiX.Studio.Avalonia.Tests.Support;

namespace CMiX.Studio.Avalonia.Tests
{
    // Every Popup in the AXAML is opened by a toggle button through TogglePopup.Toggle. A new popup must not wire itself by hand.
    // The popups in the Themes folder are parts of control templates, such as the drop-down of a ComboBox. The control opens them.
    // Every Popup, Flyout, MenuFlyout and ContextMenu opens at a place of PopupAnchoring. Only the shared parts make a popup in code.
    // Only CMiX.UI/Popups sets the placement and the offsets of a popup. Tooltips are not popups here.
    public class PopupWiringGuardTests
    {
        private static readonly Regex Comment = new("<!--.*?-->", RegexOptions.Singleline);
        private static readonly Regex LineComment = new("//.*");

        // Opening tags of Popup only. The lookahead skips property elements such as Popup.Child and names such as PopupFrame.
        private static readonly Regex Tag = new(@"<Popup(?![.\w])((?:""[^""]*""|[^>""])*)>");

        // Opening tags of every popup host. The lookahead skips property elements such as ContextMenu.Items.
        private static readonly Regex HostTag = new(@"<(Popup|Flyout|MenuFlyout|ContextMenu)(?![.\w])((?:""[^""]*""|[^>""])*)>");
        private static readonly Regex NameAttribute = new(@"(?<![\w.])(?:x:)?Name\s*=\s*""([^""]*)""");
        private static readonly Regex PlaceAttribute = new(@"(?<![\w.])(?:\w+:)?(?:TogglePopup\.Toggle|PopupAnchoring\.Place)\s*=");
        private static readonly Regex PlaceSetter = new(@"Property\s*=\s*""(?:\w+:)?PopupAnchoring\.Place""");

        // Opening and closing tags of ControlTheme. Group 1 is the slash of a closing tag.
        private static readonly Regex ThemeTag = new(@"<(/?)ControlTheme(?![.\w])((?:""[^""]*""|[^>""])*)>");
        private static readonly Regex ThemeKey = new(@"x:Key\s*=\s*""([^""]*)""");
        private static readonly Regex ThemeBase = new(@"BasedOn\s*=\s*""\{(?:Static|Dynamic)Resource\s+([^""]+)\}""");

        // A popup host made with new, or a field or a local of a host type made with a target-typed new.
        private static readonly Regex NewHost = new(@"\bnew\s+(?:Popup|Flyout|MenuFlyout|ContextMenu)\s*[({]|\b(?:Popup|Flyout|MenuFlyout|ContextMenu)\s+\w+\s*=\s*new\s*\(");

        private static readonly Regex PlacementInCSharp = new(
            @"(?<![\w]|ToolTip\.)(?:Placement|HorizontalOffset|VerticalOffset)\s*=(?![=>])|\b(?:Popup|PopupFlyoutBase|Flyout|MenuFlyout|ContextMenu)\.(?:Placement|HorizontalOffset|VerticalOffset)Property\b");
        private static readonly Regex PlacementAttribute = new(@"(?<![\w.:])(?:Placement|HorizontalOffset|VerticalOffset)\s*=\s*""");
        private static readonly Regex PlacementSetter = new(
            @"Property\s*=\s*""(?:(?:Popup|PopupFlyoutBase|Flyout|MenuFlyout|ContextMenu)\.)?(?:Placement|HorizontalOffset|VerticalOffset)""");

        // A button that anchors a popup in code. Group 1 is the argument.
        private static readonly Regex ButtonAnchor = new(@"\bPopupAnchor\.Button\(\s*([^()]*?)\s*\)");

        // The opening tag of an element. Group 1 is its attributes.
        private static readonly Regex ElementTag = new(@"<(?![/!?])[\w:.]+((?:""[^""]*""|[^>""])*)>");
        private static readonly Regex OpensAttribute = new(@"(?<![\w.])(?:\w+:)?PopupPressDrag\.Opens\s*=\s*""True""");

        // The shared parts that make a popup in code. ContextMenuTitled in CMiX.UI/Menus builds the context menus.
        private static readonly string[] HostOwners = { "CMiX.UI/Popups/", "CMiX.UI/Menus/", "CMiX.Studio.Avalonia/Views/Menus/PanelAdd.cs" };
        private const string PlacementOwner = "CMiX.UI/Popups/";

        // A file (the end of its path), the text of the finding, and why it stays. Take an entry out when the popup
        // uses the shared parts. The test fails for an entry that no longer matches anything.
        private static readonly (string File, string Text, string Reason)[] Allowed =
        {
            ("ListCardModifier.axaml.cs", "PopupAnchor.Button(button)", "The button is the add button of ListCard in CMiX.UI, which sets PopupPressDrag.Opens."),
        };

        // The number of the places that a scan looked at, and the findings of the scan before the Allowed list.
        private sealed class Scan
        {
            public int Count;
            public List<(string File, string Text)> Findings = new();
        }

        // A ControlTheme of a file: its key, the key of its base, its range in the text, and if a style in it sets a place.
        private sealed class Theme
        {
            public string Key = "";
            public string BaseKey = "";
            public int Start;
            public int End;
            public bool SetsPlace;
        }

        private static string Relative(string file) => SourceTree.Relative(file).Replace('\\', '/');

        private static string Normalized(string text) => Regex.Replace(text, @"\s+", " ").Trim();

        private static string WithoutComments(string text) => Comment.Replace(text, match => new string(' ', match.Length));

        private static bool IsAllowed((string File, string Text) finding) =>
            Allowed.Any(a => finding.File.EndsWith(a.File, StringComparison.Ordinal) && finding.Text == a.Text);

        private static List<string> NotAllowed(Scan scan) =>
            scan.Findings.Where(f => !IsAllowed(f)).Select(f => $"{f.Text} in {f.File}").ToList();

        private static List<Theme> ThemesOf(string text)
        {
            var themes = new List<Theme>();
            var open = new Stack<Theme>();

            foreach (Match match in ThemeTag.Matches(text))
            {
                if (match.Groups[1].Value == "/")
                {
                    var closed = open.Pop();
                    closed.End = match.Index;
                    closed.SetsPlace = PlaceSetter.IsMatch(text[closed.Start..closed.End]);
                    themes.Add(closed);
                    continue;
                }

                var attributes = match.Groups[2].Value;
                var theme = new Theme
                {
                    Key = Normalized(ThemeKey.Match(attributes).Groups[1].Value),
                    BaseKey = Normalized(ThemeBase.Match(attributes).Groups[1].Value),
                    Start = match.Index + match.Length,
                };

                if (attributes.TrimEnd().EndsWith("/", StringComparison.Ordinal))
                {
                    theme.End = theme.Start;
                    themes.Add(theme);
                }
                else
                {
                    open.Push(theme);
                }
            }

            return themes;
        }

        // A theme sets a place when one of its styles sets it, or when its base theme sets it.
        private static bool SetsPlace(Theme theme, ILookup<string, Theme> byKey, int depth)
        {
            if (theme.SetsPlace)
                return true;
            if (theme.BaseKey.Length == 0 || depth > 10)
                return false;

            return byKey[theme.BaseKey].Any(b => SetsPlace(b, byKey, depth + 1));
        }

        private static Scan HostsWithoutAPlace()
        {
            var scan = new Scan();
            var texts = SourceTree.AxamlFiles().ToDictionary(f => f, f => WithoutComments(File.ReadAllText(f)));
            var themes = texts.ToDictionary(t => t.Key, t => ThemesOf(t.Value));
            var byKey = themes.Values.SelectMany(t => t).Where(t => t.Key.Length > 0).ToLookup(t => t.Key);

            foreach (var (file, text) in texts)
            {
                foreach (Match match in HostTag.Matches(text))
                {
                    scan.Count++;
                    var attributes = match.Groups[2].Value;

                    if (PlaceAttribute.IsMatch(attributes))
                        continue;
                    if (themes[file].Any(t => t.Start <= match.Index && match.Index < t.End && SetsPlace(t, byKey, 0)))
                        continue;

                    var name = NameAttribute.Match(attributes);
                    var host = name.Success ? $"{match.Groups[1].Value}#{name.Groups[1].Value}" : match.Groups[1].Value;
                    scan.Findings.Add((Relative(file), host));
                }
            }

            return scan;
        }

        private static Scan NewHostsOutsideTheSharedParts()
        {
            var scan = new Scan();

            foreach (var file in SourceTree.CSharpFiles())
            {
                var text = LineComment.Replace(File.ReadAllText(file), "");
                var relative = Relative(file);

                foreach (Match match in NewHost.Matches(text))
                {
                    scan.Count++;
                    if (!HostOwners.Any(owner => relative.StartsWith(owner, StringComparison.Ordinal)))
                        scan.Findings.Add((relative, Normalized(match.Value)));
                }
            }

            return scan;
        }

        private static Scan PlacementsInTheAxaml()
        {
            var scan = new Scan();

            foreach (var file in SourceTree.AxamlFiles())
            {
                scan.Count++;
                var text = WithoutComments(File.ReadAllText(file));

                foreach (var match in PlacementAttribute.Matches(text).Concat(PlacementSetter.Matches(text)))
                    scan.Findings.Add((Relative(file), Normalized(match.Value)));
            }

            return scan;
        }

        private static Scan PlacementsInCSharp()
        {
            var scan = new Scan();

            foreach (var file in SourceTree.CSharpFiles())
            {
                var text = LineComment.Replace(File.ReadAllText(file), "");
                var relative = Relative(file);

                foreach (Match match in PlacementInCSharp.Matches(text))
                {
                    scan.Count++;
                    if (!relative.StartsWith(PlacementOwner, StringComparison.Ordinal))
                        scan.Findings.Add((relative, Normalized(match.Value)));
                }
            }

            return scan;
        }

        // Each PopupAnchor.Button(name) outside CMiX.UI/Popups. The element of that x:Name in the AXAML of the same view must set PopupPressDrag.Opens.
        private static Scan ButtonAnchorsWithoutOpens()
        {
            var scan = new Scan();

            foreach (var file in SourceTree.CSharpFiles())
            {
                var relative = Relative(file);
                if (relative.StartsWith(PlacementOwner, StringComparison.Ordinal))
                    continue;

                var text = LineComment.Replace(File.ReadAllText(file), "");
                var axaml = file.EndsWith(".axaml.cs", StringComparison.Ordinal) ? file[..^".cs".Length] : null;
                var view = axaml is not null && File.Exists(axaml) ? WithoutComments(File.ReadAllText(axaml)) : "";

                foreach (Match match in ButtonAnchor.Matches(text))
                {
                    scan.Count++;
                    var name = match.Groups[1].Value;
                    var tag = ElementTag.Matches(view)
                        .FirstOrDefault(t => NameAttribute.Match(t.Groups[1].Value) is { Success: true } n && n.Groups[1].Value == name);

                    if (tag is not null && OpensAttribute.IsMatch(tag.Groups[1].Value))
                        continue;

                    scan.Findings.Add((relative, Normalized(match.Value)));
                }
            }

            return scan;
        }

        [Fact]
        public void Scan_EveryButtonAnchorInCSharp_OpensOnThePress()
        {
            var scan = ButtonAnchorsWithoutOpens();
            var wrong = NotAllowed(scan);

            // The + of the tree opens the Add panel in code.
            Assert.True(scan.Count >= 1, $"The scan found only {scan.Count} button anchors. The scan is broken.");
            Assert.True(wrong.Count == 0,
                "Set ui:PopupPressDrag.Opens=\"True\" on the element of that x:Name in the AXAML of the view, or add the line to the list with its reason:"
                + Environment.NewLine + string.Join(Environment.NewLine, wrong));
        }

        [Fact]
        public void Scan_EveryPopupFlyoutAndContextMenuInTheAxaml_HasAPlace()
        {
            var scan = HostsWithoutAPlace();
            var wrong = NotAllowed(scan);

            // The views have menu flyouts. The themes of ComboBox, Menu and ContextMenu have three popups.
            Assert.True(scan.Count >= 6, $"The scan found only {scan.Count} tags. The scan is broken.");
            Assert.True(wrong.Count == 0,
                "Set a place with TogglePopup.Toggle or PopupAnchoring.Place, or add the popup to the list with its reason:"
                + Environment.NewLine + string.Join(Environment.NewLine, wrong));
        }

        // Each ToggleButtonPopup that holds a PanelAddTypes. Its tag must set the place UnderCursor.
        private static Scan AddMenuTogglesWithoutTheCursorPlace()
        {
            var scan = new Scan();
            var toggleTag = new Regex(@"<((?:\w+:)?ToggleButtonPopup)(?![.\w])((?:""[^""]*""|[^>""])*)(?<!/)>");
            var underCursor = new Regex(@"(?<![\w.])(?:\w+:)?PopupAnchoring\.Place\s*=\s*""UnderCursor""");

            foreach (var file in SourceTree.AxamlFiles())
            {
                var text = WithoutComments(File.ReadAllText(file));

                foreach (Match match in toggleTag.Matches(text))
                {
                    var end = text.IndexOf("</" + match.Groups[1].Value + ">", match.Index, StringComparison.Ordinal);
                    if (end < 0 || !text[match.Index..end].Contains("PanelAddTypes", StringComparison.Ordinal))
                        continue;

                    scan.Count++;
                    if (!underCursor.IsMatch(match.Groups[2].Value))
                        scan.Findings.Add((Relative(file), Normalized(match.Groups[2].Value)));
                }
            }

            return scan;
        }

        [Fact]
        public void Scan_EveryToggleOfAnAddMenu_OpensUnderCursor()
        {
            var scan = AddMenuTogglesWithoutTheCursorPlace();

            // Three toggles hold a PanelAddTypes: PanelMainTabs, TextureSlot and SelectorTexture.
            Assert.True(scan.Count >= 3, $"The scan found only {scan.Count} add menu toggles. The scan is broken.");
            Assert.True(scan.Findings.Count == 0,
                "Set ui:PopupAnchoring.Place=\"UnderCursor\" and ui:PopupTitle.Text on the toggle of an add menu:"
                + Environment.NewLine + string.Join(Environment.NewLine, scan.Findings.Select(f => $"{f.Text} in {f.File}")));
        }

        [Fact]
        public void Scan_NewPopupsInCSharp_AreOnlyInTheSharedParts()
        {
            var scan = NewHostsOutsideTheSharedParts();
            var wrong = NotAllowed(scan);

            // ContextMenuTitled makes the context menus. PanelAdd holds its flyout.
            Assert.True(scan.Count >= 2, $"The scan found only {scan.Count} popups made in code. The scan is broken.");
            Assert.True(wrong.Count == 0,
                "Open the popup with the shared parts of CMiX.UI/Popups and CMiX.UI/Menus, or add it to the list with its reason:"
                + Environment.NewLine + string.Join(Environment.NewLine, wrong));
        }

        [Fact]
        public void Scan_PlacementAndOffsetsInTheAxaml_AreNotSet()
        {
            var scan = PlacementsInTheAxaml();
            var wrong = NotAllowed(scan);

            // The Studio and CMiX.UI have more than 200 AXAML files.
            Assert.True(scan.Count >= 200, $"The scan read only {scan.Count} files. The scan is broken.");
            Assert.True(wrong.Count == 0,
                "Set PopupAnchoring.Place, not the placement or the offsets, or add the line to the list with its reason:"
                + Environment.NewLine + string.Join(Environment.NewLine, wrong));
        }

        [Fact]
        public void Scan_PlacementAndOffsetsInCSharp_AreSetOnlyInPopups()
        {
            var scan = PlacementsInCSharp();
            var wrong = NotAllowed(scan);

            // PopupAnchoring sets the placement of a Flyout, a ContextMenu and a Popup.
            Assert.True(scan.Count >= 3, $"The scan found only {scan.Count} placements. The scan is broken.");
            Assert.True(wrong.Count == 0,
                "Use PopupAnchoring, not the placement or the offsets, or add the line to the list with its reason:"
                + Environment.NewLine + string.Join(Environment.NewLine, wrong));
        }

        [Fact]
        public void Allowed_EveryEntry_IsStillFound()
        {
            var all = new[] { HostsWithoutAPlace(), NewHostsOutsideTheSharedParts(), PlacementsInTheAxaml(), PlacementsInCSharp(), ButtonAnchorsWithoutOpens() }
                .SelectMany(scan => scan.Findings)
                .ToList();
            var stale = Allowed
                .Where(a => !all.Any(f => f.File.EndsWith(a.File, StringComparison.Ordinal) && f.Text == a.Text))
                .Select(a => $"{a.Text} in {a.File}")
                .ToList();

            Assert.True(stale.Count == 0, "Take these out of the list, they are gone from the files:" + Environment.NewLine + string.Join(Environment.NewLine, stale));
        }

        [Fact]
        public void Scan_AViewOutsideThemes_HasNoPopupWrittenByHand()
        {
            var violations = new List<string>();
            var fileCount = 0;

            var themes = Path.DirectorySeparatorChar + "Themes" + Path.DirectorySeparatorChar;

            foreach (var file in SourceTree.AxamlFiles().Where(f => !f.Contains(themes)))
            {
                fileCount++;
                var text = Comment.Replace(File.ReadAllText(file), "");

                foreach (Match match in Tag.Matches(text))
                    violations.Add($"{SourceTree.Relative(file)}: a Popup is written by hand");
            }

            // The scan reads more than 150 files.
            Assert.True(fileCount >= 150, $"The scan read only {fileCount} files. The scan is broken.");
            Assert.True(violations.Count == 0,
                "A toggle that opens a dropdown is a ToggleButtonPopup. Write no Popup in a view."
                + Environment.NewLine + string.Join(Environment.NewLine, violations));
        }
    }
}
