// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using CMiX.Core.Prefabs;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.ViewModels.Tree;
using CMiX.Studio.Avalonia.Views.Controls;
using CMiX.Studio.Avalonia.Views.Controls.Tree;
using CMiX.Studio.Avalonia.Views.Panels;
using CMiX.Studio.Avalonia.Views;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Rows;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;

namespace CMiX.Studio.Avalonia.Tests.Tree.Views
{
    // A double click on the name or F2 renames a row of the tree in place. Enter or a click outside keeps the name, Escape cancels.
    // A click on the name or on the empty area selects. A click on the chevron of a card opens or closes it.
    // A double click on the icon or on the empty area of a card opens or closes it once.
    public class TreeRenameTests : IDisposable
    {
        private readonly Scene scene = CreateScene([2], s => AddKinds(s.Layer));
        private readonly Window window;
        private readonly PanelProjectTree view;

        public TreeRenameTests()
        {
            (window, view) = TreeTestScreen.Show(scene.Tree, 400, 900);
            scene.Tree.SelectedNode = Entity;
            window.Settle();
        }

        public void Dispose() => window.Close();

        private ProjectTree Tree => scene.Tree;

        private TreeNode Layer => scene.LayerNodeOfA(0);

        private TreeNode Entity => scene.Group<EntitiesGroup>(0).Children[0];

        private static string NameOf(TreeNode node) => ((IPrefab)node.Item!).PrefabService.Name.Value;

        private RowTree RowOf(TreeNode node) => Assert.IsType<RowTree>(view.Rows.RowOf(node));

        private static TextBoxEditable NameBoxOf(RowTree row) => row.GetVisualDescendants().OfType<TextBoxEditable>().First(box => box.Name == "PART_Name");

        private static TextBox? InputOf(RowTree row) => NameBoxOf(row).GetVisualDescendants().OfType<TextBox>().FirstOrDefault(input => input.IsVisible);

        private static bool IsRenaming(RowTree row) => InputOf(row) != null;

        private IInputElement? Focused() => window.FocusManager!.GetFocusedElement();

        private Point OnTheName(RowTree row)
        {
            var box = NameBoxOf(row);
            return box.TranslatePoint(new Point(10, box.Bounds.Height / 2), window)!.Value;
        }

        private Point BlankOf(RowTree row) => row.TranslatePoint(new Point(row.Bounds.Width - 100, row.Bounds.Height / 2), window)!.Value;

        private TextBox StartRenameByF2(TreeNode node)
        {
            RowOf(node).Focus();
            window.Settle();
            window.Press(PhysicalKey.F2);
            return Assert.IsType<TextBox>(InputOf(RowOf(node)));
        }

        [AvaloniaFact]
        public void DoubleClick_OnTheNameOfACard_RenamesInPlaceAndKeepsTheCardAsItIs()
        {
            var before = Layer.IsExpanded;

            window.DoubleClick(OnTheName(RowOf(Layer)));

            Assert.True(IsRenaming(RowOf(Layer)));
            Assert.True(InputOf(RowOf(Layer))!.IsFocused);
            Assert.Equal(before, Layer.IsExpanded);
            Assert.Same(Layer, Tree.SelectedNode);
        }

        private Point PointOf(RowTree row, RowPart part)
        {
            if (part == RowPart.Disclosure)
                return window.CenterOf(row.ChevronHit);
            if (part == RowPart.KindIcon)
                return window.CenterOf(row.IconHit);
            return BlankOf(row);
        }

        [AvaloniaTheory]
        [InlineData(RowPart.Disclosure, false)]
        [InlineData(RowPart.Disclosure, true)]
        [InlineData(RowPart.KindIcon, false)]
        [InlineData(RowPart.KindIcon, true)]
        [InlineData(RowPart.Empty, false)]
        [InlineData(RowPart.Empty, true)]
        public void DoubleClick_APartThatOpensAndClosesACard_OpensOrClosesItOnce(RowPart part, bool isExpanded)
        {
            Layer.IsExpanded = isExpanded;
            window.Settle();

            window.DoubleClick(PointOf(RowOf(Layer), part));

            Assert.Equal(!isExpanded, Layer.IsExpanded);
            Assert.False(IsRenaming(RowOf(Layer)));
        }

        [AvaloniaFact]
        public void DoubleClick_TheEmptyAreaOfACard_SelectsIt()
        {
            window.DoubleClick(BlankOf(RowOf(Layer)));

            Assert.Same(Layer, Tree.SelectedNode);
        }

        [AvaloniaFact]
        public void DoubleClick_TheEmptyAreaOfACardWithCtrl_KeepsItAsItIs()
        {
            var before = Layer.IsExpanded;
            var point = BlankOf(RowOf(Layer));
            TreeDragMouse.Render(window);
            window.MouseMove(point, RawInputModifiers.Control);
            window.MouseDown(point, MouseButton.Left, RawInputModifiers.Control);
            window.MouseUp(point, MouseButton.Left, RawInputModifiers.Control);
            window.MouseDown(point, MouseButton.Left, RawInputModifiers.Control);
            window.MouseUp(point, MouseButton.Left, RawInputModifiers.Control);
            window.Settle();

            Assert.Equal(before, Layer.IsExpanded);
        }

        [AvaloniaFact]
        public void DoubleClick_TheEmptyAreaOfAnItem_KeepsTheRowsAsTheyAre()
        {
            var rowCount = view.Rows.Layout.Places.Count;

            window.DoubleClick(BlankOf(RowOf(Entity)));

            Assert.Equal(rowCount, view.Rows.Layout.Places.Count);
            Assert.False(IsRenaming(RowOf(Entity)));
        }

        [AvaloniaFact]
        public void Click_TheEmptyAreaOfAClosedCard_SelectsItAndKeepsItClosed()
        {
            Layer.IsExpanded = false;
            window.Settle();

            window.Click(BlankOf(RowOf(Layer)));

            Assert.False(Layer.IsExpanded);
            Assert.Same(Layer, Tree.SelectedNode);
            Assert.False(IsRenaming(RowOf(Layer)));
        }

        [AvaloniaFact]
        public void Click_TheEmptyAreaOfAnOpenCard_SelectsItAndKeepsItOpen()
        {
            Layer.IsExpanded = true;
            window.Settle();

            window.Click(BlankOf(RowOf(Layer)));

            Assert.True(Layer.IsExpanded);
            Assert.Same(Layer, Tree.SelectedNode);
        }

        [AvaloniaFact]
        public void Click_TheChevronOfAClosedCard_OpensIt()
        {
            Layer.IsExpanded = false;
            window.Settle();

            window.Click(window.CenterOf(RowOf(Layer).ChevronHit));

            Assert.True(Layer.IsExpanded);
            Assert.False(IsRenaming(RowOf(Layer)));
        }

        [AvaloniaFact]
        public void DoubleClick_TheNameOfAClosedCard_RenamesItAndKeepsItClosed()
        {
            Layer.IsExpanded = false;
            window.Settle();

            window.DoubleClick(OnTheName(RowOf(Layer)));

            Assert.True(IsRenaming(RowOf(Layer)));
            Assert.False(Layer.IsExpanded);
        }

        [AvaloniaFact]
        public void Click_TheEmptyAreaOfACardWithCtrl_AddsItToTheSelectionAndKeepsItAsItIs()
        {
            var before = Layer.IsExpanded;

            window.Click(BlankOf(RowOf(Layer)), modifiers: RawInputModifiers.Control);

            Assert.Equal(before, Layer.IsExpanded);
            Assert.Contains(Layer, Tree.SelectedNodes);
        }

        [AvaloniaFact]
        public void Click_TheNameOfACard_SelectsItAndKeepsItAsItIs()
        {
            var before = Layer.IsExpanded;

            window.Click(OnTheName(RowOf(Layer)));

            Assert.Equal(before, Layer.IsExpanded);
            Assert.Same(Layer, Tree.SelectedNode);
            Assert.False(IsRenaming(RowOf(Layer)));
        }

        [AvaloniaFact]
        public void Click_TheEmptyAreaOfAnItem_SelectsItOnly()
        {
            Tree.SelectedNode = Layer;
            window.Settle();
            var rowCount = view.Rows.Layout.Places.Count;

            window.Click(BlankOf(RowOf(Entity)));

            Assert.Same(Entity, Tree.SelectedNode);
            Assert.Equal(rowCount, view.Rows.Layout.Places.Count);
        }

        [AvaloniaFact]
        public void DoubleClick_AToggleOfACard_KeepsTheCardAsItIs()
        {
            var before = Layer.IsExpanded;
            var toggle = RowOf(Layer).Toggles.GetVisualDescendants().OfType<ToggleButton>().First(button => button.IsEffectivelyVisible);

            window.DoubleClick(window.CenterOf(toggle));

            Assert.Equal(before, Layer.IsExpanded);
        }

        [AvaloniaFact]
        public void Click_TheIconOfACard_KeepsTheCardAndTheSelectionAsTheyAre()
        {
            var before = Layer.IsExpanded;

            window.Click(RowOf(Layer).IconHit);

            Assert.Equal(before, Layer.IsExpanded);
            Assert.Same(Entity, Tree.SelectedNode);
            Assert.False(IsRenaming(RowOf(Layer)));
        }

        [AvaloniaFact]
        public void F2_WithTheFocusOnARow_RenamesTheSelectedRowInPlace()
        {
            var input = StartRenameByF2(Entity);

            Assert.True(input.IsFocused);
            Assert.Equal(NameOf(Entity), input.Text);
        }

        [AvaloniaFact]
        public void RenameSelected_TheNewViewIsActive_RenamesTheTargetRowInPlace()
        {
            Tree.RenameSelectedCommand.Execute(null);
            window.Settle();

            Assert.True(IsRenaming(RowOf(Entity)));
        }

        [AvaloniaFact]
        public void Enter_DuringARename_KeepsTheNameAndGivesTheFocusBackToTheRow()
        {
            var input = StartRenameByF2(Entity);
            input.Text = "Renamed";

            window.Press(PhysicalKey.Enter);

            Assert.Equal("Renamed", NameOf(Entity));
            Assert.False(IsRenaming(RowOf(Entity)));
            Assert.Same(RowOf(Entity), Focused());
        }

        [AvaloniaFact]
        public void Escape_DuringARename_CancelsAndKeepsTheOldName()
        {
            var before = NameOf(Entity);
            var input = StartRenameByF2(Entity);
            input.Text = "Renamed";

            window.Press(PhysicalKey.Escape);

            Assert.Equal(before, NameOf(Entity));
            Assert.False(IsRenaming(RowOf(Entity)));
            Assert.Same(RowOf(Entity), Focused());
        }

        [AvaloniaFact]
        public void Click_OutsideTheNameDuringARename_KeepsTheName()
        {
            var input = StartRenameByF2(Entity);
            input.Text = "Renamed";

            window.Click(OnTheName(RowOf(Layer)));

            Assert.Equal("Renamed", NameOf(Entity));
            Assert.False(IsRenaming(RowOf(Entity)));
        }
    }
}
