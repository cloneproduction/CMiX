// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using CMiX.Core.Compositing;
using CMiX.Core.Entities;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Texturing;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Panels;
using CMiX.UI.Positioning;
using Xunit;
using CheckerBoard = CMiX.Core.Texturing.Sources.CheckerBoard;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Areas;

// An inspected item starts PaddingSection below the title bar, and its rows are PaddingSection away from the two sides of the inspector.
// The header of a section reaches the two sides. The rows inside a section are not measured.
// The kinds come from the code, so a new kind is measured with no edit here.
public class PanelInspectorInsetTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private static IEnumerable<TreeNode> WithChildren(TreeNode node) => node.Children.SelectMany(WithChildren).Prepend(node);

    // What is wrong today, by group and item, each with its reason.
    private static readonly Dictionary<string, string> Known = new()
    {
        ["Modifier, every one that draws: top 0"] = "Step 6.2 corrects it.",
        ["Modifier, every one that draws: left 0"] = "Step 6.2 corrects it.",
        ["Modifier, every one that draws: right 0"] = "Step 6.2 corrects it.",
        ["Modifier, BillboardModifier: draws nothing"] = "The view is empty: the modifier has no setting.",
        ["Modifier, CharWriterModifier: draws nothing"] = "The view is empty: the modifier has no setting.",
        ["Other, TextEntity: top 0"] = "Step 6.2 corrects it.",
        ["Other, Camera: top 0"] = "Step 6.2 corrects it.",
        ["Other, LightEntity: top 0"] = "Step 6.2 corrects it.",
        ["Other, Entity: header \"Mask\" left 4"] = "Step 6.3 corrects it.",
        ["Other, Entity: header \"Filter\" left 4"] = "Step 6.3 corrects it.",
        ["Other, Entity: header \"Transform\" left 4"] = "Step 6.3 corrects it.",
        ["Other, Entity: header \"Geometry FX\" left 4"] = "Step 6.3 corrects it.",
        ["Other, Entity: header \"Displacement\" left 4"] = "Step 6.3 corrects it.",
        ["Other, FullscreenQuad: header \"Mask\" left 4"] = "Step 6.3 corrects it.",
        ["Other, FullscreenQuad: header \"Filter\" left 4"] = "Step 6.3 corrects it.",
        ["Other, FullscreenQuad: header \"Transform\" left 4"] = "Step 6.3 corrects it.",
    };

    private static List<Type> KindsOf<T>() => typeof(T).Assembly.GetTypes()
        .Where(type => type is { IsClass: true, IsAbstract: false, ContainsGenericParameters: false } && typeof(T).IsAssignableFrom(type))
        .ToList();

    private static void AssertOnlyKnown(string group, IEnumerable<string> found)
    {
        var lines = found.Select(line => $"{group}, {line}").Distinct().ToList();
        var known = Known.Keys.Where(key => key.StartsWith(group + ", ", StringComparison.Ordinal)).ToList();
        var mistakes = lines.Except(known).ToList();
        var gone = known.Except(lines).ToList();

        Assert.True(mistakes.Count == 0, "These items do not have the margin of the inspector:" + Environment.NewLine + string.Join(Environment.NewLine, mistakes));
        Assert.True(gone.Count == 0, "These known mistakes are gone. Remove them:" + Environment.NewLine + string.Join(Environment.NewLine, gone));
    }

    private static void AssertEveryKindIsMeasured(IEnumerable<Type> kinds, IEnumerable<TreeNode> nodes)
    {
        var missing = kinds.Except(nodes.Select(node => node.Item!.GetType())).Select(kind => kind.Name).ToList();
        Assert.True(missing.Count == 0, "No owner in the tree took these kinds, so they are not measured: " + string.Join(", ", missing));
    }

    private static List<TreeNode> NodesOf<T>(PanelInspectorScreen screen) =>
        WithChildren(screen.CompositionNode).Where(node => node.Item is T).ToList();

    // The full width of a row is the box of its caption and its value.
    private static List<Rect> RowBoxes(PanelInspectorScreen screen) =>
        screen.Editor.GetVisualDescendants()
            .Where(part => part is BorderPositioned or ContentCaptioned)
            .Where(part => part.IsEffectivelyVisible && part.Bounds.Width > 0 && part.Bounds.Height > 0)
            .Where(part => part.FindAncestorOfType<ExpanderIndented>() is null)
            .Select(part => BoxIn(part, screen.Scroller))
            .ToList();

    // A card has its own body, so the sections in a card are not measured.
    private static List<(object? Name, Rect Box)> HeadersOfSections(PanelInspectorScreen screen) =>
        screen.Editor.GetVisualDescendants().OfType<BorderPositioned>()
            .Where(part => part is { Name: "mainBorder", IsEffectivelyVisible: true, Bounds.Height: > 0 })
            .Where(part => part.FindAncestorOfType<Card>() is null)
            .Select(part => (Section: (part.TemplatedParent as ToggleButton)?.TemplatedParent as ExpanderIndented, Box: BoxIn(part, screen.Scroller)))
            .Where(header => header.Section is not null)
            .Select(header => (header.Section!.Header, header.Box))
            .ToList();

    // An empty view holds only its presenters and its panels.
    private static bool HasNoPart(Control view) =>
        view.GetVisualDescendants().All(part => part is ContentPresenter or UserControl or Panel);

    // The mistakes of the item with every section open. An item with no part to measure is a mistake too.
    private static List<string> WrongMargins(PanelInspectorScreen screen, TreeNode node)
    {
        screen.Select(node);
        OpenEverySection(screen.Editor);
        var inset = (Thickness)Application.Current!.FindResource("PaddingSection")!;
        var width = screen.Scroller.Bounds.Width;
        var rows = RowBoxes(screen);
        var headers = HeadersOfSections(screen);
        if (rows.Count + headers.Count == 0)
            return [HasNoPart(screen.Editor) ? "draws nothing" : "draws only parts that this test does not know"];

        var wrong = new List<string>();
        void Check(string place, double found, double expected)
        {
            if (Math.Abs(found - expected) > 0.5)
                wrong.Add($"{place} {Math.Round(found, 1)}");
        }

        Check("top", rows.Concat(headers.Select(header => header.Box)).Min(box => box.Top) + screen.Scroller.Offset.Y, inset.Top);
        if (rows.Count > 0)
        {
            Check("left", rows.Min(box => box.Left), inset.Left);
            Check("right", rows.Min(box => width - box.Right), inset.Right);
        }
        foreach (var (name, box) in headers)
        {
            Check($"header \"{name}\" left", box.Left, 0);
            Check($"header \"{name}\" right", width - box.Right, 0);
        }
        return wrong.Distinct().ToList();
    }

    private static List<string> WrongItems(PanelInspectorScreen screen, IEnumerable<TreeNode> nodes) =>
        nodes.SelectMany(node => WrongMargins(screen, node).Select(wrong => $"{node.Item!.GetType().Name}: {wrong}")).ToList();

    private static Rect BoxIn(Visual part, Visual root) => new Rect(part.Bounds.Size).TransformToAABB(part.TransformToVisual(root)!.Value);

    private static void OpenEverySection(Control view)
    {
        foreach (var body in view.GetVisualDescendants().OfType<PanelCollapse>())
            body.Transitions = null;

        var closed = view.GetVisualDescendants().OfType<ExpanderIndented>().Where(section => !section.IsExpanded).ToList();
        if (closed.Count == 0)
            return;

        foreach (var section in closed)
            section.IsExpanded = true;
        TestServiceProviderFactory.Pump();
        OpenEverySection(view);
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
    public void Select_EveryFilter_HasTheMarginOfTheInspector()
    {
        var screen = PanelInspectorScreen.Show(windows);
        foreach (var kind in KindsOf<ITextureFilter>())
            screen.Layer.TextureModifierManager.AddItem(kind);
        TestServiceProviderFactory.Pump();
        var nodes = NodesOf<ITextureFilter>(screen);

        AssertEveryKindIsMeasured(KindsOf<ITextureFilter>(), nodes);
        AssertOnlyKnown("Filter", WrongItems(screen, nodes));
    }

    [AvaloniaFact]
    public void Select_EveryTextureOfAnEntity_HasTheMarginOfTheInspector()
    {
        var screen = PanelInspectorScreen.Show(windows);
        var manager = screen.Layer.ModelEntityManager.ManagerData.Items.OfType<Entity>().First().Texture.DiffuseTexture.TextureManager;
        foreach (var kind in KindsOf<ITextureSource>())
            manager.AddItem(kind);
        TestServiceProviderFactory.Pump();
        var nodes = NodesOf<ITextureSource>(screen);

        AssertEveryKindIsMeasured(KindsOf<ITextureSource>(), nodes);
        AssertOnlyKnown("Texture", WrongItems(screen, nodes));
    }

    [AvaloniaFact]
    public void Select_EveryTextureInAStack_HasTheMarginOfTheInspector()
    {
        var screen = PanelInspectorScreen.Show(windows);
        var kinds = KindsOf<ITextureSource>().Where(kind => typeof(IComposable).IsAssignableFrom(kind)).ToList();
        foreach (var kind in kinds)
            ((Composition)screen.CompositionNode.Item!).LayerManager.AddItem(kind);
        TestServiceProviderFactory.Pump();
        var nodes = NodesOf<ITextureSource>(screen);

        AssertEveryKindIsMeasured(kinds, nodes);
        AssertOnlyKnown("Texture in a stack", WrongItems(screen, nodes));
    }

    // Each owner in the tree gets every modifier that it accepts.
    [AvaloniaFact]
    public void Select_EveryModifier_HasTheMarginOfTheInspector()
    {
        var screen = PanelInspectorScreen.Show(windows);
        var kinds = KindsOf<IModifier>();
        foreach (var list in WithChildren(screen.CompositionNode).SelectMany(node => node.Lists).Where(list => list.Group is ModifiersGroup).ToList())
            foreach (var kind in kinds.Where(kind => ListRules.CanHold(list.OwnerItem.GetType(), kind)))
                list.Manager.AddItem(kind);
        TestServiceProviderFactory.Pump();
        var nodes = NodesOf<IModifier>(screen);

        AssertEveryKindIsMeasured(kinds, nodes);
        AssertOnlyKnown("Modifier", WithOneLineForAll(nodes, WrongItems(screen, nodes)));
    }

    // A mistake that every modifier with a part to measure has is one line.
    private static List<string> WithOneLineForAll(List<TreeNode> nodes, List<string> wrong)
    {
        var drawn = nodes.Select(node => node.Item!.GetType().Name).Where(name => !wrong.Contains($"{name}: draws nothing")).ToList();
        var shared = wrong.Select(line => line[(line.IndexOf(": ", StringComparison.Ordinal) + 2)..]).Distinct()
            .Where(mistake => drawn.Count > 0 && wrong.Count(line => line.EndsWith($": {mistake}", StringComparison.Ordinal)) == drawn.Count)
            .ToList();

        return wrong.Where(line => !shared.Any(mistake => line.EndsWith($": {mistake}", StringComparison.Ordinal)))
            .Concat(shared.Select(mistake => $"every one that draws: {mistake}"))
            .ToList();
    }

    // The groups, the scenes and what a scene holds. A mask has a texture, so its Transform shows.
    [AvaloniaFact]
    public void Select_EveryOtherItem_HasTheMarginOfTheInspector()
    {
        var screen = PanelInspectorScreen.Show(windows);
        var entities = screen.Layer.ModelEntityManager;
        foreach (var kind in KindsOf<IModelEntity>().Except(entities.ManagerData.Items.Select(item => item.GetType())).ToList())
            entities.AddItem(kind);
        foreach (var mask in entities.ManagerData.Items.OfType<ITexturable>().Select(entity => entity.Texture.MaskTexture.TextureManager).ToList())
        {
            mask.AddItem(typeof(CheckerBoard));
            mask.SelectedItem = mask.ManagerData.Items[0];
        }
        TestServiceProviderFactory.Pump();
        var nodes = NodesOf<Item>(screen).Where(node => IsOther(node.Item!.GetType())).ToList();

        AssertEveryKindIsMeasured(KindsOf<Item>().Where(IsOther), nodes);
        AssertOnlyKnown("Other", WrongItems(screen, nodes));
    }

    // The other facts measure a filter, a texture and a modifier. A modulator and the project are no entry of the tree.
    private static bool IsOther(Type kind) =>
        kind != typeof(Project) && !new[] { typeof(ITextureFilter), typeof(ITextureSource), typeof(IModifier), typeof(IModulator) }.Any(group => group.IsAssignableFrom(kind));
}
