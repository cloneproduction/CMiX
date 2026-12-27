// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Choices;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Controls.Paths;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Themes.ControlThemes;

// Every combo box has the one look of the ComboBox theme. A control that holds a combo paints no fill around it.
public class ComboBoxLookTests
{
    private static readonly string[] Items = ["A", "B", "C"];

    private static Border Toggle(ComboBox combo) => Parts.Find<Border>(Parts.Find<ToggleButton>(combo, "toggle"), "border");

    private static Color Fill(Border border) => ((ISolidColorBrush)border.Background!).Color;

    private static Color Outline(Border border) => ((ISolidColorBrush)border.BorderBrush!).Color;

    private static ComboBox Inner(Control holder) => holder.GetVisualDescendants().OfType<ComboBoxCMiX>().Single();

    private static IBrush? Background(Visual visual) => visual switch
    {
        Border border => border.Background,
        Panel panel => panel.Background,
        ContentPresenter presenter => presenter.Background,
        TemplatedControl control => control.Background,
        _ => null,
    };

    private static bool Paints(IBrush? brush)
    {
        if (brush is null)
            return false;
        if (brush is ISolidColorBrush solid)
            return solid.Color.A != 0 && solid.Opacity != 0;
        return true;
    }

    private static void AssertTheComboLook(ComboBox combo)
    {
        var toggle = Toggle(combo);
        Assert.Equal(Tokens.Color("SurfaceRaisedBrush"), Fill(toggle));
        Assert.Equal(Tokens.Color("OutlineWidgetBrush"), Outline(toggle));
    }

    private static void AssertNoFillAround(Control holder)
    {
        var painted = Inner(holder).GetVisualAncestors()
            .TakeWhile(visual => visual != holder)
            .Where(visual => Paints(Background(visual)))
            .Select(visual => visual.GetType().Name + " " + (visual as Control)?.Name)
            .ToList();
        Assert.Empty(painted);
    }

    [AvaloniaFact]
    public void Show_AComboBoxCMiX_HasTheComboLook()
    {
        var combo = new ComboBoxCMiX { ItemsSource = Items, SelectedItem = "A", Width = 200 };
        TestWindow.Show(combo, 300, 100);

        AssertTheComboLook(combo);
    }

    [AvaloniaFact]
    public void Show_AComboBoxCaptioned_HasTheComboLookOfAComboBoxCMiX()
    {
        var captioned = new ComboBoxCaptioned { Caption = "Mode", ItemsSource = Items, SelectedItem = "A", Width = 200 };
        TestWindow.Show(captioned, 300, 100);

        AssertTheComboLook(Inner(captioned));
    }

    [AvaloniaFact]
    public void Show_AComboBoxCaptioned_HasTheTemplateOfAComboBoxCMiX()
    {
        var plain = new ComboBoxCMiX { ItemsSource = Items, SelectedItem = "A", Width = 200 };
        var captioned = new ComboBoxCaptioned { Caption = "Mode", ItemsSource = Items, SelectedItem = "A", Width = 200 };
        TestWindow.Show(plain, 300, 100);
        TestWindow.Show(captioned, 300, 100);

        Assert.NotNull(plain.Template);
        Assert.Null(Inner(captioned).Theme);
        Assert.Same(plain.Template, Inner(captioned).Template);
    }

    [AvaloniaFact]
    public void Show_AComboBoxCaptioned_PaintsNoFillAroundItsCombo()
    {
        var captioned = new ComboBoxCaptioned { Caption = "Mode", ItemsSource = Items, SelectedItem = "A", Width = 200 };
        TestWindow.Show(captioned, 300, 100);

        AssertNoFillAround(captioned);
    }

    [AvaloniaFact]
    public void Show_AComboBoxPath_HasTheComboLookOfAComboBoxCMiX()
    {
        var path = new ComboBoxPath { Caption = "File", Width = 200 };
        TestWindow.Show(path, 300, 100);

        AssertTheComboLook(Inner(path));
    }

    [AvaloniaFact]
    public void Show_AComboBoxPath_PaintsNoFillAroundItsCombo()
    {
        var path = new ComboBoxPath { Caption = "File", Width = 200 };
        TestWindow.Show(path, 300, 100);

        AssertNoFillAround(path);
    }

    private static Thickness PaddingContent => Tokens.Get<Thickness>("PaddingContent");

    private static Rect BoxOf(Visual part, Visual box) => new(part.TranslatePoint(default, box)!.Value, part.Bounds.Size);

    // The text starts PaddingContent and SpacingContent after the outer edge, the chevron box ends PaddingContent before the outer right edge,
    // and the parts are SpacingContent apart.
    private static void AssertThePartsArePaddedFromTheOuterEdge(ToggleButton toggle)
    {
        var content = BoxOf(toggle.Presenter!, toggle);
        var text = toggle.Presenter!.GetVisualDescendants().OfType<TextBlock>().Single();
        var chevron = BoxOf(Parts.Find<Chevron>(toggle, "PART_Chevron"), toggle);

        Assert.Equal(Tokens.EntryHeight, toggle.Bounds.Height);
        Assert.Equal(PaddingContent.Left + Tokens.Get<double>("SpacingContent"), BoxOf(text, toggle).X + text.Padding.Left, 3);
        Assert.Equal(Tokens.Get<double>("IconSize"), chevron.Width, 3);
        Assert.Equal(toggle.Bounds.Width - PaddingContent.Right, chevron.Right, 3);
        Assert.Equal(Tokens.Get<double>("SpacingContent"), chevron.X - content.Right, 3);
    }

    [AvaloniaFact]
    public void Show_AToggleButtonComboBox_PadsItsPartsFromTheOuterEdge()
    {
        var toggle = new ToggleButton { Theme = Tokens.Theme("ToggleButtonComboBox"), Content = "Preset", HorizontalAlignment = HorizontalAlignment.Left };
        TestWindow.Show(toggle, 300, 100);

        AssertThePartsArePaddedFromTheOuterEdge(toggle);
    }

    [AvaloniaFact]
    public void Show_AComboBox_PadsThePartsOfItsToggleFromTheOuterEdge()
    {
        var combo = new ComboBox { ItemsSource = Items, SelectedIndex = 0, HorizontalAlignment = HorizontalAlignment.Left };
        TestWindow.Show(combo, 300, 100);

        AssertThePartsArePaddedFromTheOuterEdge(Parts.Find<ToggleButton>(combo, "toggle"));
    }

    [AvaloniaFact]
    public void Show_AComboBoxIcon_PadsThePartsOfItsToggleFromTheOuterEdge()
    {
        var combo = new ComboBox { Theme = Tokens.Theme("ComboBoxIcon"), ItemsSource = Items, SelectedIndex = 0 };
        TestWindow.Show(combo, 300, 100);

        AssertThePartsArePaddedFromTheOuterEdge(Parts.Find<ToggleButton>(combo, "toggle"));
    }

    // The box of a ComboBoxWithButton is square: the chevron box with PaddingContent at each side, and no content part.
    [AvaloniaFact]
    public void Show_AComboBoxWithButton_IsASquareBoxWithOneChevronInTheMiddle()
    {
        var combo = new ComboBox { Theme = Tokens.Theme("ComboBoxWithButton"), ItemsSource = Items, SelectedIndex = 0 };
        TestWindow.Show(combo, 300, 100);

        var toggle = Parts.Find<ToggleButton>(combo, "toggle");
        var chevron = BoxOf(Assert.Single(combo.GetVisualDescendants().OfType<Chevron>()), toggle);
        Assert.False(toggle.Presenter!.IsVisible);
        Assert.Equal(new Size(Tokens.EntryHeight, Tokens.EntryHeight), toggle.Bounds.Size);
        Assert.Equal(PaddingContent.Left, chevron.X, 3);
        Assert.Equal(toggle.Bounds.Width - PaddingContent.Right, chevron.Right, 3);
    }

    [AvaloniaFact]
    public void Open_AComboBoxWithAnEntryLongerThanTheList_TrimsTheEntryText()
    {
        var combo = new ComboBox { ItemsSource = new[] { "An entry with a text much longer than the narrow box" }, Width = 100 };
        TestWindow.Show(combo, 300, 200);

        combo.IsDropDownOpen = true;
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();

        var popup = combo.GetVisualDescendants().OfType<Popup>().Single(part => part.Name == "PART_Popup");
        var item = popup.Child!.GetVisualDescendants().OfType<ComboBoxItem>().Single();
        var text = item.GetVisualDescendants().OfType<TextBlock>().Single();
        Assert.Contains(text.TextLayout.TextLines, line => line.HasCollapsed);
    }
}
