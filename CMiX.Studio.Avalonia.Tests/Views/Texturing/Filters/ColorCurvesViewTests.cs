// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Curves;
using CMiX.Core.Factories;
using CMiX.Core.Texturing.Filters;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Curves;
using CMiX.Studio.Avalonia.Views.Texturing.Filters;
using CMiX.UI.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using ViewColorCurves = CMiX.Studio.Avalonia.Views.ColorCurves;

namespace CMiX.Studio.Avalonia.Tests.Views.Texturing.Filters
{
    // The channel toggles of the ColorCurves view pick the curve of the editor, its ghosts and its brush.
    public class ColorCurvesViewTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private readonly ColorCurves filter =
            (ColorCurves)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(ColorCurves));

        private ViewColorCurves Show()
        {
            var view = new ViewColorCurves { DataContext = filter };
            windows.Add(new Window { Content = view, Width = 500, Height = 900 }).Show();
            Dispatcher.UIThread.RunJobs();
            return view;
        }

        private static EditorCurveValue EditorOf(Control view) =>
            view.GetVisualDescendants().OfType<EditorCurveValue>().Single();

        [AvaloniaFact]
        public void Show_ANewFilter_EditsMasterWithTheOtherFourAsGhosts()
        {
            var view = Show();
            var editor = EditorOf(view);

            Assert.Same(filter.Master, editor.Value);
            Assert.Equal(new[] { filter.Red, filter.Green, filter.Blue, filter.Alpha }, editor.Ghosts);
            Assert.Same(CurvePresets.Tone, editor.Presets);
        }

        private static RadioButton[] ChannelsOf(Control view) =>
            view.GetVisualDescendants().OfType<RadioButton>().ToArray();

        private static RadioButton ChannelOf(Control view, string letter) =>
            ChannelsOf(view).Single(button => Equals(button.Content, letter));

        [AvaloniaFact]
        public void ClickOnRed_FromMaster_SetsTheChannelAndEditsRed()
        {
            var view = Show();

            PointerInput.Click((Window)view.GetVisualRoot()!, PointerInput.CenterOf((Window)view.GetVisualRoot()!, ChannelOf(view, "R")));

            var editor = EditorOf(view);
            Assert.Equal(ColorCurvesChannel.Red, filter.Channel);
            Assert.Same(filter.Red, editor.Value);
            Assert.DoesNotContain(filter.Red, editor.Ghosts!);
            Assert.Equal(4, editor.Ghosts!.Count);
            Assert.Same(Application.Current!.FindResource("RedBrush"), editor.CurveBrush);
            Assert.Equal(new[] { "R" }, ChannelsOf(view).Where(button => button.IsChecked == true).Select(button => button.Content));
        }

        [AvaloniaFact]
        public void ClickOnMaster_FromBlue_SetsTheChannelAndChecksOnlyMaster()
        {
            filter.Channel = ColorCurvesChannel.Blue;
            var view = Show();
            Assert.Equal(new[] { "B" }, ChannelsOf(view).Where(button => button.IsChecked == true).Select(button => button.Content));

            PointerInput.Click((Window)view.GetVisualRoot()!, PointerInput.CenterOf((Window)view.GetVisualRoot()!, ChannelOf(view, "M")));

            Assert.Equal(ColorCurvesChannel.Master, filter.Channel);
            Assert.Same(filter.Master, EditorOf(view).Value);
            Assert.Equal(new[] { "M" }, ChannelsOf(view).Where(button => button.IsChecked == true).Select(button => button.Content));
        }

        [AvaloniaFact]
        public void Channels_Shown_AreTheLettersWithTheNamesAsTooltipsInTwoGroupsLeftOfTheShapes()
        {
            var view = Show();

            var channels = ChannelsOf(view);

            Assert.Equal(new[] { "M", "R", "G", "B", "A" }, channels.Select(button => button.Content));
            Assert.Equal(new[] { "Master", "Red", "Green", "Blue", "Alpha" }, channels.Select(button => ToolTip.GetTip(button)));
            Assert.Same(channels[1].Parent, channels[4].Parent);
            Assert.NotSame(channels[0].Parent, channels[1].Parent);
            var firstShape = EditorOf(view).GetVisualDescendants().OfType<ToggleButton>().First(toggle => toggle.Tag != null);
            Assert.True(channels[4].TranslatePoint(new Point(channels[4].Bounds.Width, 0), view)!.Value.X < firstShape.TranslatePoint(new Point(), view)!.Value.X);
        }

        [AvaloniaTheory]
        [InlineData(ColorCurvesChannel.Master, "TextBrush")]
        [InlineData(ColorCurvesChannel.Red, "RedBrush")]
        [InlineData(ColorCurvesChannel.Green, "GreenBrush")]
        [InlineData(ColorCurvesChannel.Blue, "BlueBrush")]
        [InlineData(ColorCurvesChannel.Alpha, "TextMutedBrush")]
        public void Convert_EveryChannel_GivesItsBrush(ColorCurvesChannel channel, string key)
        {
            var brush = new ColorCurvesChannelToBrushConverter().Convert(channel, typeof(object), null, System.Globalization.CultureInfo.InvariantCulture);

            Assert.NotNull(brush);
            Assert.Same(Application.Current!.FindResource(key), brush);
        }
    }
}
