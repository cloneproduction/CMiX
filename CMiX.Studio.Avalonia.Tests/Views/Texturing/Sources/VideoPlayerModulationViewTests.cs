using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Texturing.Sources;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Modulation;
using CMiX.UI.Controls.Buttons;
using CMiX.UI.Controls.Toggles;
using CMiX.UI.Controls.Number;
using CMiX.UI.Positioning;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Texturing.Sources
{
    public class VideoPlayerModulationViewTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private (VideoPlayer Player, CMiX.Studio.Avalonia.Views.VideoPlayer View) Show()
        {
            var provider = TestServiceProviderFactory.Create();
            var player = (VideoPlayer)provider.GetRequiredService<ControlFactory>().Create(typeof(VideoPlayer));

            var view = new CMiX.Studio.Avalonia.Views.VideoPlayer { DataContext = player };
            var window = windows.Add(new Window { Content = view, Width = 500, Height = 700 });
            window.Show();
            Dispatcher.UIThread.RunJobs();
            return (player, view);
        }

        private static ToggleButtonCMiX PlayToggle(CMiX.Studio.Avalonia.Views.VideoPlayer view) =>
            view.GetVisualDescendants().OfType<ToggleButtonCMiX>().Single(t => (t.Content as string) == "Play");

        private static ButtonMomentary DoSeekButton(CMiX.Studio.Avalonia.Views.VideoPlayer view) =>
            view.GetVisualDescendants().OfType<ButtonMomentary>().Single();

        [AvaloniaFact]
        public void Show_PlayToggle_HasAModulatorAssignButtonAtItsRight()
        {
            var (player, view) = Show();

            var toggle = PlayToggle(view);

            var assign = view.GetVisualDescendants().OfType<ButtonModulatorAssign>()
                .Single(a => ReferenceEquals(a.GetVisualParent(), toggle.GetVisualParent()));
            Assert.Same(player.ModulatorManager, assign.ModulatorManager);
            Assert.True(assign.TranslatePoint(new Point(0, 0), view)!.Value.X > toggle.TranslatePoint(new Point(0, 0), view)!.Value.X);
        }

        [AvaloniaFact]
        public void PlayToggle_APlayingValue_FollowsIt()
        {
            var (player, view) = Show();
            var toggle = PlayToggle(view);
            Assert.True(toggle.IsChecked);

            player.Playing.Value = false;
            Dispatcher.UIThread.RunJobs();

            Assert.False(toggle.IsChecked);
        }

        [AvaloniaFact]
        public void Click_PlayToggleWhileAModulatorIsBound_ChangesNothing()
        {
            var (player, view) = Show();
            player.ModulatorManager.AddItem(typeof(LFOModulator));
            var lfo = (LFOModulator)player.ModulatorManager.ManagerData.Items[0];
            var gate = lfo.Outputs.Single(o => o is ModulatorOutput<bool>);
            var toggle = PlayToggle(view);
            Assert.True(toggle.IsHitTestVisible);

            player.Playing.SetModulatorCommand.Execute(new ModulatorOutputSelection(lfo, gate));
            TestServiceProviderFactory.Pump();

            Assert.False(toggle.IsHitTestVisible);
        }

        [AvaloniaFact]
        public void Show_PlayAndDoSeek_KeepTheCaptionSpaceAndTheWidthOfAValueRow()
        {
            var (_, view) = Show();
            var play = PlayToggle(view);
            var doSeek = DoSeekButton(view);
            var seekFrame = view.GetVisualDescendants().OfType<Border>()
                .First(b => b.Name == "mainBorder" && b.FindAncestorOfType<DragValue>() is not null);

            double Left(Control c) => c.TranslatePoint(new Point(0, 0), view)!.Value.X;

            Assert.Equal(Left(seekFrame), Left(play), 1);
            Assert.Equal(Left(seekFrame), Left(doSeek), 1);
            Assert.Equal(play.Bounds.Width, doSeek.Bounds.Width, 1);
        }

        [AvaloniaFact]
        public void Show_PlayAndDoSeek_AreOnePanelWithRoundedTopAndBottom()
        {
            var (_, view) = Show();
            var play = PlayToggle(view);
            var doSeek = DoSeekButton(view);

            Assert.Equal(ControlPosition.Top, PositionedControl.GetPosition(play));
            Assert.Equal(ControlPosition.Bottom, PositionedControl.GetPosition(doSeek));

            var gap = doSeek.TranslatePoint(new Point(0, 0), view)!.Value.Y
                      - (play.TranslatePoint(new Point(0, 0), view)!.Value.Y + play.Bounds.Height);
            Assert.Equal((double)global::Avalonia.Application.Current!.FindResource("SpacingStitched")!, gap, 1);
        }

        [AvaloniaFact]
        public void Show_SeekFrame_IsAModulatableDragValueFromZero()
        {
            var (player, view) = Show();

            var seek = view.GetVisualDescendants().OfType<DragValue>().Single(d => d.Caption == "Seek Frame");

            Assert.Equal(0, seek.Minimum);
            Assert.True(seek.IsInteger);
            Assert.IsType<ButtonModulatorAssign>(seek.TrailingContent);
            Assert.Same(player.ModulatorManager, ((ButtonModulatorAssign)seek.TrailingContent!).ModulatorManager);
        }

        [AvaloniaFact]
        public void Show_DoSeek_HasAModulatorAssignButtonAtItsRight()
        {
            var (player, view) = Show();

            var doSeek = DoSeekButton(view);

            var assign = view.GetVisualDescendants().OfType<ButtonModulatorAssign>()
                .Single(a => ReferenceEquals(a.GetVisualParent(), doSeek.GetVisualParent()));
            Assert.Same(player.ModulatorManager, assign.ModulatorManager);
            Assert.True(assign.TranslatePoint(new Point(0, 0), view)!.Value.X > doSeek.TranslatePoint(new Point(0, 0), view)!.Value.X);
        }

        [AvaloniaFact]
        public void Press_DoSeekWhileAModulatorIsBound_ChangesNothing()
        {
            var (player, view) = Show();
            player.ModulatorManager.AddItem(typeof(LFOModulator));
            var lfo = (LFOModulator)player.ModulatorManager.ManagerData.Items[0];
            var gate = lfo.Outputs.Single(o => o is ModulatorOutput<bool>);
            var doSeek = DoSeekButton(view);
            Assert.True(doSeek.IsHitTestVisible);

            player.DoSeek.SetModulatorCommand.Execute(new ModulatorOutputSelection(lfo, gate));
            TestServiceProviderFactory.Pump();

            Assert.False(doSeek.IsHitTestVisible);
        }

        [AvaloniaFact]
        public void Show_TheView_HasTheAddModulatorList()
        {
            var (_, view) = Show();

            Assert.Contains(view.GetVisualDescendants().OfType<CMiX.Studio.Avalonia.Views.Modulation.ListCardModifier>(), m => m.Caption == "Add Modulator");
        }
    }
}
