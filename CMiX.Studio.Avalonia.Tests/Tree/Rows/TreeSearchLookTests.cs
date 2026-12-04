// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;
using CMiX.Core.Prefabs;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.ViewModels.Tree;
using CMiX.Studio.Avalonia.ViewModels.Tree.Nodes;
using CMiX.Studio.Avalonia.ViewModels.Tree.Rows;
using CMiX.Studio.Avalonia.Views.Controls;
using CMiX.Studio.Avalonia.Views.Panels;
using CMiX.Studio.Avalonia.Views;
using CMiX.UI.Controls.Texts;
using Xunit;
using EchoFilter = CMiX.Core.Texturing.Filters.Echo;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;
using static CMiX.Studio.Avalonia.Tests.Support.TreeLook;

namespace CMiX.Studio.Avalonia.Tests.Tree.Rows
{
    // The look of the rows during a search: a match keeps its look with its matched letters in the highlight, a parent shown for a match is dimmed.
    public class TreeSearchLookTests : IDisposable
    {
        // A with two layers and B with one. The first layer of A holds an Echo filter named Trail.
        private readonly Scene scene = CreateScene([2, 1], s =>
        {
            s.Layer.TextureModifierManager.AddItem(typeof(EchoFilter));
            ((IPrefab)s.Layer.TextureModifierManager.ManagerData.Items[0]).PrefabService.Name.Value = "Trail";
        });

        private readonly Window window;
        private readonly PanelProjectTree view;

        public TreeSearchLookTests()
        {
            scene.Tree.SelectedNode = null;
            var screen = TreeTestScreen.Show(scene.Tree, 400, 900);
            view = screen.View;
            window = screen.Window;
        }

        public void Dispose() => window.Close();

        private TreeNode Match => scene.All().Single(node => node.Item is EchoFilter);

        private TreeNode Layer => scene.LayerNodeOfA(0);

        private RowTree RowOf(TreeNode node) => Assert.IsType<RowTree>(view.Rows.RowOf(node));

        private static IEnumerable<ToggleButton> TogglesOf(RowTree row) =>
            row.Toggles.GetVisualDescendants().OfType<ToggleButton>().Where(toggle => toggle.IsEffectivelyVisible);

        private void Search(string text)
        {
            scene.Tree.SearchText = text;
            window.Settle();
        }

        private static TextBlockHighlighted ShownNameOf(RowTree row) =>
            row.GetVisualDescendants().OfType<TextBlockHighlighted>().First(text => text.IsEffectivelyVisible);

        private static string[] RunTextsOf(TextBlock text) => text.Inlines?.OfType<Run>().Select(run => run.Text ?? "").ToArray() ?? [];

        private static Run HighlightOf(TextBlockHighlighted text) => Assert.IsType<Run>(text.HighlightRun);

        [AvaloniaFact]
        public void Row_AMatch_DrawsTheMatchedLettersInTheHighlight()
        {
            Search("rai");
            var name = ShownNameOf(RowOf(Match));

            Assert.Equal("Trail", name.Text);
            Assert.Equal(new[] { "T", "rai", "l" }, RunTextsOf(name));
            Assert.Equal(Token("AccentHoverBrush"), ColorOf(HighlightOf(name).Foreground));
            Assert.All(name.Inlines!.OfType<Run>().Where(run => run != HighlightOf(name)),
                run => Assert.NotEqual(Token("AccentHoverBrush"), FillOf(run.Foreground)));
        }

        [AvaloniaFact]
        public void Row_AGroupMatch_DrawsTheMatchedLettersInTheHighlight()
        {
            var group = Scene.LayersOf(scene.NodeA);
            Search(group.Header.Substring(1, 3));
            var name = ShownNameOf(RowOf(group));

            Assert.Equal("textDisplay", name.Name);
            Assert.Equal(group.Header.Substring(1, 3), RunTextsOf(name)[1]);
            Assert.Equal(Token("AccentHoverBrush"), ColorOf(HighlightOf(name).Foreground));
        }

        [AvaloniaFact]
        public void Row_AMatchOnTheKindOnly_DrawsNoHighlight()
        {
            Search("Echo");

            Assert.True(Match.IsSearchMatch);
            Assert.Empty(RunTextsOf(ShownNameOf(RowOf(Match))));
        }

        [AvaloniaFact]
        public void Row_TheEndOfTheSearch_RemovesTheHighlight()
        {
            Search("rai");
            Search("");
            var name = ShownNameOf(RowOf(Match));

            Assert.Equal("Trail", name.Text);
            Assert.Empty(RunTextsOf(name));
        }

        [AvaloniaFact]
        public void DoubleClick_TheHighlightedLettersOfAMatch_RenamesItAndHighlightsTheNewName()
        {
            Search("Tra");
            var box = RowOf(Match).GetVisualDescendants().OfType<TextBoxEditable>().First(edit => edit.Name == "PART_Name");

            window.DoubleClick(box.TranslatePoint(new Point(10, box.Bounds.Height / 2), window)!.Value);
            var input = box.GetVisualDescendants().OfType<TextBox>().Single(edit => edit.IsVisible);
            input.Text = "Trace";
            window.Press(PhysicalKey.Enter);
            window.Settle();

            Assert.Equal("Trace", ((IPrefab)Match.Item!).PrefabService.Name.Value);
            Assert.Equal(new[] { "", "Tra", "ce" }, RunTextsOf(ShownNameOf(RowOf(Match))));
        }

        [AvaloniaFact]
        public void Row_AParentOfAMatch_IsDimmed()
        {
            Search("Trail");
            var row = RowOf(Layer);

            Assert.Contains("searchparent", row.Classes);
            Assert.Equal(Token("TreeRowDimmedBandBrush"), ColorOf(Named(row, "band").Background));
            Assert.Equal(Token("TextMutedBrush"), TextOf(row));
            Assert.Equal(Token("IconMutedBrush"), IconOf(row));
            Assert.NotEmpty(TogglesOf(row));
            Assert.All(TogglesOf(row), toggle => Assert.Equal(Token("TextMutedBrush"), FillOf(toggle.Foreground)));
        }

        [AvaloniaFact]
        public void Row_AMatch_KeepsItsNormalLook()
        {
            Search("Trail");
            scene.Tree.CursorNode = Layer;
            window.Settle();
            var row = RowOf(Match);

            Assert.DoesNotContain("searchparent", row.Classes);
            Assert.Equal(Token("RowRestBandBrush"), ColorOf(Named(row, "band").Background));
            Assert.Equal(Token("TextQuietBrush"), TextOf(row));
            Assert.NotEqual(Token("IconMutedBrush"), IconOf(row));
        }

        [AvaloniaFact]
        public void Row_ASelectedParentOfAMatch_KeepsTheSelectedLook()
        {
            Search("Trail");
            scene.Tree.SelectedNode = Layer;
            window.Settle();
            var row = RowOf(Layer);

            Assert.Contains("searchparent", row.Classes);
            Assert.Equal(Token("RowSelectedBrush"), FillOf(row.Background));
            Assert.Equal(Colors.Transparent, FillOf(Named(row, "band").Background));
            Assert.Equal(Token("ActiveForegroundBrush"), TextOf(row));
            Assert.NotEqual(Token("IconMutedBrush"), IconOf(row));
        }

        [AvaloniaFact]
        public void Hover_ASearchParent_KeepsTheDimmedLook()
        {
            Search("Trail");
            var row = RowOf(Layer);
            window.Hover(row.TranslatePoint(new Point(row.Bounds.Width - 100, row.Bounds.Height / 2), window)!.Value);

            Assert.True(row.IsPointerOver);
            AssertDimmedSurface(row);
        }

        [AvaloniaFact]
        public void Cursor_OnASearchParent_KeepsTheDimmedLook()
        {
            Search("Trail");
            scene.Tree.CursorNode = Layer;
            window.Settle();
            var row = RowOf(Layer);

            Assert.Contains("cursor", row.Classes);
            AssertDimmedSurface(row);
        }

        private static void AssertDimmedSurface(RowTree row)
        {
            Assert.Equal(Colors.Transparent, FillOf(row.Background));
            Assert.Equal(Token("TreeRowDimmedBandBrush"), ColorOf(Named(row, "band").Background));
            Assert.Equal(Token("TextMutedBrush"), TextOf(row));
        }

        [AvaloniaFact]
        public void Row_TheEndOfTheSearch_RemovesTheDimmedLook()
        {
            Search("Trail");
            Search("");
            var row = RowOf(Layer);

            Assert.DoesNotContain("searchparent", row.Classes);
            Assert.NotEqual(Token("TextMutedBrush"), TextOf(row));
        }
    }
}
