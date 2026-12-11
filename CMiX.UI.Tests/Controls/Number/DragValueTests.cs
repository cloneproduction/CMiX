using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using CMiX.UI.Controls.Number;
using CMiX.UI.Tests.Support;
using CommunityToolkit.Mvvm.Input;
using Xunit;

namespace CMiX.UI.Tests.Controls.Number
{
    using Parts = CMiX.UI.Tests.Support.Parts;

    // The defaults and the steps of DragValue and DragValueInteger, the two way binding and Reset All.
    // The drag steps have one source, and Shift stays slower than the normal drag.
    public class DragValueTests
    {
        // DragValueInteger is a DragValue that starts as a whole number editor. It takes the same bindings.

        [AvaloniaFact]
        public void DragValueInteger_StartsAsWholeNumbers_WithStepsOfOne()
        {
            var box = new DragValueInteger();

            Assert.True(box.IsInteger);
            Assert.Equal(1.0, box.SmallChange);
            Assert.Equal(1.0, box.LargeChange);
            Assert.Equal(-10000.0, box.Minimum);
            Assert.Equal(10000.0, box.Maximum);
        }

        [AvaloniaFact]
        public void DragValue_IsNotAWholeNumberEditor_ByDefault()
        {
            var drag = new DragValue();

            Assert.False(drag.IsInteger);
            Assert.Equal(DragValue.DefaultSmallChange, drag.SmallChange);
        }

        [AvaloniaFact]
        public void DragValueInteger_BoundToAModel_FollowsItBothWays()
        {
            var model = new NumberValue(4);
            var box = new DragValueInteger { DataContext = model };
            box.Bind(DragValue.ValueProperty, new Binding("Value", BindingMode.TwoWay));
            TestWindow.Show(box, 300, 100);

            model.Value += 7;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(model.Value, box.Value);

            box.Value += 3;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(box.Value, model.Value);
        }

        [AvaloniaFact]
        public void TheMenu_HasResetAll_OnlyWhileTheCommandIsSet()
        {
            var ran = "";
            var box = new DragValueInteger
            {
                ResetCommand = new RelayCommand(() => ran += "reset"),
                ResetAllCommand = new RelayCommand(() => ran += "all")
            };
            TestWindow.Show(box, 300, 100);

            var headers = box.ContextMenu!.Items.OfType<MenuItem>().Where(i => i.Header is string h && h.StartsWith("Reset")).Select(i => i.Header).ToList();
            Assert.Equal(new object?[] { "Reset", "Reset All" }, headers);

            box.ContextMenu.Items.OfType<MenuItem>().Where(i => i.Header is string h && h.StartsWith("Reset")).Last().Command!.Execute(null);
            Assert.Equal("all", ran);

            box.ResetAllCommand = null!;
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(new object?[] { "Reset" }, box.ContextMenu!.Items.OfType<MenuItem>().Where(i => i.Header is string h && h.StartsWith("Reset")).Select(i => i.Header).ToList());
        }

        // A right press ends the edit with a cancel and opens no menu. A left press outside the edit box commits.

        private static DragValue NewEditedDragValue(Control other, out Window window)
        {
            var drag = new DragValue { Width = 200, Height = 30, Value = 4, ResetCommand = new RelayCommand(() => { }) };
            window = TestWindow.ShowWithoutClips(new StackPanel { Children = { drag, other } }, 300, 200);
            drag.IsEditing = true;
            Dispatcher.UIThread.RunJobs();
            Parts.Find<TextBox>(drag, "PART_TextBox").Text = "7";
            return drag;
        }

        [AvaloniaFact]
        public void RightPress_OutsideInEditMode_CancelsTheTextAndOpensNoMenu()
        {
            var other = new Border
            {
                Width = 100,
                Height = 30,
                Background = Brushes.Gray,
                ContextMenu = new ContextMenu { Items = { new MenuItem { Header = "Other" } } },
            };
            var drag = NewEditedDragValue(other, out var window);

            PointerInput.Click(window, other, MouseButton.Right);

            Assert.False(drag.IsEditing);
            Assert.Equal(4, drag.Value);
            Assert.False(other.ContextMenu!.IsOpen);
        }

        [AvaloniaFact]
        public void RightPress_OnItInEditMode_CancelsAndOpensNoResetMenu()
        {
            var drag = NewEditedDragValue(new Border(), out var window);

            PointerInput.Click(window, drag, MouseButton.Right);

            Assert.False(drag.IsEditing);
            Assert.Equal(4, drag.Value);
            Assert.False(drag.ContextMenu!.IsOpen);
        }

        [AvaloniaFact]
        public void RightPress_OnItNotEditing_OpensTheResetMenu()
        {
            var drag = new DragValue { Width = 200, Height = 30, ResetCommand = new RelayCommand(() => { }) };
            var window = TestWindow.ShowWithoutClips(drag, 300, 200);

            PointerInput.Click(window, drag, MouseButton.Right);

            Assert.True(drag.ContextMenu!.IsOpen);
        }

        [AvaloniaFact]
        public void LeftPress_OnTheTrailingButtonInEditMode_CommitsTheText()
        {
            var button = new Button { Content = "Assign" };
            var drag = new DragValue { Width = 200, Height = 30, Value = 4, TrailingContent = button };
            TestWindow.ShowWithoutClips(drag, 300, 200);
            drag.IsEditing = true;
            Dispatcher.UIThread.RunJobs();
            Parts.Find<TextBox>(drag, "PART_TextBox").Text = "7";

            PointerInput.Click((Window)TopLevel.GetTopLevel(drag)!, button, MouseButton.Left);

            Assert.False(drag.IsEditing);
            Assert.Equal(7, drag.Value);
        }

        // The drag steps have one source. Shift must stay slower than the normal drag.

        [AvaloniaFact]
        public void DragValue_ShiftStep_IsSmallerThanTheNormalStep()
        {
            var drag = new DragValue();

            Assert.Equal(DragValue.DefaultLargeChange, drag.LargeChange);
            Assert.Equal(DragValue.DefaultSmallChange, drag.SmallChange);
            Assert.True(drag.SmallChange < drag.LargeChange);
        }

        [AvaloniaFact]
        public void RangeValue_Steps_AreTheDragValueSteps()
        {
            var range = new RangeValue();

            Assert.Equal(DragValue.DefaultLargeChange, range.LargeChange);
            Assert.Equal(DragValue.DefaultSmallChange, range.SmallChange);
        }

        // The two themes share one template. Each draws the value with its own DisplayTemplate.

        [AvaloniaFact]
        public void DisplayTemplate_Default_ShowsTheValueWithThreeDecimals()
        {
            var drag = new DragValue { Value = 1.5 };
            TestWindow.Show(drag, 300, 100);

            Assert.Equal(1.5.ToString("N3"), Parts.Find<TextBlock>(drag, "valueDisplay").Text);
        }

        [AvaloniaFact]
        public void DisplayTemplate_Integer_ShowsAWholeNumber()
        {
            var drag = new DragValue { Value = 7, IsInteger = true };
            TestWindow.Show(drag, 300, 100);

            Assert.Equal(7.0.ToString("N0"), Parts.Find<TextBlock>(drag, "valueDisplay").Text);
        }

        [AvaloniaFact]
        public void DisplayTemplate_InlineCaption_ShowsTheCaptionInsideAndNoCaptionColumn()
        {
            var drag = new DragValue { Value = 2, Caption = "Size", Theme = Tokens.Theme("DragValueInlineCaption") };
            TestWindow.Show(drag, 300, 100);

            var area = Parts.Find<Border>(drag, "borderValueDisplay");
            Assert.Equal("Size", Parts.Find<TextBlock>(area, "captionDisplay").Text);
            Assert.Equal(2.0.ToString("N3"), Parts.Find<TextBlock>(area, "valueDisplay").Text);
            Assert.Equal(drag.Bounds.Width, area.Bounds.Width);
        }
    }
}
