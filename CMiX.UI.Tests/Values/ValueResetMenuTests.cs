using System.Windows.Input;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.ColorPicker;
using CMiX.UI.Controls.ColorRamp;
using CMiX.UI.Controls.Curves;
using CMiX.UI.Controls.Number;
using CMiX.UI.Controls.Vectors;
using CMiX.UI.Menus;
using CMiX.UI.Popups.Frames;
using CMiX.UI.Tests.Support;
using CMiX.UI.Values;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Xunit;

namespace CMiX.UI.Tests.Values
{
    // A value editor shows a Reset menu only when it can reset, and the menu must always work: the title,
    // Reset All, the vectors and the range.
    public class ValueResetMenuTests
    {
        // A value editor shows a Reset menu only when it can reset. The menu must always work.

        [AvaloniaFact]
        public void ColorPicker_InAWindow_HasNoResetMenu()
        {
            var window = TestWindow.Show(new ColorPickerFull(), 600, 900);

            var withReset = window.GetVisualDescendants().OfType<Control>().Where(ContextMenuOpener.HasMenu).ToList();

            Assert.Empty(withReset);
        }

        [AvaloniaFact]
        public void Slider_WithoutResetCommand_HasNoMenu()
        {
            var slider = new SliderCMiX();
            TestWindow.Show(slider, 600, 900);

            Assert.False(ContextMenuOpener.HasMenu(slider));
        }

        [AvaloniaFact]
        public void Slider_WithResetCommand_HasAResetMenuThatRunsIt()
        {
            var ran = false;
            var slider = new SliderCMiX { ResetCommand = new RelayCommand(() => ran = true) };
            TestWindow.Show(slider, 600, 900);

            var reset = Entries(slider).Where(i => i.Header is string h && h.StartsWith("Reset")).Single();
            MenuEntries.Click(reset);

            Assert.True(ran);
        }

        [AvaloniaFact]
        public void Slider_LosesTheMenu_WhenTheCommandIsRemoved()
        {
            var slider = new SliderCMiX { ResetCommand = new RelayCommand(() => { }) };
            TestWindow.Show(slider, 600, 900);
            Assert.True(ContextMenuOpener.HasMenu(slider));

            slider.ResetCommand = null!;

            Assert.False(ContextMenuOpener.HasMenu(slider));
        }

        [AvaloniaFact]
        public void DragValue_WithoutResetCommand_HasNoMenu()
        {
            var drag = new DragValue();
            TestWindow.Show(drag, 600, 900);

            Assert.False(ContextMenuOpener.HasMenu(drag));
        }

        [AvaloniaFact]
        public void DragValue_WithResetCommand_HasAResetMenuThatRunsIt()
        {
            var ran = false;
            var drag = new DragValue { ResetCommand = new RelayCommand(() => ran = true) };
            TestWindow.Show(drag, 600, 900);

            var reset = Entries(drag).Where(i => i.Header is string h && h.StartsWith("Reset")).Single();
            MenuEntries.Click(reset);

            Assert.True(ran);
        }

        // The menu of a value editor starts with the name of the control, then a line, then the entries.

        private static DragValue Show(DragValue box)
        {
            box.ResetCommand = new RelayCommand(() => { });
            TestWindow.Show(box, 300, 60);
            return box;
        }

        private static MenuItem[] Entries(Control box) => ContextMenuRequest.Open(box)!.Items.OfType<MenuItem>().ToArray();

        [AvaloniaFact]
        public void Title_ACaption_IsTheCaptionWithoutTheSpacesAtTheEnds()
        {
            var box = Show(new DragValue { Caption = " Position X" });

            Assert.Equal("Position X", PopupTitle.GetText(ContextMenuRequest.Open(box)!));
            Assert.Equal("Reset", Entries(box)[0].Header);
        }

        [AvaloniaFact]
        public void Title_ACaptionThatIsAPartOfTheName_IsTheControlTitle()
        {
            var box = new DragValue { Caption = "Y" };
            ControlTitle.SetText(box, "Position Y");
            Show(box);

            Assert.Equal("Position Y", PopupTitle.GetText(ContextMenuRequest.Open(box)!));
        }

        [AvaloniaFact]
        public void Title_WithoutAName_IsEmptyAndTheMenuStartsWithReset()
        {
            var box = Show(new DragValue());

            Assert.Equal(string.Empty, PopupTitle.GetText(ContextMenuRequest.Open(box)!));
            Assert.Equal("Reset", Entries(box)[0].Header);
        }

        [AvaloniaFact]
        public void Open_WithResetAll_StartsWithResetAndResetAll()
        {
            var box = new DragValue { Caption = "Position X", ResetAllCommand = new RelayCommand(() => { }) };
            Show(box);

            Assert.Equal(new object?[] { "Reset", "Reset All", "-", "Copy", "Paste" }, Entries(box).Select(r => r.Header).ToArray());
        }

        [AvaloniaFact]
        public void EditorRamp_WithResetCommand_HasTheEntriesWithoutResetAllAndAResetThatRunsIt()
        {
            var ran = false;
            var editor = new EditorRamp { Caption = "Ramp", ResetCommand = new RelayCommand(() => ran = true) };
            TestWindow.Show(editor, 300, 300);

            var entries = Entries(editor);
            Assert.Equal(new object?[] { "Reset", "-", "Copy", "Paste" }, entries.Select(r => r.Header).ToArray());
            Assert.DoesNotContain(entries, r => Equals(r.Header, "Reset All"));
            MenuEntries.Click(entries.Single(r => Equals(r.Header, "Reset")));

            Assert.True(ran);
        }

        [AvaloniaFact]
        public void EditorCurve_WithPresets_EndsWithThePresetsThatReplaceTheCurve()
        {
            var curve = CurveEdit.Identity();
            var invert = new[] { new CurvePoint(0f, 1f, CurvePointShape.Smooth, 0f), new CurvePoint(1f, 0f, CurvePointShape.Smooth, 0f) };
            var editor = new EditorCurve
            {
                Caption = "Curve",
                Curve = curve,
                ResetCommand = new RelayCommand(() => { }),
                Presets = new[] { new CurvePreset("Linear", CurveEdit.Identity().Points), new CurvePreset("Invert", invert) },
            };
            TestWindow.Show(editor, 300, 300);

            var entries = Entries(editor);
            Assert.Equal(new object?[] { "Reset", "-", "Copy", "Paste", "-", "Linear", "Invert" }, entries.Select(r => r.Header).ToArray());
            var preset = entries.Single(r => Equals(r.Header, "Invert"));
            Assert.True(MenuAnchor.GetReplacesData(preset));

            MenuEntries.Click(preset);

            Assert.Equal(invert, curve.Points);
        }

        [AvaloniaFact]
        public void EditorCurve_NewPresets_BuildTheMenuAgain()
        {
            var editor = new EditorCurve { ResetCommand = new RelayCommand(() => { }) };
            TestWindow.Show(editor, 300, 300);
            Assert.Equal(new object?[] { "Reset", "-", "Copy", "Paste" }, Entries(editor).Select(r => r.Header).ToArray());

            editor.Presets = new[] { new CurvePreset("Linear", CurveEdit.Identity().Points) };

            Assert.Equal(new object?[] { "Reset", "-", "Copy", "Paste", "-", "Linear" }, Entries(editor).Select(r => r.Header).ToArray());
        }

        // Each value of a vector or of a range has a Reset menu. The vectors also have Reset All.

        private class VectorModel : ObservableObject
        {
            public NumberValue X { get; } = new(5);
            public NumberValue Y { get; } = new(6);
            public NumberValue Z { get; } = new(7);
            public int ResetAllRuns { get; private set; }
            public ICommand ResetAllCommand { get; }

            public VectorModel() => ResetAllCommand = new RelayCommand(() => ResetAllRuns++);
        }

        private static List<DragValue> DragValuesOf(Control control) =>
            control.GetVisualDescendants().OfType<DragValue>().ToList();

        private static void Run(DragValue drag, string header)
        {
            var entry = Entries(drag).Single(i => Equals(i.Header, header));
            MenuEntries.Click(entry);
            drag.ContextMenu!.Close();
            Dispatcher.UIThread.RunJobs();
        }

        [AvaloniaFact]
        public void Vector2_EachValue_HasResetAndResetAll()
        {
            var model = new VectorModel();
            var vector = new EditorVector2 { DataContext = model };
            TestWindow.Show(vector, 600, 400);
            var drags = DragValuesOf(vector);

            Assert.Equal(2, drags.Count);
            Assert.All(drags, d => Assert.Equal(new object?[] { "Reset", "Reset All" }, Entries(d).Where(i => i.Header is string h && h.StartsWith("Reset")).Select(i => i.Header).ToArray()));

            model.X.Value = 1;
            model.Y.Value = 2;
            Run(drags[0], "Reset");
            Assert.Equal(0, model.X.Value);
            Assert.Equal(2, model.Y.Value);

            Run(drags[1], "Reset All");
            Assert.Equal(1, model.ResetAllRuns);
        }

        [AvaloniaFact]
        public void Vector3_EachValue_HasResetAndResetAll()
        {
            var model = new VectorModel();
            var vector = new EditorVector3 { DataContext = model };
            TestWindow.Show(vector, 600, 400);
            var drags = DragValuesOf(vector);

            Assert.Equal(3, drags.Count);
            Assert.All(drags, d => Assert.Equal(new object?[] { "Reset", "Reset All" }, Entries(d).Where(i => i.Header is string h && h.StartsWith("Reset")).Select(i => i.Header).ToArray()));

            model.Z.Value = 1;
            model.X.Value = 2;
            Run(drags[2], "Reset");
            Assert.Equal(0, model.Z.Value);
            Assert.Equal(2, model.X.Value);

            Run(drags[0], "Reset All");
            Assert.Equal(1, model.ResetAllRuns);
        }

        [AvaloniaFact]
        public void RangeValue_EachSide_HasItsOwnReset()
        {
            var left = 0;
            var right = 0;
            var range = new RangeValue
            {
                LeftResetCommand = new RelayCommand(() => left++),
                RightResetCommand = new RelayCommand(() => right++),
            };
            TestWindow.Show(range, 600, 400);
            var drags = DragValuesOf(range);

            Assert.Equal(2, drags.Count);
            Assert.All(drags, d => Assert.Equal(new object?[] { "Reset" }, Entries(d).Where(i => i.Header is string h && h.StartsWith("Reset")).Select(i => i.Header).ToArray()));

            Run(drags[0], "Reset");
            Assert.Equal((1, 0), (left, right));

            Run(drags[1], "Reset");
            Assert.Equal((1, 1), (left, right));
        }
    }
}
