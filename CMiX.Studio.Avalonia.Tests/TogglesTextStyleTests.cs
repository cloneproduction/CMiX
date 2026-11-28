// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Texturing.Sources;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views;
using CMiX.UI.AttachedProperties;
using CMiX.UI.Controls.Boolean;
using CMiX.UI.Panels;
using CMiX.UI.Tests.Support;
using CommunityToolkit.Mvvm.Input;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests
{
    public class TogglesTextStyleTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private Window Host(Control content)
        {
            var window = windows.Add(new Window { Content = content, Width = 400, Height = 300 });
            window.Show();
            Dispatcher.UIThread.RunJobs();
            return window;
        }

        private static ToggleButtonCMiX Toggle(TogglesTextStyle control, string tip) =>
            control.GetVisualDescendants().OfType<ToggleButtonCMiX>().Single(t => Equals(ToolTip.GetTip(t), tip));

        [AvaloniaTheory]
        [InlineData(TextStyle.Normal, false, false)]
        [InlineData(TextStyle.Bold, true, false)]
        [InlineData(TextStyle.Italic, false, true)]
        [InlineData(TextStyle.BoldItalic, true, true)]
        public void Value_EachStyle_SetsTheTwoToggles(TextStyle style, bool bold, bool italic)
        {
            var control = new TogglesTextStyle { Caption = "Style" };
            Host(control);

            control.Value = style;

            Assert.Equal(bold, Toggle(control, "Bold").IsChecked);
            Assert.Equal(italic, Toggle(control, "Italic").IsChecked);
        }

        [AvaloniaFact]
        public void Click_BoldThenItalicThenBold_SetsTheValue()
        {
            var control = new TogglesTextStyle { Caption = "Style" };
            var window = Host(control);

            PointerInput.Click(window, Toggle(control, "Bold"), MouseButton.Left);
            Assert.Equal(TextStyle.Bold, control.Value);
            PointerInput.Click(window, Toggle(control, "Italic"), MouseButton.Left);
            Assert.Equal(TextStyle.BoldItalic, control.Value);
            PointerInput.Click(window, Toggle(control, "Bold"), MouseButton.Left);

            Assert.Equal(TextStyle.Italic, control.Value);
        }

        [AvaloniaFact]
        public void Reset_OnEitherToggle_RunsTheResetCommand()
        {
            var runs = 0;
            var control = new TogglesTextStyle { Caption = "Style", ResetCommand = new RelayCommand(() => runs++) };
            Host(control);

            foreach (var tip in new[] { "Bold", "Italic" })
                Toggle(control, tip).ContextMenu!.Items.OfType<MenuItem>().Single(i => Equals(i.Header, "Reset")).Command!.Execute(null);

            Assert.Equal(2, runs);
        }

        [AvaloniaFact]
        public void Position_MiddleOfAStack_GivesTheSharedBorderSquareCorners()
        {
            var control = new TogglesTextStyle { Caption = "Style" };
            Host(new StackPanelPositioned { Children = { new Border(), control, new Border() } });

            var border = control.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "borderContent");

            Assert.Equal(new CornerRadius(0), RoundedClip.GetCornerRadius(border));
        }

        private static Border BorderOf(ToggleButtonCMiX toggle) =>
            toggle.GetVisualDescendants().OfType<Border>().First(b => b.Name == "border");

        [AvaloniaFact]
        public void Show_AsTheSecondItemOfAColumn_DropsTheTopEdgeAndKeepsTheLeftEdgeOnTheFirst()
        {
            var control = new TogglesTextStyle { Caption = "Style" };
            Host(new StackPanelPositioned { Children = { new Button { Content = "A" }, control } });
            var line = ((Thickness)Application.Current!.FindResource("OutlineThickness")!).Top;
            var round = ((CornerRadius)Application.Current!.FindResource("CornerRadiusAll")!).TopLeft;

            var bold = BorderOf(Toggle(control, "Bold"));
            var italic = BorderOf(Toggle(control, "Italic"));

            Assert.Equal(bold.Bounds.Width, italic.TranslatePoint(default, bold)!.Value.X);
            Assert.Equal(new Thickness(line, 0, line, line), bold.BorderThickness);
            Assert.Equal(new Thickness(0, 0, line, line), italic.BorderThickness);
            Assert.Equal(new CornerRadius(0, 0, 0, round), bold.CornerRadius);
            Assert.Equal(new CornerRadius(0, 0, round, 0), italic.CornerRadius);
        }
    }
}
