using System.Text.RegularExpressions;
using Xunit;
using CMiX.Studio.Avalonia.Tests.Support;

namespace CMiX.Studio.Avalonia.Tests
{
    // A menu takes the CMiX theme of its type, so no view names a menu theme. A new popup must not get its own look.
    public class PopupThemeGuardTests
    {
        private static readonly Regex Comment = new("<!--.*?-->", RegexOptions.Singleline);

        // Opening tags only. The lookahead skips property elements such as ContextMenu.Items and the tag MenuItem.
        private static readonly Regex Tag = new(@"<(ContextMenu|Menu|Flyout|MenuFlyout)(?![.\w])((?:""[^""]*""|[^>""])*)>");

        // The attribute Theme, not ItemContainerTheme or FlyoutPresenterTheme.
        private static readonly Regex OwnTheme = new(@"(?<![\w.])Theme\s*=");

        // A flyout whose content has its own frame uses FlyoutPresenterCard.
        private static readonly Regex FlyoutPresenterCard = new(@"FlyoutPresenterTheme\s*=\s*""[^""]*FlyoutPresenterCard[^""]*""");

        // The keys of the menu, item, tab and splitter themes before they became the themes of their types.
        private static readonly Regex OldThemeKey = new(@"\b(ContextMenuDefault|MenuDefault|MenuFlyoutPresenterDefault|ListBoxItemCMiX|ComboBoxItemCMiX|TabItemCMiX|GridSplitterCMiX)\b");

        [Fact]
        public void Scan_EveryMenuAndFlyoutInTheAxaml_TakesTheThemeOfItsType()
        {
            var violations = new List<string>();
            var tagCount = 0;

            foreach (var file in SourceTree.AxamlFiles())
            {
                var text = Comment.Replace(File.ReadAllText(file), "");

                foreach (Match match in Tag.Matches(text))
                {
                    tagCount++;
                    var name = match.Groups[1].Value;
                    var attributes = match.Groups[2].Value;

                    if (name == "Flyout")
                    {
                        if (!FlyoutPresenterCard.IsMatch(attributes))
                            violations.Add($"{SourceTree.Relative(file)}: Flyout has no FlyoutPresenterCard");
                    }
                    else if (name == "MenuFlyout")
                    {
                        if (attributes.Contains("FlyoutPresenterTheme"))
                            violations.Add($"{SourceTree.Relative(file)}: MenuFlyout names a presenter theme");
                    }
                    else if (OwnTheme.IsMatch(attributes))
                    {
                        violations.Add($"{SourceTree.Relative(file)}: {name} names a theme");
                    }
                }
            }

            // The AXAML has the menu bar, two menu flyouts (the modulator assign menu and Resolve Sync) and the About card.
            // The menus of the editors, the color selector too, are built in code (ValueMenu).
            Assert.True(tagCount >= 4, $"The scan found only {tagCount} tags. The scan is broken.");
            Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
        }

        [Fact]
        public void Scan_TheAxamlAndTheCSharp_NameNoOldThemeKey()
        {
            var violations = SourceTree.AxamlFiles().Concat(SourceTree.CSharpFiles())
                .Where(file => OldThemeKey.IsMatch(File.ReadAllText(file)))
                .Select(SourceTree.Relative)
                .ToList();

            Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
        }
    }
}
