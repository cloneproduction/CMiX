// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Shapes;
using Avalonia.Controls.Templates;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Tests.Support;
using CMiX.UI.Themes;
using Material.Icons;
using Xunit;

namespace CMiX.UI.Tests.Controls.Parts;

// An AppIcon takes the Foreground of its parent and has the size IconSize unless it sets its own.
public class AppIconTests
{
    [AvaloniaFact]
    public void Foreground_InABorderWithAForeground_TakesThatBrush()
    {
        var brush = new SolidColorBrush(Colors.Red);
        var icon = new AppIcon { IconKey = "Add" };
        var border = new Border { Child = icon };
        TextElement.SetForeground(border, brush);
        TestWindow.Show(border, 100, 100);

        Assert.Same(brush, icon.Foreground);
    }

    [AvaloniaFact]
    public void Foreground_AloneInTheWindow_IsForegroundBrush()
    {
        var icon = new AppIcon { IconKey = "Add" };
        TestWindow.Show(icon, 100, 100);

        var brush = Assert.IsAssignableFrom<ISolidColorBrush>(icon.Foreground);
        Assert.Equal(Tokens.Color("ForegroundBrush"), brush.Color);
    }

    [AvaloniaFact]
    public void Size_NotSet_IsIconSize()
    {
        var icon = new AppIcon { IconKey = "Add" };
        TestWindow.Show(icon, 100, 100);

        Assert.Equal(Tokens.Get<double>("IconSize"), icon.Size);
    }

    [AvaloniaFact]
    public void Size_SetLocally_WinsOverIconSize()
    {
        var icon = new AppIcon { IconKey = "Add", Size = 23 };
        TestWindow.Show(icon, 100, 100);

        Assert.Equal(23, icon.Size);
    }

    [AvaloniaFact]
    public void CategoryBrush_Set_IsTheForeground()
    {
        var brush = new SolidColorBrush(Colors.Green);
        var icon = new AppIcon { IconKey = "Add", CategoryBrush = brush };
        TestWindow.Show(icon, 100, 100);

        Assert.Same(brush, icon.Foreground);
    }

    [AvaloniaFact]
    public void IsMuted_OnACategoryIcon_IsIconMutedBrush()
    {
        var icon = new AppIcon { IconKey = "Add", CategoryBrush = new SolidColorBrush(Colors.Green) };
        IconState.SetIsMuted(icon, true);
        TestWindow.Show(icon, 100, 100);

        var brush = Assert.IsAssignableFrom<ISolidColorBrush>(icon.Foreground);
        Assert.Equal(Tokens.Color("IconMutedBrush"), brush.Color);
    }

    [AvaloniaFact]
    public void IsMuted_OnAnIconWithALocalForeground_KeepsThatBrush()
    {
        var brush = new SolidColorBrush(Colors.Orange);
        var icon = new AppIcon { IconKey = "Warning", Foreground = brush };
        IconState.SetIsMuted(icon, true);
        TestWindow.Show(icon, 100, 100);

        Assert.Same(brush, icon.Foreground);
    }

    [AvaloniaFact]
    public void IsMuted_OnALabel_KeepsTheForegroundOfItsParent()
    {
        var brush = new SolidColorBrush(Colors.Red);
        var icon = new AppIcon { IconKey = "Add" };
        var border = new Border { Child = icon };
        TextElement.SetForeground(border, brush);
        IconState.SetIsMuted(border, true);
        TestWindow.Show(border, 100, 100);

        Assert.Same(brush, icon.Foreground);
    }

    // The icon of the choice and the chevron: the box does not dim its content.
    [AvaloniaFact]
    public void IsEnabled_OfAComboBoxWithIcons_DimsEachIconAndBringsItBack()
    {
        var combo = new ComboBox
        {
            ItemsSource = new[] { "Add" },
            SelectedIndex = 0,
            ItemTemplate = new FuncDataTemplate<string>((key, _) => new ContentIconName { IconKey = key, Text = key }),
            IsEnabled = false,
        };
        TestWindow.Show(combo, 200, 100);
        Dispatcher.UIThread.RunJobs();
        var icons = combo.GetVisualDescendants().OfType<AppIcon>().ToList();

        Assert.Equal(2, icons.Count);
        Assert.All(icons, icon => Assert.Equal(Tokens.Get<double>("OpacityDisabled"), icon.Opacity));

        combo.IsEnabled = true;
        Dispatcher.UIThread.RunJobs();

        Assert.All(icons, icon => Assert.Equal(1, icon.Opacity));
    }

    [AvaloniaFact]
    public void IsEnabled_FalseInAnEntryThatDimsItself_KeepsTheOpacityOfTheIcon()
    {
        var icon = new AppIcon { IconKey = "Add" };
        var entry = new ContentControl { Content = icon, Theme = Tokens.Theme("ContentControlEntry"), IsEnabled = false };
        TestWindow.Show(entry, 200, 100);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(1, icon.Opacity);
    }

    // The same path as a kind and as a path, in the same entry.
    [AvaloniaFact]
    public void IconKey_OfAPath_HasTheBoxAndTheColorOfAKind()
    {
        Icons.Register("GridAsAPath", MaterialIconDataProvider.GetData(MaterialIconKind.Grid));
        Icons.Register("GridAsAKind", MaterialIconKind.Grid);
        var list = new ListBox
        {
            SelectionMode = SelectionMode.Multiple,
            ItemsSource = new[] { "GridAsAKind", "GridAsAPath" },
            ItemTemplate = new FuncDataTemplate<string>((key, _) => new ContentIconName { IconKey = key, Text = "Grid" }),
        };
        TestWindow.Show(list, 200, 200);
        var entries = list.GetVisualDescendants().OfType<ListBoxItem>().ToList();

        foreach (var isSelected in new[] { false, true })
        {
            foreach (var entry in entries)
                entry.IsSelected = isSelected;
            Dispatcher.UIThread.RunJobs();

            var (kind, path) = (Drawn(entries[0]), Drawn(entries[1]));
            Assert.Equal(kind.Box, path.Box);
            Assert.Equal(kind.Ink.X, path.Ink.X, 3);
            Assert.Equal(kind.Ink.Y, path.Ink.Y, 3);
            Assert.Equal(kind.Ink.Width, path.Ink.Width, 3);
            Assert.Equal(kind.Ink.Height, path.Ink.Height, 3);
            Assert.Equal(kind.Color, path.Color);
        }
    }

    private static (Rect Box, Rect Ink, Color Color) Drawn(ListBoxItem entry)
    {
        var icon = entry.GetVisualDescendants().OfType<AppIcon>().Single();
        var shape = icon.GetVisualDescendants().OfType<Shape>().Single();
        var ink = shape.RenderedGeometry!.Bounds.TransformToAABB(shape.TransformToVisual(entry)!.Value);
        return (new Rect(icon.TranslatePoint(default, entry)!.Value, icon.Bounds.Size), ink, ((ISolidColorBrush)shape.Fill!).Color);
    }

    [AvaloniaFact]
    public void IsMuted_OnAParentBorder_MutesTheCategoryIcon()
    {
        var icon = new AppIcon { IconKey = "Add", CategoryBrush = new SolidColorBrush(Colors.Green) };
        var border = new Border { Child = icon };
        TestWindow.Show(border, 100, 100);
        IconState.SetIsMuted(border, true);

        var brush = Assert.IsAssignableFrom<ISolidColorBrush>(icon.Foreground);
        Assert.Equal(Tokens.Color("IconMutedBrush"), brush.Color);
    }
}
