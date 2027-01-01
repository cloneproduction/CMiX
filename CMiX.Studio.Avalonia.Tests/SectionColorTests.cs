// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.VisualTree;
using CMiX.Core.Compositing;
using CMiX.Studio.Avalonia.Shell.Areas;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Shell.Areas;
using CMiX.Studio.Avalonia.Views.Shell.Dialogs;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Panels;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests;

// Every section of the Studio keeps the color it has: the path of the section, then its Background.
// The expected list is SectionColorTests.expected.txt, next to this file.
public class SectionColorTests : IDisposable
{
    // Higher than the cards of every filter with open sections, so the body of every card is near the view.
    private const double HeightForEveryBody = 50000;

    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private static string[] Expected() =>
        File.ReadAllLines(Path.Combine(SourceTree.Root(), "CMiX.Studio.Avalonia.Tests", "SectionColorTests.expected.txt"))
            .Where(line => line.Length > 0)
            .ToArray();

    private static string Text(object? header) => header switch
    {
        null => "",
        string text => text,
        TextBlock block => block.Text ?? "",
        _ => header.GetType().Name
    };

    private static string ColorName(IBrush? brush)
    {
        foreach (var key in new[] { "SurfacePanelBrush", "SurfaceCardBrush", "SurfaceRaisedBrush" })
        {
            if (ReferenceEquals(brush, Application.Current!.FindResource(key)))
                return key;
        }

        if (brush is ISolidColorBrush solid)
            return solid.Color.ToString();
        return brush?.GetType().Name ?? "null";
    }

    private static string PathOf(ExpanderIndented section)
    {
        var names = new List<string> { Text(section.Header) };
        foreach (var ancestor in section.GetVisualAncestors())
        {
            if (ancestor is ExpanderIndented outer)
                names.Add(Text(outer.Header));
            if (ancestor is Card card)
                names.Add("[" + card.Title + "]");
        }

        names.Reverse();
        return string.Join(" / ", names);
    }

    // Opens every section and every card, so the sections inside them show.
    private static void OpenAll(Visual root)
    {
        for (var pass = 0; pass < 4; pass++)
        {
            foreach (var card in root.GetVisualDescendants().OfType<Card>().ToList())
                card.IsExpanded = true;
            foreach (var expander in root.GetVisualDescendants().OfType<Expander>().ToList())
                expander.IsExpanded = true;
            TestServiceProviderFactory.Pump();
        }
    }

    private static void Record(Visual root, int cards, SortedSet<string> colors)
    {
        OpenAll(root);
        CardBodies.AssertEveryOneIsInTheWindow(root, cards);
        foreach (var section in root.GetVisualDescendants().OfType<ExpanderIndented>())
            colors.Add(PathOf(section) + " = " + ColorName(section.Background));
    }

    private static void AddEveryFilter(Layer layer)
    {
        var filters = typeof(CMiX.Studio.Avalonia.Views.Texturing.PanelFilter).Assembly.GetTypes()
            .Where(type => type.IsSubclassOf(typeof(CMiX.Studio.Avalonia.Views.Texturing.PanelFilter)))
            .Select(type => typeof(CMiX.Core.Texturing.Filters.Blur).Assembly.GetType("CMiX.Core.Texturing.Filters." + type.Name))
            .Where(type => type is not null)
            .OrderBy(type => type!.Name);
        foreach (var filter in filters)
            layer.TextureModifierManager.Edits.AddItem(filter!);
    }

    private SortedSet<string> RecordEverySection()
    {
        var colors = new SortedSet<string>(StringComparer.Ordinal);

        var (_, window, viewModel) = windows.ShowMainWindow();
        var height = window.Height;
        viewModel.Project.CompositionManager.Edits.AddItem(typeof(Composition));
        var composition = (Composition)viewModel.Project.CompositionManager.ManagerData.Items[0];
        composition.LayerManager.Edits.AddItem(typeof(Layer));
        var layer = (Layer)composition.LayerManager.ManagerData.Items[0];
        layer.ModelEntityManager.Edits.AddItem(typeof(CMiX.Core.Entities.Entity));
        layer.ModelEntityManager.Edits.AddItem(typeof(CMiX.Core.Entities.FullscreenQuad));
        layer.ModelEntityManager.Edits.AddItem(typeof(CMiX.Core.Entities.TextEntity));
        layer.CameraManager.Edits.AddItem(typeof(CMiX.Core.Rendering.Cameras.Camera));
        layer.LightManager.Edits.AddItem(typeof(CMiX.Core.Rendering.Lights.LightEntity));
        AddEveryFilter(layer);
        TestServiceProviderFactory.Pump();
        TestServiceProviderFactory.ExpandAll(viewModel.ProjectTree);
        TestServiceProviderFactory.Pump();

        TestServiceProviderFactory.ShowChoice(window, PanelChoice.Inspector, PanelSidePosition.Right);
        var inspector = window.GetVisualDescendants().OfType<PanelInspector>().Single();
        foreach (var node in viewModel.ProjectTree.VisibleNodes().ToList())
        {
            // Only the layer has cards. A window of this height is slow.
            window.Height = node.Item is Layer ? HeightForEveryBody : height;
            viewModel.ProjectTree.Inspector.Inspect(node);
            TestServiceProviderFactory.Pump();
            Record(inspector, CardBodies.CountFor(node.Item), colors);
        }
        window.Height = height;

        foreach (var choice in PanelChoice.All.Where(choice => choice != PanelChoice.Inspector && choice != PanelChoice.Tree))
        {
            TestServiceProviderFactory.ShowChoice(window, choice, PanelSidePosition.Right);
            TestServiceProviderFactory.Pump();
            Record(window, 0, colors);
        }

        var preferences = TestServiceProviderFactory.Create().GetRequiredService<Preferences>();
        var dialog = new DialogPreferences { DataContext = preferences };
        windows.Add(new Window { Content = dialog, Width = 1000, Height = 800 }).Show();
        foreach (var page in Enum.GetValues<PreferencesPage>())
        {
            preferences.Page = page;
            TestServiceProviderFactory.Pump();
            Record(dialog, 0, colors);
        }

        return colors;
    }

    [AvaloniaFact]
    public void Background_EverySection_KeepsItsColor()
    {
        var expected = Expected();

        var colors = RecordEverySection();

        var missing = expected.Except(colors).Select(line => "- " + line);
        var added = colors.Except(expected).Select(line => "+ " + line);
        var differences = missing.Concat(added).ToList();
        Assert.True(differences.Count == 0, "The colors of the sections differ:\n" + string.Join("\n", differences));
    }
}
