// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Markup.Xaml.Templates;
using Avalonia.Styling;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Shell.Networking;
using CMiX.Studio.Avalonia.Views.Shell.Networking;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Panels;
using CMiX.UI.Positioning;

namespace CMiX.Studio.Avalonia.Tests.Support;

// The lines of the engines in the frames of a side panel: the column names and the first engine in a block, the other engines in the list of a block.
// The list builds a line for each engine.
internal sealed class EngineLinesScreen
{
    private readonly ListBoxItem firstEntry = new();

    public EngineLinesScreen(TestWindows windows, double panelWidth, ICommand? removeCommand, params EngineRow[] rows)
    {
        firstEntry.Content = new EntryEngine { DataContext = rows[0], RemoveCommand = removeCommand };
        List = new ListBoxCMiX
        {
            Theme = Resource<ControlTheme>("ListBoxCMiXPlain"),
            MinItemCount = 5,
            ItemsPanel = Resource<ItemsPanelTemplate>("ItemsPanelEntries"),
            ItemsSource = rows.Skip(1).ToList(),
            ItemTemplate = new FuncDataTemplate<EngineRow>((_, _) => new EntryEngine { RemoveCommand = removeCommand })
        };
        foreach (var column in Enum.GetValues<EngineColumn>())
        {
            var name = new TextBlock { Text = column.ToString() };
            GridEngine.SetColumn(name, column);
            Names.Children.Add(name);
        }

        var gutter = Resource<Thickness>("ScrollBarGutter");
        var names = new Border { Margin = gutter, Padding = Resource<Thickness>("GapStartMD"), Child = Names };
        var blocks = new StackPanel
        {
            Children =
            {
                BlockOf(new StackPanel { Children = { names, new Border { Padding = gutter, Child = firstEntry } } }),
                BlockOf(List)
            }
        };
        var scroll = new ScrollViewer { Theme = Resource<ControlTheme>("ScrollViewerOverlayKeepOffset"), Content = blocks };
        Window = windows.Add(new Window { Width = panelWidth, Height = 600, Content = new BorderPositioned { Child = scroll } });
        Window.Show();
        TestServiceProviderFactory.Pump();
    }

    public Window Window { get; }

    // The line of the column names.
    public GridEngine Names { get; } = new();

    public ListBoxCMiX List { get; }

    // The engine outside the list, then the engines of the list.
    public List<EntryEngine> Entries => Window.GetVisualDescendants().OfType<EntryEngine>().ToList();

    public static GridEngine GridOf(EntryEngine entry) => entry.GetVisualDescendants().OfType<GridEngine>().Single();

    // The place that the line gives a part, in the window.
    public Rect PlaceOf(Control part)
    {
        var grid = part.GetVisualParent()!;
        return LayoutInformation.GetPreviousArrangeBounds(part)!.Value.TransformToAABB(grid.TransformToVisual(Window)!.Value);
    }

    public static T Resource<T>(string key) => (T)Application.Current!.FindResource(Application.Current.ActualThemeVariant, key)!;

    private static PanelSectionBody BlockOf(Control content)
    {
        var block = new PanelSectionBody { Content = content };
        block.Classes.Add("block");
        return block;
    }
}
