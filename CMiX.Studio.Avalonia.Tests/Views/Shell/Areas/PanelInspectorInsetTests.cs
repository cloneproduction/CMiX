// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using CMiX.Core.Compositing;
using CMiX.Core.Entities;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Panels;
using CMiX.UI.Positioning;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Areas;

// The rows of an inspected item stay PaddingSection away from the title bar and from the two sides of the inspector.
// A section reaches the sides on purpose, so the parts inside a section are not measured.
public class PanelInspectorInsetTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private static IEnumerable<TreeNode> WithChildren(TreeNode node) => node.Children.SelectMany(WithChildren).Prepend(node);

    private static List<Type> KindsOf<T>() =>
        typeof(T).Assembly.GetTypes().Where(type => type is { IsClass: true, IsAbstract: false } && typeof(T).IsAssignableFrom(type)).ToList();

    private static List<Rect> RowBoxes(PanelInspectorScreen screen) =>
        screen.Editor.GetVisualDescendants().OfType<BorderPositioned>()
            .Where(box => box.IsEffectivelyVisible && box.Bounds.Width > 0 && box.Bounds.Height > 0)
            .Where(box => box.FindAncestorOfType<ExpanderIndented>() is null)
            .Select(box => new Rect(box.Bounds.Size).TransformToAABB(box.TransformToVisual(screen.Scroller)!.Value))
            .ToList();

    // The sides that the rows of the item touch or come too near to.
    private static List<string> WrongSides(PanelInspectorScreen screen, object item)
    {
        screen.Select(WithChildren(screen.CompositionNode).Single(node => ReferenceEquals(node.Item, item)));
        var inset = (Thickness)Application.Current!.FindResource("PaddingSection")!;
        var width = screen.Scroller.Bounds.Width;
        var boxes = RowBoxes(screen);
        var wrong = new List<string>();

        if (boxes.Any(box => box.Top < inset.Top - 0.5))
            wrong.Add($"{item.GetType().Name}: top {boxes.Min(box => box.Top)}");
        if (boxes.Any(box => box.Left < inset.Left - 0.5))
            wrong.Add($"{item.GetType().Name}: left {boxes.Min(box => box.Left)}");
        if (boxes.Any(box => width - box.Right < inset.Right - 0.5))
            wrong.Add($"{item.GetType().Name}: right {boxes.Min(box => width - box.Right)}");
        return wrong;
    }

    private static void AssertNone(List<string> wrong) =>
        Assert.True(wrong.Count == 0, "These rows are too near to a side of the inspector:" + Environment.NewLine + string.Join(Environment.NewLine, wrong));

    private static Rect BoxIn(Visual part, Visual root) => new Rect(part.Bounds.Size).TransformToAABB(part.TransformToVisual(root)!.Value);

    private static void OpenEverySection(Control view)
    {
        foreach (var section in view.GetVisualDescendants().OfType<ExpanderIndented>().ToList())
        {
            foreach (var body in section.GetVisualDescendants().OfType<PanelCollapse>())
                body.Transitions = null;
            section.IsExpanded = true;
        }
        TestServiceProviderFactory.Pump();
    }

    // The empty space above the add button of the modulators, from the last part that the eye sees. The surface of an open section is a part.
    private static string? WrongGapAboveTheAddButton(PanelInspectorScreen screen, object item)
    {
        screen.Select(WithChildren(screen.CompositionNode).Single(node => ReferenceEquals(node.Item, item)));
        OpenEverySection(screen.Editor);
        var list = screen.Editor.GetVisualDescendants().OfType<ListCard>().Last(part => part.IsEffectivelyVisible);
        var button = BoxIn(list.GetVisualDescendants().OfType<Button>().First(part => part.IsEffectivelyVisible), screen.Editor);
        var above = screen.Editor.GetVisualDescendants()
            .Where(part => part.IsEffectivelyVisible && part.Bounds.Height > 0)
            .Where(part => part is BorderPositioned { BorderThickness.Top: > 0, BorderBrush: not null } or ExpanderIndented or ContentCaptioned)
            .Select(part => BoxIn(part, screen.Editor).Bottom)
            .Where(bottom => bottom < button.Top + 0.5)
            .ToList();
        if (above.Count == 0)
            return null;

        var gap = button.Top - above.Max();
        if (Math.Abs(gap - (double)Application.Current!.FindResource("SpacingMD")!) < 0.5)
            return null;

        return $"{item.GetType().Name}: {gap}";
    }

    [AvaloniaFact]
    public void Select_EveryFilterWithItsSectionsOpen_HasSpacingMDAboveTheAddButton()
    {
        var screen = PanelInspectorScreen.Show(windows);
        var manager = screen.Layer.TextureModifierManager;
        foreach (var kind in KindsOf<ITextureFilter>())
            manager.AddItem(kind);
        TestServiceProviderFactory.Pump();

        Assert.NotEmpty(manager.ManagerData.Items);
        Assert.Empty(manager.ManagerData.Items.Select(item => WrongGapAboveTheAddButton(screen, item)).OfType<string>());
    }

    [AvaloniaFact]
    public void Select_EveryTextureInAStack_StartsSpacingMDBelowTheSettings()
    {
        var screen = PanelInspectorScreen.Show(windows);
        var manager = ((Composition)screen.CompositionNode.Item!).LayerManager;
        foreach (var kind in KindsOf<ITextureSource>().Where(kind => typeof(IComposable).IsAssignableFrom(kind)))
            manager.AddItem(kind);
        TestServiceProviderFactory.Pump();
        var textures = manager.ManagerData.Items.OfType<ITextureSource>().ToList();
        var wrong = new List<string>();

        foreach (var item in textures)
        {
            screen.Select(WithChildren(screen.CompositionNode).Single(node => ReferenceEquals(node.Item, item)));
            var settings = screen.Editor.GetVisualDescendants().OfType<Border>().Single(box => box.Name == "settingsBox");
            var rows = screen.Editor.GetVisualDescendants().OfType<BorderPositioned>()
                .Where(row => row.IsEffectivelyVisible && row.Bounds.Height > 0 && row.BorderThickness.Top > 0).ToList();
            var bottom = rows.Where(row => settings.IsVisualAncestorOf(row)).Max(row => BoxIn(row, screen.Editor).Bottom);
            var gap = rows.Where(row => !settings.IsVisualAncestorOf(row)).Min(row => BoxIn(row, screen.Editor).Top) - bottom;
            if (Math.Abs(gap - (double)Application.Current!.FindResource("SpacingMD")!) > 0.5)
                wrong.Add($"{item.GetType().Name}: {gap}");
        }

        Assert.NotEmpty(textures);
        Assert.Empty(wrong);
    }

    [AvaloniaFact]
    public void Select_EveryFilter_KeepsItsRowsAwayFromTheSides()
    {
        var screen = PanelInspectorScreen.Show(windows);
        var manager = screen.Layer.TextureModifierManager;
        foreach (var kind in KindsOf<ITextureFilter>())
            manager.AddItem(kind);
        TestServiceProviderFactory.Pump();

        Assert.NotEmpty(manager.ManagerData.Items);
        AssertNone(manager.ManagerData.Items.SelectMany(item => WrongSides(screen, item)).ToList());
    }

    [AvaloniaFact]
    public void Select_EveryTexture_KeepsItsRowsAwayFromTheSides()
    {
        var screen = PanelInspectorScreen.Show(windows);
        var manager = screen.Layer.ModelEntityManager.ManagerData.Items.OfType<Entity>().First().Texture.DiffuseTexture.TextureManager;
        foreach (var kind in KindsOf<ITextureSource>())
            manager.AddItem(kind);
        TestServiceProviderFactory.Pump();

        Assert.NotEmpty(manager.ManagerData.Items);
        AssertNone(manager.ManagerData.Items.SelectMany(item => WrongSides(screen, item)).ToList());
    }

    [AvaloniaFact]
    public void Select_EveryOtherItem_KeepsItsRowsAwayFromTheSides()
    {
        var screen = PanelInspectorScreen.Show(windows);
        var items = WithChildren(screen.CompositionNode).Select(node => node.Item).OfType<object>().ToList();

        Assert.NotEmpty(items);
        AssertNone(items.SelectMany(item => WrongSides(screen, item)).ToList());
    }
}
