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
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views;
using CMiX.Studio.Avalonia.Views.Tree;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Entries;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;

namespace CMiX.Studio.Avalonia.Tests.Views.Tree;

// A double click on the name or F2 renames an entry of the tree in place. Enter or a click outside keeps the name, Escape cancels.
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
        scene.Tree.Selection.SelectedNode = Entity;
        window.Settle();
    }

    public void Dispose() => window.Close();

    private ProjectTree Tree => scene.Tree;

    private TreeNode Layer => scene.LayerNodeOfA(0);

    private TreeNode Entity => scene.Rows<EntitiesGroup>(0)[0];

    private static string NameOf(TreeNode node) => ((IPrefab)node.Item!).Name.Value;

    private EntryTree EntryOf(TreeNode node) => Assert.IsType<EntryTree>(view.Entries.EntryOf(node));

    private static TextBoxEditable NameBoxOf(EntryTree entry) => entry.GetVisualDescendants().OfType<TextBoxEditable>().First(box => box.Name == "PART_Name");

    private static TextBox? InputOf(EntryTree entry) => NameBoxOf(entry).GetVisualDescendants().OfType<TextBox>().FirstOrDefault(input => input.IsVisible);

    private static bool IsRenaming(EntryTree entry) => InputOf(entry) is not null;

    private Point OnTheName(EntryTree entry)
    {
        var box = NameBoxOf(entry);
        return box.TranslatePoint(new Point(10, box.Bounds.Height / 2), window)!.Value;
    }

    private Point BlankOf(EntryTree entry) => entry.TranslatePoint(new Point(entry.Bounds.Width - 100, entry.Bounds.Height / 2), window)!.Value;

    private TextBox StartRenameByF2(TreeNode node)
    {
        EntryOf(node).Focus();
        window.Settle();
        window.Press(PhysicalKey.F2);
        return Assert.IsType<TextBox>(InputOf(EntryOf(node)));
    }

    private string? ShownNameOf(TreeNode node) =>
        NameBoxOf(EntryOf(node)).GetVisualDescendants().OfType<TextBlock>().First(text => text.Name == "textDisplay").Text;

    [AvaloniaFact]
    public void F2ThenEnter_OnBlurInChinese_KeepsBlurAndAddsNoUndoStep()
    {
        var blur = scene.Rows<FiltersGroup>(0)[0];
        var steps = scene.Undo.StepCount;
        Tree.Selection.SelectedNode = blur;

        LanguageScope.RunInChinese(() =>
        {
            window.Settle();
            Assert.Equal("模糊", StartRenameByF2(blur).Text);
            window.Press(PhysicalKey.Enter);
            Assert.False(IsRenaming(EntryOf(blur)));
            Assert.Equal("模糊", ShownNameOf(blur));
        });
        window.Settle();

        Assert.Equal("Blur", ShownNameOf(blur));
        Assert.Equal("Blur", NameOf(blur));
        Assert.Equal(steps, scene.Undo.StepCount);
    }

    [AvaloniaFact]
    public void F2AndANewName_InChinese_KeepsTheNewNameInEnglish()
    {
        var blur = scene.Rows<FiltersGroup>(0)[0];
        Tree.Selection.SelectedNode = blur;

        LanguageScope.RunInChinese(() =>
        {
            window.Settle();
            StartRenameByF2(blur).Text = "背景";
            window.Press(PhysicalKey.Enter);
        });
        window.Settle();

        Assert.Equal("背景", ShownNameOf(blur));
        Assert.Equal("背景", NameOf(blur));
    }

    [AvaloniaFact]
    public void DoubleClick_OnTheNameOfACard_RenamesInPlaceAndKeepsTheCardAsItIs()
    {
        var before = Layer.IsExpanded;

        window.DoubleClick(OnTheName(EntryOf(Layer)));

        Assert.True(IsRenaming(EntryOf(Layer)));
        Assert.True(InputOf(EntryOf(Layer))!.IsFocused);
        Assert.Equal(before, Layer.IsExpanded);
        Assert.Same(Layer, Tree.Selection.SelectedNode);
    }

    private Point PointOf(EntryTree entry, EntryPart part)
    {
        if (part == EntryPart.Disclosure)
            return window.CenterOf(entry.ChevronHit);
        if (part == EntryPart.KindIcon)
            return window.CenterOf(entry.IconHit);
        return BlankOf(entry);
    }

    [AvaloniaTheory]
    [InlineData(EntryPart.Disclosure, false)]
    [InlineData(EntryPart.Disclosure, true)]
    [InlineData(EntryPart.KindIcon, false)]
    [InlineData(EntryPart.KindIcon, true)]
    [InlineData(EntryPart.Empty, false)]
    [InlineData(EntryPart.Empty, true)]
    public void DoubleClick_APartThatOpensAndClosesACard_OpensOrClosesItOnce(EntryPart part, bool isExpanded)
    {
        Layer.IsExpanded = isExpanded;
        window.Settle();

        window.DoubleClick(PointOf(EntryOf(Layer), part));

        Assert.Equal(!isExpanded, Layer.IsExpanded);
        Assert.False(IsRenaming(EntryOf(Layer)));
    }

    [AvaloniaFact]
    public void DoubleClick_TheEmptyAreaOfACard_SelectsIt()
    {
        window.DoubleClick(BlankOf(EntryOf(Layer)));

        Assert.Same(Layer, Tree.Selection.SelectedNode);
    }

    [AvaloniaFact]
    public void DoubleClick_TheEmptyAreaOfACardWithCtrl_KeepsItAsItIs()
    {
        var before = Layer.IsExpanded;
        var point = BlankOf(EntryOf(Layer));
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
    public void DoubleClick_TheEmptyAreaOfAnItem_KeepsTheEntriesAsTheyAre()
    {
        var entryCount = view.Entries.Layout.Places.Count;

        window.DoubleClick(BlankOf(EntryOf(Entity)));

        Assert.Equal(entryCount, view.Entries.Layout.Places.Count);
        Assert.False(IsRenaming(EntryOf(Entity)));
    }

    [AvaloniaFact]
    public void Click_TheEmptyAreaOfAClosedCard_SelectsItAndKeepsItClosed()
    {
        Layer.IsExpanded = false;
        window.Settle();

        window.Click(BlankOf(EntryOf(Layer)));

        Assert.False(Layer.IsExpanded);
        Assert.Same(Layer, Tree.Selection.SelectedNode);
        Assert.False(IsRenaming(EntryOf(Layer)));
    }

    [AvaloniaFact]
    public void Click_TheEmptyAreaOfAnOpenCard_SelectsItAndKeepsItOpen()
    {
        Layer.IsExpanded = true;
        window.Settle();

        window.Click(BlankOf(EntryOf(Layer)));

        Assert.True(Layer.IsExpanded);
        Assert.Same(Layer, Tree.Selection.SelectedNode);
    }

    [AvaloniaFact]
    public void Click_TheChevronOfAClosedCard_OpensIt()
    {
        Layer.IsExpanded = false;
        window.Settle();

        window.Click(window.CenterOf(EntryOf(Layer).ChevronHit));

        Assert.True(Layer.IsExpanded);
        Assert.False(IsRenaming(EntryOf(Layer)));
    }

    [AvaloniaFact]
    public void DoubleClick_TheNameOfAClosedCard_RenamesItAndKeepsItClosed()
    {
        Layer.IsExpanded = false;
        window.Settle();

        window.DoubleClick(OnTheName(EntryOf(Layer)));

        Assert.True(IsRenaming(EntryOf(Layer)));
        Assert.False(Layer.IsExpanded);
    }

    [AvaloniaFact]
    public void Click_TheEmptyAreaOfACardWithCtrl_AddsItToTheSelectionAndKeepsItAsItIs()
    {
        var before = Layer.IsExpanded;

        window.Click(BlankOf(EntryOf(Layer)), modifiers: RawInputModifiers.Control);

        Assert.Equal(before, Layer.IsExpanded);
        Assert.Contains(Layer, Tree.Selection.SelectedNodes);
    }

    [AvaloniaFact]
    public void Click_TheNameOfACard_SelectsItAndKeepsItAsItIs()
    {
        var before = Layer.IsExpanded;

        window.Click(OnTheName(EntryOf(Layer)));

        Assert.Equal(before, Layer.IsExpanded);
        Assert.Same(Layer, Tree.Selection.SelectedNode);
        Assert.False(IsRenaming(EntryOf(Layer)));
    }

    [AvaloniaFact]
    public void Click_TheEmptyAreaOfAnItem_SelectsItOnly()
    {
        Tree.Selection.SelectedNode = Layer;
        window.Settle();
        var entryCount = view.Entries.Layout.Places.Count;

        window.Click(BlankOf(EntryOf(Entity)));

        Assert.Same(Entity, Tree.Selection.SelectedNode);
        Assert.Equal(entryCount, view.Entries.Layout.Places.Count);
    }

    [AvaloniaFact]
    public void DoubleClick_AToggleOfACard_KeepsTheCardAsItIs()
    {
        var before = Layer.IsExpanded;
        var toggle = EntryOf(Layer).Toggles.GetVisualDescendants().OfType<ToggleButton>().First(button => button.IsEffectivelyVisible);

        window.DoubleClick(window.CenterOf(toggle));

        Assert.Equal(before, Layer.IsExpanded);
    }

    [AvaloniaFact]
    public void Click_TheIconOfACard_KeepsTheCardAndTheSelectionAsTheyAre()
    {
        var before = Layer.IsExpanded;

        window.Click(EntryOf(Layer).IconHit);

        Assert.Equal(before, Layer.IsExpanded);
        Assert.Same(Entity, Tree.Selection.SelectedNode);
        Assert.False(IsRenaming(EntryOf(Layer)));
    }

    [AvaloniaFact]
    public void F2_WithTheFocusOnAnEntry_RenamesTheSelectedEntryInPlace()
    {
        var input = StartRenameByF2(Entity);

        Assert.True(input.IsFocused);
        Assert.Equal(NameOf(Entity), input.Text);
    }

    [AvaloniaFact]
    public void RenameSelectedByKey_TheNewViewIsActive_RenamesTheTargetEntryInPlace()
    {
        EntryOf(Entity).Focus();
        window.Settle();

        Assert.True(Tree.ItemCommands.RenameSelectedByKeyCommand.CanExecute(null));
        Tree.ItemCommands.RenameSelectedByKeyCommand.Execute(null);
        window.Settle();

        Assert.True(IsRenaming(EntryOf(Entity)));
    }

    [AvaloniaFact]
    public void Enter_DuringARename_KeepsTheName()
    {
        var input = StartRenameByF2(Entity);
        input.Text = "Renamed";

        window.Press(PhysicalKey.Enter);

        Assert.Equal("Renamed", NameOf(Entity));
        Assert.False(IsRenaming(EntryOf(Entity)));
    }

    [AvaloniaFact]
    public void Escape_DuringARename_CancelsAndKeepsTheOldName()
    {
        var before = NameOf(Entity);
        var input = StartRenameByF2(Entity);
        input.Text = "Renamed";

        window.Press(PhysicalKey.Escape);

        Assert.Equal(before, NameOf(Entity));
        Assert.False(IsRenaming(EntryOf(Entity)));
    }

    [AvaloniaFact]
    public void Click_OutsideTheNameDuringARename_KeepsTheName()
    {
        var input = StartRenameByF2(Entity);
        input.Text = "Renamed";

        window.Click(OnTheName(EntryOf(Layer)));

        Assert.Equal("Renamed", NameOf(Entity));
        Assert.False(IsRenaming(EntryOf(Entity)));
    }
}
