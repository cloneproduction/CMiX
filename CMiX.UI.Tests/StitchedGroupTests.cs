// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data.Converters;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.AttachedProperties;
using CMiX.UI.Controls.Boolean;
using CMiX.UI.Controls.ColorPicker;
using CMiX.UI.Controls.Enum;
using CMiX.UI.Controls.Number;
using CMiX.UI.Controls.String;
using CMiX.UI.Controls.Vector;
using CMiX.UI.Converters;
using CMiX.UI.Panels;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests
{
    // A group that is one value (a vector, a range) has no gap and one shared line: each field keeps its trailing edge,
    // the first keeps its leading edge too. Separate values on a card keep SpacingItem and a full outline each.
    public class StitchedGroupTests
    {
        private static double Line => Tokens.Get<Thickness>("OutlineThickness").Top;

        private static List<Border> ValueBorders(Control root) =>
            root.GetVisualDescendants().OfType<Border>().Where(border => border.Name == "borderValueDisplay").ToList();

        [AvaloniaFact]
        public void Show_AVector_SharesOneLineBetweenItsFields()
        {
            var vector = new Vector2 { Width = 200 };
            TestWindow.Show(vector, 300, 100);
            Dispatcher.UIThread.RunJobs();

            var panel = vector.GetVisualDescendants().OfType<StackPanelPositioned>().Single();
            var borders = ValueBorders(vector);

            Assert.Equal(Tokens.Get<double>("SpacingStitched"), panel.Spacing);
            Assert.Equal(0, panel.Spacing);
            Assert.Equal(new Thickness(Line), borders[0].BorderThickness);
            Assert.Equal(new Thickness(Line, 0, Line, Line), borders[1].BorderThickness);
        }

        [AvaloniaFact]
        public void Show_TwoValuesOnACard_KeepSpacingItem()
        {
            var card = new StackPanel
            {
                Spacing = Tokens.SpacingItem,
                Children = { new DragValue { Width = 200 }, new DragValue { Width = 200 } },
            };
            TestWindow.Show(card, 300, 100);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(Tokens.Get<double>("SpacingItem"), card.Spacing);
            Assert.All(ValueBorders(card), border => Assert.Equal(new Thickness(Line), border.BorderThickness));
        }

        [AvaloniaFact]
        public void StackPanelPositioned_Default_HasNoGapAndSharesTheLine()
        {
            var top = new DragValue { Width = 200 };
            var bottom = new DragValue { Width = 200 };
            var stack = new StackPanelPositioned { Children = { top, bottom } };
            TestWindow.Show(stack, 300, 100);
            Dispatcher.UIThread.RunJobs();

            var borders = ValueBorders(stack);

            Assert.Equal(Tokens.Get<double>("SpacingStitched"), stack.Spacing);
            Assert.Equal(0, stack.Spacing);
            Assert.True(PositionedControl.GetStitched(top));
            Assert.Equal(top.Bounds.Bottom, bottom.Bounds.Top);
            Assert.Equal(new Thickness(Line), borders[0].BorderThickness);
            Assert.Equal(new Thickness(Line, 0, Line, Line), borders[1].BorderThickness);
        }

        [AvaloniaFact]
        public void Show_ComboBoxesCaptionedInAColumn_JoinTheirValuesOnly()
        {
            var top = new ComboBoxCaptioned { Caption = "A", Width = 200, ItemsSource = new[] { "a", "b" } };
            var bottom = new ComboBoxCaptioned { Caption = "B", Width = 200, ItemsSource = new[] { "a", "b" } };
            var stack = new StackPanelPositioned { Children = { top, bottom } };
            TestWindow.Show(stack, 300, 100);
            Dispatcher.UIThread.RunJobs();

            var topBorder = Parts.Find<Border>(top.GetVisualDescendants().OfType<ToggleButton>().First(), "border");
            var bottomBorder = Parts.Find<Border>(bottom.GetVisualDescendants().OfType<ToggleButton>().First(), "border");

            Assert.Equal(new Thickness(Line), topBorder.BorderThickness);
            Assert.Equal(new Thickness(Line, 0, Line, Line), bottomBorder.BorderThickness);
            Assert.Equal(topBorder.TranslatePoint(default, stack)!.Value.X, bottomBorder.TranslatePoint(default, stack)!.Value.X);
            Assert.True(topBorder.TranslatePoint(default, stack)!.Value.X > 0);
        }

        [AvaloniaFact]
        public void Show_APopupInAStitchedColumn_DoesNotStitchItsContent()
        {
            var content = new Border();
            var popup = new Popup { Child = content };
            var field = new UserControl { Content = new Panel { Children = { popup } } };
            var stack = new StackPanelPositioned { Children = { field, new Border() } };
            TestWindow.Show(stack, 300, 100);
            Dispatcher.UIThread.RunJobs();

            Assert.True(PositionedControl.GetStitched(field));
            Assert.False(PositionedControl.GetStitched(content));
        }

        private static Control CreateButton(string kind) => kind switch
        {
            "ToggleButton" => new ToggleButton { Content = "A", Width = 40 },
            "ButtonIcon" => new ButtonIcon { IconKey = "Add" },
            _ => new Button { Content = "A", Width = 40 },
        };

        private static List<Thickness> ShowButtonEdges(string kind, StackPanel group)
        {
            var buttons = new[] { CreateButton(kind), CreateButton(kind), CreateButton(kind) };
            foreach (var button in buttons)
                group.Children.Add(button);
            ButtonLook.SetSurface(group, ButtonSurface.Raised);
            TestWindow.Show(group, 300, 300);
            Dispatcher.UIThread.RunJobs();
            return buttons.Select(button => Parts.Find<Border>(button, "border").BorderThickness).ToList();
        }

        [AvaloniaTheory]
        [InlineData("Button")]
        [InlineData("ToggleButton")]
        [InlineData("ButtonIcon")]
        public void Show_ButtonsInAStitchedRow_DropTheLeftEdgeAfterTheFirst(string kind)
        {
            var group = new StackPanelPositioned { Orientation = Orientation.Horizontal };

            var edges = ShowButtonEdges(kind, group);

            Assert.Equal(new Thickness(Line), edges[0]);
            Assert.Equal(new Thickness(0, Line, Line, Line), edges[1]);
            Assert.Equal(new Thickness(0, Line, Line, Line), edges[2]);
        }

        [AvaloniaTheory]
        [InlineData("Button")]
        [InlineData("ToggleButton")]
        [InlineData("ButtonIcon")]
        public void Show_ButtonsInAStitchedColumn_DropTheTopEdgeAfterTheFirst(string kind)
        {
            var group = new StackPanelPositioned { Orientation = Orientation.Vertical };

            var edges = ShowButtonEdges(kind, group);

            Assert.Equal(new Thickness(Line), edges[0]);
            Assert.Equal(new Thickness(Line, 0, Line, Line), edges[1]);
            Assert.Equal(new Thickness(Line, 0, Line, Line), edges[2]);
        }

        [AvaloniaTheory]
        [InlineData("Button")]
        [InlineData("ToggleButton")]
        [InlineData("ButtonIcon")]
        public void Show_ButtonsOutsideAStitchedGroup_KeepTheFullOutline(string kind)
        {
            var group = new StackPanel { Orientation = Orientation.Horizontal };

            var edges = ShowButtonEdges(kind, group);

            Assert.All(edges, edge => Assert.Equal(new Thickness(Line), edge));
        }

        [AvaloniaFact]
        public void DockPanelPositioned_Default_HasNoGapAndSharesTheLine()
        {
            var left = new Button { Content = "A", Width = 40 };
            var right = new Button { Content = "B", Width = 40 };
            DockPanel.SetDock(right, Dock.Right);
            var row = new DockPanelPositioned { Width = 200, Children = { right, left } };
            TestWindow.Show(row, 300, 100);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(Tokens.Get<double>("SpacingStitched"), row.HorizontalSpacing);
            Assert.Equal(0, row.HorizontalSpacing);
            Assert.True(PositionedControl.GetStitched(left));
            Assert.Equal(new Thickness(Line), Parts.Find<Border>(left, "border").BorderThickness);
            Assert.Equal(new Thickness(0, Line, Line, Line), Parts.Find<Border>(right, "border").BorderThickness);
        }

        [AvaloniaTheory]
        [InlineData("ContentControl")]
        [InlineData("Panel")]
        public void Show_AButtonInASlotOfAStitchedRow_TakesThePositionOfTheSlot(string slotKind)
        {
            var left = new Button { Content = "A", Width = 40 };
            var added = new Button { Content = "B" };
            Control slot = slotKind == "Panel" ? new Panel { Children = { added } } : new ContentControl();
            var row = new DockPanelPositioned { Width = 200, Children = { left, slot } };
            // The content of a slot can have its logical parent outside the row, as the AddContent of a view.
            var owner = new StackPanel { Children = { row } };
            if (slot is ContentControl contentControl)
            {
                ((ISetLogicalParent)added).SetParent(owner);
                contentControl.Content = added;
            }
            TestWindow.Show(owner, 300, 100);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(ControlPosition.Right, PositionedControl.GetPosition(added));
            Assert.True(PositionedControl.GetStitched(added));
            Assert.Equal(new Thickness(0, Line, Line, Line), Parts.Find<Border>(added, "border").BorderThickness);
        }

        [AvaloniaFact]
        public void Show_AFlatButtonIconInAStitchedRow_HasNoOutline()
        {
            var button = new ButtonIcon { IconKey = "Add" };
            var group = new StackPanelPositioned { Orientation = Orientation.Horizontal, Children = { button } };
            TestWindow.Show(group, 300, 100);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(default, Parts.Find<Border>(button, "border").BorderThickness);
        }

        private static Control CreateField(string kind) => kind switch
        {
            "SliderCMiX" => new SliderCMiX { Width = 60 },
            "SliderCMiXEditing" => new SliderCMiX { Width = 60 },
            "DragValueEditing" => new DragValue { Width = 60 },
            "DragValue" => new DragValue { Width = 60 },
            "TextBoxEditableEditing" => new TextBoxEditable { Width = 60, Text = "A" },
            _ => new TextBox { Width = 60, Text = "A" },
        };

        private static void StartEditing(Control field)
        {
            if (field is SliderCMiX slider)
                slider.IsEditing = true;
            if (field is DragValue value)
                value.IsEditing = true;
            if (field is TextBoxEditable name)
                name.IsEditing = true;
        }

        // The Border that draws the outline of the field: the track of a slider at rest, else the border of the text box.
        private static Thickness OutlineOf(string kind, Control field)
        {
            if (kind == "SliderCMiX")
                return Parts.Find<Border>(field, "sliderBorder").BorderThickness;
            // One field at a time is in edit mode: the template of a text box that left it is applied by hand.
            var textBox = field as TextBox ?? field.GetVisualDescendants().OfType<TextBox>().First();
            textBox.ApplyTemplate();
            Dispatcher.UIThread.RunJobs();
            return Parts.Find<Border>(textBox, "border").BorderThickness;
        }

        private static List<Thickness> ShowFieldEdges(string kind, StackPanel group)
        {
            var fields = new[] { CreateField(kind), CreateField(kind), CreateField(kind) };
            foreach (var field in fields)
                group.Children.Add(field);
            TestWindow.Show(group, 300, 300);
            Dispatcher.UIThread.RunJobs();
            if (kind.EndsWith("Editing"))
            {
                foreach (var field in fields)
                    StartEditing(field);
                Dispatcher.UIThread.RunJobs();
            }
            return fields.Select(field => OutlineOf(kind, field)).ToList();
        }

        [AvaloniaTheory]
        [InlineData("SliderCMiX")]
        [InlineData("SliderCMiXEditing")]
        [InlineData("DragValueEditing")]
        [InlineData("TextBox")]
        [InlineData("TextBoxEditableEditing")]
        public void Show_FieldsInAStitchedRow_DropTheLeftEdgeAfterTheFirst(string kind)
        {
            var group = new StackPanelPositioned { Orientation = Orientation.Horizontal };

            var edges = ShowFieldEdges(kind, group);

            Assert.Equal(new Thickness(Line), edges[0]);
            Assert.Equal(new Thickness(0, Line, Line, Line), edges[1]);
            Assert.Equal(new Thickness(0, Line, Line, Line), edges[2]);
        }

        [AvaloniaTheory]
        [InlineData("SliderCMiX")]
        [InlineData("SliderCMiXEditing")]
        [InlineData("DragValueEditing")]
        [InlineData("TextBox")]
        [InlineData("TextBoxEditableEditing")]
        public void Show_FieldsInAStitchedColumn_DropTheTopEdgeAfterTheFirst(string kind)
        {
            var group = new StackPanelPositioned { Orientation = Orientation.Vertical };

            var edges = ShowFieldEdges(kind, group);

            Assert.Equal(new Thickness(Line), edges[0]);
            Assert.Equal(new Thickness(Line, 0, Line, Line), edges[1]);
            Assert.Equal(new Thickness(Line, 0, Line, Line), edges[2]);
        }

        [AvaloniaTheory]
        [InlineData("SliderCMiX")]
        [InlineData("SliderCMiXEditing")]
        [InlineData("DragValueEditing")]
        [InlineData("TextBox")]
        [InlineData("TextBoxEditableEditing")]
        public void Show_FieldsOutsideAStitchedGroup_KeepTheFullOutline(string kind)
        {
            var group = new StackPanel { Orientation = Orientation.Horizontal };

            var edges = ShowFieldEdges(kind, group);

            Assert.All(edges, edge => Assert.Equal(new Thickness(Line), edge));
        }

        private static Thickness Convert(ControlPosition position, bool stitched)
        {
            var converter = new ControlPositionToBorderThicknessConverter();
            var values = new List<object?> { position, stitched };
            return Assert.IsType<Thickness>(converter.Convert(values, typeof(Thickness), null, CultureInfo.InvariantCulture));
        }

        [AvaloniaTheory]
        [InlineData(ControlPosition.Left, 1, 1, 1, 1)]
        [InlineData(ControlPosition.None, 0, 1, 1, 1)]
        [InlineData(ControlPosition.Right, 0, 1, 1, 1)]
        [InlineData(ControlPosition.Top, 1, 1, 1, 1)]
        [InlineData(ControlPosition.Middle, 1, 0, 1, 1)]
        [InlineData(ControlPosition.Bottom, 1, 0, 1, 1)]
        [InlineData(ControlPosition.All, 1, 1, 1, 1)]
        public void Convert_AStitchedPosition_KeepsItsTrailingEdgeAndTheFirstItsLeadingEdge(ControlPosition position, int left, int top, int right, int bottom)
        {
            Assert.Equal(new Thickness(left * Line, top * Line, right * Line, bottom * Line), Convert(position, stitched: true));
        }

        [AvaloniaTheory]
        [InlineData(ControlPosition.Left)]
        [InlineData(ControlPosition.None)]
        [InlineData(ControlPosition.Right)]
        [InlineData(ControlPosition.Top)]
        [InlineData(ControlPosition.Middle)]
        [InlineData(ControlPosition.Bottom)]
        [InlineData(ControlPosition.All)]
        public void Convert_APositionOutsideAStitchedGroup_KeepsTheFullOutline(ControlPosition position)
        {
            Assert.Equal(new Thickness(Line), Convert(position, stitched: false));
        }

        private static double Round => Tokens.Get<CornerRadius>("CornerRadiusAll").TopLeft;

        private static Thickness ConvertInColumn(ControlPosition position, ControlPosition column)
        {
            var converter = new ControlPositionToBorderThicknessConverter();
            var values = new List<object?> { position, true, column };
            return Assert.IsType<Thickness>(converter.Convert(values, typeof(Thickness), null, CultureInfo.InvariantCulture));
        }

        private static CornerRadius CornersInColumn(ControlPosition position, bool stitched, ControlPosition column)
        {
            var converter = new ControlPositionToCornerRadiusConverter();
            var values = new List<object?> { position, stitched, column };
            return Assert.IsType<CornerRadius>(((IMultiValueConverter)converter).Convert(values, typeof(CornerRadius), null, CultureInfo.InvariantCulture));
        }

        [AvaloniaTheory]
        [InlineData(ControlPosition.Left, ControlPosition.Top, 1, 1)]
        [InlineData(ControlPosition.None, ControlPosition.Top, 0, 1)]
        [InlineData(ControlPosition.Left, ControlPosition.Middle, 1, 0)]
        [InlineData(ControlPosition.None, ControlPosition.Bottom, 0, 0)]
        [InlineData(ControlPosition.Right, ControlPosition.Bottom, 0, 0)]
        [InlineData(ControlPosition.Bottom, ControlPosition.Bottom, 1, 0)]
        [InlineData(ControlPosition.All, ControlPosition.Bottom, 1, 1)]
        public void Convert_APositionInARowOfAColumn_KeepsTheTopEdgeOnlyInTheFirstRow(ControlPosition position, ControlPosition column, int left, int top)
        {
            Assert.Equal(new Thickness(left * Line, top * Line, Line, Line), ConvertInColumn(position, column));
        }

        [AvaloniaTheory]
        [InlineData(ControlPosition.Left, ControlPosition.Top, 1, 0, 0, 0)]
        [InlineData(ControlPosition.Right, ControlPosition.Top, 0, 1, 0, 0)]
        [InlineData(ControlPosition.None, ControlPosition.Top, 0, 0, 0, 0)]
        [InlineData(ControlPosition.Left, ControlPosition.Middle, 0, 0, 0, 0)]
        [InlineData(ControlPosition.Left, ControlPosition.Bottom, 0, 0, 0, 1)]
        [InlineData(ControlPosition.Right, ControlPosition.Bottom, 0, 0, 1, 0)]
        [InlineData(ControlPosition.Left, ControlPosition.All, 1, 0, 0, 1)]
        [InlineData(ControlPosition.Top, ControlPosition.Top, 1, 1, 0, 0)]
        [InlineData(ControlPosition.Middle, ControlPosition.Middle, 0, 0, 0, 0)]
        [InlineData(ControlPosition.All, ControlPosition.Bottom, 1, 1, 1, 1)]
        public void Convert_ACornerInAStitchedBlock_IsRoundOnlyAtTheOuterCorners(ControlPosition position, ControlPosition column, int topLeft, int topRight, int bottomRight, int bottomLeft)
        {
            var expected = new CornerRadius(topLeft * Round, topRight * Round, bottomRight * Round, bottomLeft * Round);
            Assert.Equal(expected, CornersInColumn(position, stitched: true, column));
        }

        [AvaloniaFact]
        public void Convert_ACornerOutsideAStitchedGroup_IgnoresTheColumn()
        {
            Assert.Equal(new CornerRadius(Round, 0, 0, Round), CornersInColumn(ControlPosition.Left, stitched: false, ControlPosition.Bottom));
        }

        private static Border InlineChoice(ListBoxCaptioned list, int index) =>
            Parts.Find<Border>(list.GetVisualDescendants().OfType<ListBox>().Single().ContainerFromIndex(index)!, "Bd");

        private static ListBoxCaptioned[] ShowTwoListsInAColumn()
        {
            var top = new ListBoxCaptioned { Caption = "A", Width = 300, ItemsSource = new[] { "a", "b", "c" } };
            var bottom = new ListBoxCaptioned { Caption = "B", Width = 300, ItemsSource = new[] { "a", "b", "c" } };
            TestWindow.Show(new StackPanelPositioned { Children = { top, bottom } }, 400, 200);
            Dispatcher.UIThread.RunJobs();
            return [top, bottom];
        }

        [AvaloniaFact]
        public void Show_InlineChoicesAsTheSecondItemOfAColumn_DropTheTopEdgeAndKeepTheLeftEdgeOnTheFirst()
        {
            var bottom = ShowTwoListsInAColumn()[1];

            Assert.Equal(new Thickness(Line, 0, Line, Line), InlineChoice(bottom, 0).BorderThickness);
            Assert.Equal(new Thickness(0, 0, Line, Line), InlineChoice(bottom, 1).BorderThickness);
            Assert.Equal(new Thickness(0, 0, Line, Line), InlineChoice(bottom, 2).BorderThickness);
            Assert.Equal(new CornerRadius(0, 0, 0, Round), InlineChoice(bottom, 0).CornerRadius);
            Assert.Equal(new CornerRadius(0), InlineChoice(bottom, 1).CornerRadius);
            Assert.Equal(new CornerRadius(0, 0, Round, 0), InlineChoice(bottom, 2).CornerRadius);
        }

        [AvaloniaFact]
        public void Show_InlineChoicesAsTheFirstItemOfAColumn_KeepTheTopEdgeAndRoundOnlyTheTop()
        {
            var top = ShowTwoListsInAColumn()[0];

            Assert.Equal(new Thickness(Line), InlineChoice(top, 0).BorderThickness);
            Assert.Equal(new Thickness(0, Line, Line, Line), InlineChoice(top, 1).BorderThickness);
            Assert.Equal(new CornerRadius(Round, 0, 0, 0), InlineChoice(top, 0).CornerRadius);
            Assert.Equal(new CornerRadius(0, Round, 0, 0), InlineChoice(top, 2).CornerRadius);
        }

        private static Control CreateJoined(string kind) => kind switch
        {
            "Button" or "ToggleButton" or "ButtonIcon" => CreateButton(kind),
            _ => CreateField(kind),
        };

        private static Thickness EdgesOf(string kind, Control control)
        {
            if (kind is "Button" or "ToggleButton" or "ButtonIcon")
                return Parts.Find<Border>(control, "border").BorderThickness;
            if (kind == "DragValue")
                return ValueBorders(control).Single().BorderThickness;
            return OutlineOf(kind, control);
        }

        [AvaloniaTheory]
        [InlineData("Button")]
        [InlineData("ToggleButton")]
        [InlineData("ButtonIcon")]
        [InlineData("SliderCMiX")]
        [InlineData("DragValue")]
        [InlineData("DragValueEditing")]
        [InlineData("TextBox")]
        [InlineData("TextBoxEditableEditing")]
        public void Show_ARowAsTheSecondItemOfAColumn_DropsTheTopEdgeAndKeepsTheLeftEdgeOnTheFirst(string kind)
        {
            var controls = new[] { CreateJoined(kind), CreateJoined(kind), CreateJoined(kind) };
            var row = new StackPanelPositioned { Orientation = Orientation.Horizontal };
            foreach (var control in controls)
                row.Children.Add(control);
            var column = new StackPanelPositioned { Children = { new Button { Content = "A" }, row } };
            ButtonLook.SetSurface(column, ButtonSurface.Raised);
            TestWindow.Show(column, 300, 300);
            Dispatcher.UIThread.RunJobs();
            if (kind.EndsWith("Editing"))
            {
                foreach (var control in controls)
                    StartEditing(control);
                Dispatcher.UIThread.RunJobs();
            }

            var edges = controls.Select(control => EdgesOf(kind, control)).ToList();

            Assert.Equal(new Thickness(Line, 0, Line, Line), edges[0]);
            Assert.Equal(new Thickness(0, 0, Line, Line), edges[1]);
            Assert.Equal(new Thickness(0, 0, Line, Line), edges[2]);
        }

        [AvaloniaFact]
        public void Show_AButtonInsideAColumnItemOutsideARow_KeepsTheFullOutline()
        {
            var inner = new Button { Content = "A" };
            var item = new UserControl { Content = new StackPanel { Children = { inner } } };
            var column = new StackPanelPositioned { Children = { new Button { Content = "B" }, item } };
            TestWindow.Show(column, 300, 200);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(ControlPosition.Bottom, PositionedControl.GetColumnPosition(inner));
            Assert.Equal(new Thickness(Line), Parts.Find<Border>(inner, "border").BorderThickness);
            Assert.Equal(Tokens.Get<CornerRadius>("CornerRadiusAll"), Parts.Find<Border>(inner, "border").CornerRadius);
        }

        private static Border SwatchOutline(Control swatch) => Parts.Find<Border>(swatch, "outline");

        private static Color OutlineColor(Border outline) => ((ISolidColorBrush)outline.BorderBrush!).Color;

        [AvaloniaFact]
        public void Show_ASwatch_HasTheWidgetOutlineAndTheHoverOutline()
        {
            var swatch = new ToggleButton { Theme = Tokens.Theme("ToggleButtonColor"), Background = Brushes.Red, Width = 60, Height = 20 };
            TestWindow.Show(swatch, 300, 100);
            Dispatcher.UIThread.RunJobs();
            var outline = SwatchOutline(swatch);

            Assert.Equal(new Thickness(Line), outline.BorderThickness);
            Assert.Equal(Tokens.Get<CornerRadius>("CornerRadiusAll"), outline.CornerRadius);
            Assert.Equal(Tokens.Color("OutlineWidgetBrush"), OutlineColor(outline));

            PseudoClassInput.Force(swatch, ":pointerover");

            Assert.Equal(Tokens.Color("OutlineWidgetHoverBrush"), OutlineColor(outline));
        }

        [AvaloniaFact]
        public void Show_SwatchesInAStitchedColumn_ShareOneLineAndRoundOnlyTheOuterCorners()
        {
            var top = new SelectorColor { Caption = "A", Width = 200 };
            var bottom = new SelectorColor { Caption = "B", Width = 200 };
            TestWindow.Show(new StackPanelPositioned { Children = { top, bottom } }, 300, 100);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(new Thickness(Line), SwatchOutline(top).BorderThickness);
            Assert.Equal(new Thickness(Line, 0, Line, Line), SwatchOutline(bottom).BorderThickness);
            Assert.Equal(new CornerRadius(Round, Round, 0, 0), SwatchOutline(top).CornerRadius);
            Assert.Equal(new CornerRadius(0, 0, Round, Round), SwatchOutline(bottom).CornerRadius);
            Assert.Equal(new CornerRadius(0, 0, Round, Round), RoundedClip.GetCornerRadius(Parts.Find<Border>(bottom, "clip")));
        }

        [AvaloniaFact]
        public void Show_ASwatchInAPopupOfAStitchedColumn_KeepsTheFullOutline()
        {
            var swatch = new ToggleButton { Theme = Tokens.Theme("ToggleButtonColor"), Background = Brushes.Red, Width = 60, Height = 20 };
            var popup = new Popup { Child = swatch };
            var field = new UserControl { Content = new Panel { Children = { popup } } };
            TestWindow.Show(new StackPanelPositioned { Children = { new Button { Content = "A" }, field } }, 300, 100);
            popup.IsOpen = true;
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(new Thickness(Line), SwatchOutline(swatch).BorderThickness);
            Assert.Equal(Tokens.Get<CornerRadius>("CornerRadiusAll"), SwatchOutline(swatch).CornerRadius);
        }
    }
}
