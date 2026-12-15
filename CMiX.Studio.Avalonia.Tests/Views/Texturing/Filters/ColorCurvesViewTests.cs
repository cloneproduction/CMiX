// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Curves;
using CMiX.Core.Factories;
using CMiX.Core.Texturing.Filters;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Curves;
using CMiX.Studio.Avalonia.Views.Texturing.Filters;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using ViewColorCurves = CMiX.Studio.Avalonia.Views.ColorCurves;

namespace CMiX.Studio.Avalonia.Tests.Views.Texturing.Filters
{
    // The channel list of the ColorCurves view picks the curve of the editor, its ghosts and its brush.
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

        [AvaloniaFact]
        public void ChannelList_PickOfRed_SetsTheChannelAndEditsRed()
        {
            var view = Show();
            var list = view.GetVisualDescendants().OfType<ListBox>().Single(l => l.Name == "channelList");

            list.SelectedItem = ColorCurvesChannel.Red;
            Dispatcher.UIThread.RunJobs();

            var editor = EditorOf(view);
            Assert.Equal(ColorCurvesChannel.Red, filter.Channel);
            Assert.Same(filter.Red, editor.Value);
            Assert.DoesNotContain(filter.Red, editor.Ghosts!);
            Assert.Equal(4, editor.Ghosts!.Count);
            Assert.Same(Application.Current!.FindResource("RedBrush"), editor.CurveBrush);
        }

        [AvaloniaFact]
        public void ChannelList_Shown_ShowsTheLettersWithTheNamesAsTooltips()
        {
            var view = Show();
            var list = view.GetVisualDescendants().OfType<ListBox>().Single(l => l.Name == "channelList");

            var items = list.GetVisualDescendants().OfType<ListBoxItem>().ToArray();

            Assert.Equal(new[] { "M", "R", "G", "B", "A" }, items.Select(item => item.GetVisualDescendants().OfType<TextBlock>().Single().Text));
            Assert.Equal(new object[] { ColorCurvesChannel.Master, ColorCurvesChannel.Red, ColorCurvesChannel.Green, ColorCurvesChannel.Blue, ColorCurvesChannel.Alpha },
                items.Select(item => ToolTip.GetTip(item)));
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
