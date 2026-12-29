// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Views.Prefabs;
using CMiX.Studio.Avalonia.Views.Texturing;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Controls.Graphs;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Panels;
using CMiX.UI.Positioning;

namespace CMiX.Studio.Avalonia.Tests.Support;

// The empty spaces that the eye sees in a view, from the top to the bottom, over all its panels.
// An edge of a surface with another color divides an empty space in two.
public static class DrawnGaps
{
    private const double Tolerance = 0.6;
    private const double HighestRow = 25;

    private static bool IsShown(Visual visual) => visual.IsEffectivelyVisible && visual.Bounds.Width > 1 && visual.Bounds.Height > 1;

    private static Rect BoxIn(Visual visual, Visual root) => new Rect(visual.Bounds.Size).TransformToAABB(visual.TransformToVisual(root)!.Value);

    private static bool Paints(IBrush? brush) => brush switch
    {
        null => false,
        ISolidColorBrush solid => solid.Color.A > 0 && solid.Opacity > 0,
        _ => true
    };

    private static Color? FillOf(Visual visual)
    {
        var brush = visual switch
        {
            BorderPositioned positioned => positioned.Background,
            Border border => border.Background,
            Panel panel => panel.Background,
            PanelSectionBody body => body.Background,
            _ => null
        };
        if (brush is ISolidColorBrush solid && Paints(solid))
            return solid.Color;

        return null;
    }

    private static bool IsOutline(Visual visual) =>
        visual is BorderPositioned box && Paints(box.BorderBrush) && box.BorderThickness != default;

    private static bool IsGlyph(Visual visual) =>
        visual is TextBlock text && !string.IsNullOrWhiteSpace(text.Text) || visual is AppIcon or Image or GraphHistory;

    // The box of a text, an icon or a graph is the box of its row.
    private static Visual RowOf(Visual glyph, Visual root) =>
        glyph.GetVisualAncestors().OfType<Control>()
            .TakeWhile(control => control != root && control.Bounds.Height <= HighestRow)
            .LastOrDefault(control => control is TemplatedControl or Border) ?? glyph;

    // A control places a part on its canvas itself, as the handles of a ramp on the bar.
    private static bool IsOnACanvas(Visual visual) => visual.GetVisualAncestors().OfType<Canvas>().Any();

    // The handle of a list is a part of the list, and it can touch the last line.
    private static bool IsHandle(Visual visual) => visual.GetVisualAncestors().OfType<Border>().Any(border => border.Name == "resizeBorder");

    private static DrawnPart? PartOf(Visual visual, Visual root)
    {
        if (!IsShown(visual) || !IsOutline(visual) && !IsGlyph(visual))
            return null;

        var source = visual;
        if (IsGlyph(visual))
            source = RowOf(visual, root);

        var box = SeenBoxOf(visual, BoxIn(source, root), root);
        if (box.Width < 1 || box.Height < 1)
            return null;

        return new DrawnPart(visual, box);
    }

    // The surfaces that hold parts and have another color than what is behind them, and the dark box of a list, also with no items.
    // The surface of a button is a part of the button.
    private static List<DrawnPart> SurfacesIn(Control root, List<DrawnPart> parts) =>
        root.GetVisualDescendants()
            .Where(visual => IsShown(visual) && FillOf(visual) is { } fill && fill != visual.GetVisualAncestors().Select(FillOf).FirstOrDefault(color => color is not null))
            .Where(visual => !visual.GetVisualAncestors().Any(ancestor => ancestor is Button))
            .Where(visual => visual.TemplatedParent is ListBox || parts.Any(part => visual.IsVisualAncestorOf(part.Visual)))
            .Select(visual => new DrawnPart(visual, BoxIn(visual, root)))
            .ToList();

    private static bool IsHeader(DrawnPart part) =>
        part.Visual.GetVisualAncestors().OfType<ToggleButton>().Any(toggle => toggle.TemplatedParent is ExpanderIndented);

    private static bool IsInListOfCards(DrawnPart part) => part.Visual.FindAncestorOfType<ListCard>() is not null;

    private static ListPrefabSlot? SlotOf(DrawnPart part) => part.Visual.FindAncestorOfType<ListPrefabSlot>();

    private static SelectedTexture? SelectedTextureOf(DrawnPart part) => part.Visual.FindAncestorOfType<SelectedTexture>();

    // The open sections that end between the two parts. The header of a section with an empty body is a part of it too.
    private static int SectionsEndingBetween(DrawnPart above, DrawnPart below) =>
        above.Visual.GetVisualAncestors().OfType<ExpanderIndented>()
            .Count(section => section.IsExpanded && !section.IsVisualAncestorOf(below.Visual));

    private static List<double> GapsBetween(DrawnPart above, DrawnPart below, List<DrawnPart> surfaces)
    {
        var edges = surfaces.SelectMany(surface => new[] { surface.Box.Top, surface.Box.Bottom })
            .Where(edge => edge > above.Box.Bottom + Tolerance && edge < below.Box.Top - Tolerance)
            .Select(edge => Math.Round(edge, 1)).Distinct()
            .Append(Math.Round(above.Box.Bottom, 1)).Append(Math.Round(below.Box.Top, 1)).Order().ToList();
        return edges.Zip(edges.Skip(1), (top, bottom) => Math.Round(bottom - top, 1)).ToList();
    }

    private static bool TouchesASurface(DrawnPart part, List<DrawnPart> surfaces) =>
        surfaces.Any(surface => Math.Abs(surface.Box.Bottom - part.Box.Top) < Tolerance
            && surface.Box.Right > part.Box.Left + 1 && surface.Box.Left < part.Box.Right - 1
            && !surface.Visual.IsVisualAncestorOf(part.Visual));

    // Null when the space between the two parts is right.
    private static string? Mistake(DrawnPart above, DrawnPart below, List<DrawnPart> surfaces)
    {
        if (IsOnACanvas(below.Visual) || IsHandle(below.Visual))
            return null;

        if (TouchesASurface(below, surfaces) && !IsHeader(below))
            return "touches the surface above it";

        var gaps = GapsBetween(above, below, surfaces);
        var ending = SectionsEndingBetween(above, below);
        // The padding of the open section, then the gap of two sections, with no edge between them.
        if (gaps[^1] == 10 && ending > 0 && IsHeader(below))
            gaps[^1] = 2;

        if (gaps.Any(gap => gap is not (2 or 4 or 8)))
            return string.Join(" + ", gaps);

        if (IsHeader(above) && gaps[0] == 4)
            return "4 next to a group";

        var startsOrEndsAGroup = ending > 0 || IsHeader(below) || IsInListOfCards(above) != IsInListOfCards(below)
            || SlotOf(above) != SlotOf(below) || SelectedTextureOf(above) != SelectedTextureOf(below);
        if (startsOrEndsAGroup && gaps[^1] == 4)
            return "4 next to a group";

        return null;
    }

    private static string NameOf(DrawnPart part)
    {
        if (part.Visual is TextBlock text)
            return $"\"{text.Text}\"";

        return part.Visual.GetVisualAncestors().First(ancestor => ancestor is TemplatedControl).GetType().Name;
    }

    public static List<string> MistakesIn(Control root)
    {
        var parts = root.GetVisualDescendants().Select(visual => PartOf(visual, root)).OfType<DrawnPart>().OrderBy(part => part.Box.Top).ToList();
        var surfaces = SurfacesIn(root, parts);
        var mistakes = new List<string>();
        DrawnPart? lowest = null;

        foreach (var part in parts)
        {
            if (lowest is not null && part.Box.Top > lowest.Box.Bottom - Tolerance && Mistake(lowest, part, surfaces) is { } mistake)
                mistakes.Add($"{NameOf(lowest)}, then {NameOf(part)}: {mistake}");

            if (lowest is null || part.Box.Bottom >= lowest.Box.Bottom)
                lowest = part;
        }
        return mistakes.Concat(MistakesAtTheEndOfABody(root, parts.Concat(surfaces.Where(IsBoxOfAList)).ToList())).Concat(CutSectionsIn(root)).ToList();
    }

    // The sections whose header loses its left or right side, because a control around it clips.
    public static List<string> CutSectionsIn(Control root) =>
        root.GetVisualDescendants().OfType<ExpanderIndented>().Where(IsShown)
            .Where(section => IsCutAtASide(HeaderOf(section), root))
            .Select(section => $"\"{section.Header}\" is cut at its sides").ToList();

    private static Visual HeaderOf(ExpanderIndented section) =>
        section.GetVisualDescendants().OfType<BorderPositioned>().First(border => border.Name == "mainBorder");

    // A header that is scrolled out of the view is not cut.
    private static bool IsCutAtASide(Visual header, Visual root)
    {
        var box = BoxIn(header, root);
        var seen = SeenBoxOf(header, box, root);
        if (seen.Width < 1 || seen.Height < 1)
            return false;

        return seen.Left > box.Left + Tolerance || seen.Right < box.Right - Tolerance;
    }

    private static Rect SeenBoxOf(Visual visual, Rect box, Visual root)
    {
        foreach (var clip in visual.GetVisualAncestors().TakeWhile(ancestor => ancestor != root).Where(ancestor => ancestor.ClipToBounds))
            box = box.Intersect(BoxIn(clip, root));
        return box;
    }

    private static bool IsBoxOfAList(DrawnPart part) => part.Visual.TemplatedParent is ListBox;

    // The space from the last part of an open section or a card to its border is 8. A body that is higher than its content has no end to measure.
    private static IEnumerable<string> MistakesAtTheEndOfABody(Control root, List<DrawnPart> parts)
    {
        foreach (var body in root.GetVisualDescendants().OfType<PanelSectionBody>().Where(body => IsShown(body) && body.Bounds.Height < body.DesiredSize.Height + 1))
        {
            var last = parts.Where(part => body.IsVisualAncestorOf(part.Visual)).MaxBy(part => part.Box.Bottom);
            if (last is null)
                continue;

            var gap = Math.Round(BoxIn(body, root).Bottom - last.Box.Bottom, 1);
            if (gap != 8)
                yield return $"{NameOf(last)}, then the end of {EndOf(body)}: {gap}";
        }
    }

    private static string EndOf(PanelSectionBody body)
    {
        if (body.TemplatedParent is ExpanderIndented section)
            return $"\"{section.Header}\"";

        return "a card";
    }

    // Opens every section and every card, also the ones that appear in an open section.
    public static void OpenEverySection(Control root)
    {
        while (OpenTheClosedOnes(root))
            TestServiceProviderFactory.Pump();

        StopTheMoves(root);
        TestServiceProviderFactory.Pump();
    }

    private static bool OpenTheClosedOnes(Control root)
    {
        StopTheMoves(root);
        var sections = root.GetVisualDescendants().OfType<ExpanderIndented>().Where(section => !section.IsExpanded).ToList();
        var cards = root.GetVisualDescendants().OfType<Card>().Where(card => !card.IsExpanded).ToList();
        foreach (var section in sections)
            section.IsExpanded = true;
        foreach (var card in cards)
            card.IsExpanded = true;
        return sections.Count + cards.Count > 0;
    }

    private static void StopTheMoves(Control root)
    {
        foreach (var body in root.GetVisualDescendants().OfType<PanelCollapse>())
            body.Transitions = null;
    }
}
