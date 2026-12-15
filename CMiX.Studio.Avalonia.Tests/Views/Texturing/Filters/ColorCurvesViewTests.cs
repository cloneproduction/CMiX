// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core;
using CMiX.Core.Curves;
using CMiX.Core.Factories;
using CMiX.Core.Texturing.Filters;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Curves;
using CMiX.Studio.Avalonia.Views.Texturing.Filters;
using CMiX.UI.Controls.Buttons;
using CMiX.UI.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using EditorCurve = CMiX.UI.Controls.Curves.EditorCurve;
using ViewColorCurves = CMiX.Studio.Avalonia.Views.ColorCurves;

namespace CMiX.Studio.Avalonia.Tests.Views.Texturing.Filters
{
    // The channel toggles of the ColorCurves view pick the curve of the editor, its ghosts and its brush. Reset All resets the five curves.
    public class ColorCurvesViewTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private readonly IServiceProvider provider;
        private readonly ColorCurves filter;

        public ColorCurvesViewTests()
        {
            provider = TestServiceProviderFactory.Create();
            filter = (ColorCurves)provider.GetRequiredService<ControlFactory>().Create(typeof(ColorCurves));
        }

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

        private static Rect BoundsIn(Control view, Control control) =>
            new(control.TranslatePoint(new Point(), view)!.Value, control.Bounds.Size);

        private static EditorCurve GraphOf(Control view) =>
            view.GetVisualDescendants().OfType<EditorCurve>().Single();

        [AvaloniaFact]
        public void Channels_Shown_AreTheLettersWithTheNamesAsTooltipsInTwoGroupsAboveTheGraph()
        {
            var view = Show();

            var channels = ChannelsOf(view);

            Assert.Equal(new[] { "M", "R", "G", "B", "A" }, channels.Select(button => button.Content));
            Assert.Equal(new[] { "Master", "Red", "Green", "Blue", "Alpha" }, channels.Select(button => ToolTip.GetTip(button)));
            Assert.Same(channels[1].Parent, channels[4].Parent);
            Assert.NotSame(channels[0].Parent, channels[1].Parent);
            Assert.Equal(0, BoundsIn(view, channels[0]).X);
            Assert.True(BoundsIn(view, channels[4]).Bottom < BoundsIn(view, GraphOf(view)).Y);
        }

        private static ButtonIcon ResetAllOf(Control view) =>
            view.GetVisualDescendants().OfType<ButtonIcon>().Single(button => button.Name == "resetAllButton");

        [AvaloniaFact]
        public void ResetAll_Shown_IsTheResetIconAtTheRightEndOfTheChannelLine()
        {
            var view = Show();

            var resetAll = ResetAllOf(view);
            var channels = ChannelsOf(view);

            Assert.Equal("Reset", resetAll.IconKey);
            Assert.Equal("Reset all channels", resetAll.Tip);
            Assert.Equal(BoundsIn(view, channels[0]).Center.Y, BoundsIn(view, resetAll).Center.Y, 1);
            Assert.True(BoundsIn(view, resetAll).X > BoundsIn(view, channels[4]).Right);
            Assert.Equal(BoundsIn(view, GraphOf(view)).Right, BoundsIn(view, resetAll).Right, 1);
        }

        [AvaloniaFact]
        public void ClickOnResetAll_AfterAChangeOfEveryCurve_ResetsTheFive()
        {
            provider.GetRequiredService<ControlRegistry>().ActivateAll();
            var curves = new[] { filter.Master, filter.Red, filter.Green, filter.Blue, filter.Alpha };
            var changed = new Curve(new[]
            {
                new CurvePoint(0f, 0.2f, CurvePointShape.Smooth, 0f),
                new CurvePoint(1f, 0.8f, CurvePointShape.Smooth, 0f),
            });
            foreach (var curve in curves)
                curve.Value = changed;
            var view = Show();

            PointerInput.Click((Window)view.GetVisualRoot()!, PointerInput.CenterOf((Window)view.GetVisualRoot()!, ResetAllOf(view)));

            Assert.All(curves, curve => Assert.Equal(Curve.Identity(), curve.Value));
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

        [AvaloniaTheory]
        [InlineData(ColorCurvesChannel.Master)]
        [InlineData(ColorCurvesChannel.Red)]
        [InlineData(ColorCurvesChannel.Green)]
        [InlineData(ColorCurvesChannel.Blue)]
        [InlineData(ColorCurvesChannel.Alpha)]
        public void BrushesOf_EveryChannel_FollowTheOrderOfTheGhostsWithMasterAndAlphaGray(ColorCurvesChannel channel)
        {
            var ghosts = ColorCurvesGhostsConverter.GhostsOf(filter, channel);

            var brushes = ColorCurvesGhostBrushesConverter.BrushesOf(channel);

            Assert.Equal(ghosts.Count, brushes.Count);
            for (var i = 0; i < ghosts.Count; i++)
                Assert.Same(ExpectedGhostBrush(ghosts[i]), brushes[i]);
        }

        private object? ExpectedGhostBrush(object ghost)
        {
            if (ghost == filter.Red)
                return Application.Current!.FindResource("RedBrush");
            if (ghost == filter.Green)
                return Application.Current!.FindResource("GreenBrush");
            if (ghost == filter.Blue)
                return Application.Current!.FindResource("BlueBrush");
            return null;
        }

        [AvaloniaFact]
        public void Show_ANewFilter_GivesTheEditorTheBrushesOfTheGhosts()
        {
            var view = Show();
            var editor = EditorOf(view);
            var expected = new[]
            {
                Application.Current!.FindResource("RedBrush"),
                Application.Current!.FindResource("GreenBrush"),
                Application.Current!.FindResource("BlueBrush"),
                null,
            };

            Assert.Equal<object?>(expected, editor.GhostBrushes!);
            Assert.Equal<object?>(expected, view.GetVisualDescendants().OfType<EditorCurve>().Single().GhostBrushes!);
        }
    }
}
