// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Themes;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.Studio.Avalonia.ViewModels.Tree;
using CMiX.Studio.Avalonia.Views.Controls;
using CMiX.Studio.Avalonia.Views.Controls.Tree;
using CMiX.Studio.Avalonia.Views;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Search;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Support
{
    // The reads of the look of the tree: parts, colors and theme tokens.
    internal static class TreeLook
    {
        public static Border Named(Control root, string name) => root.GetVisualDescendants().OfType<Border>().First(border => border.Name == name);

        // ColorOf fails on a brush that is not solid. FillOf gives Transparent for it, because a fill can be empty.
        public static Color ColorOf(IBrush? brush) => Assert.IsAssignableFrom<ISolidColorBrush>(brush).Color;

        public static Color FillOf(IBrush? brush) => brush is ISolidColorBrush solid ? solid.Color : Colors.Transparent;

        public static Color Token(string key) => ColorOf((IBrush)Application.Current!.FindResource(key)!);

        public static double TokenSize(string key) => (double)Application.Current!.FindResource(key)!;

        public static Thickness TokenThickness(string key) => (Thickness)Application.Current!.FindResource(key)!;

        public static Color IconOf(RowTree row) =>
            ColorOf(row.GetVisualDescendants().OfType<AppIcon>().First(icon => icon.Name == "PART_KindIcon").Foreground);

        public static Control NameOf(RowTree row) => row.NameText;

        public static Color TextOf(RowTree row) => ColorOf(row.NameText.Foreground);

        public static TreeKindColors KindOf(TreeNode node) => CategoryPalette.FromApplication().ForListTree(node.Category!.Value, node.ComposableDepth);

        public static Button ClearButtonOf(TextBoxSearchTree box) =>
            box.Field.GetVisualDescendants().OfType<Button>().First(button => button.Name == TextBoxSearch.ClearPartName);
    }
}
